using Common.Log;
using MySqlConnector;

namespace Common.Auth;

public enum Module3Role
{
    Operator = 1,
    Technician = 2,
    Administrator = 3
}

public enum Module3Permission
{
    ViewCamera,
    ViewProduction,
    QueryHistory,
    EditVisionRecipe,
    EditCameraParameter,
    ResetFault,
    EditPlcConfig,
    EditMesConfig,
    ManageAccount,
    BackupDatabase,
    EditSystemParameter
}

public sealed record Module3User(
    string Account,
    string DisplayName,
    Module3Role Role,
    string PasswordHash,
    bool Enabled = true);

public sealed record LoginResult(bool Success, Module3User? User, string Message);

public interface IPasswordHasher
{
    string Hash(string plainText);

    bool Verify(string plainText, string passwordHash);
}

public sealed class BCryptPasswordHasher : IPasswordHasher
{
    public string Hash(string plainText)
        => BCrypt.Net.BCrypt.HashPassword(plainText, workFactor: 12);

    public bool Verify(string plainText, string passwordHash)
        => BCrypt.Net.BCrypt.Verify(plainText, passwordHash);
}

public interface IUserRepository
{
    Task<IReadOnlyList<Module3User>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<Module3User?> FindByAccountAsync(string account, CancellationToken cancellationToken = default);

    Task UpsertAsync(Module3User user, CancellationToken cancellationToken = default);
}

public sealed class InMemoryUserRepository : IUserRepository
{
    private readonly Dictionary<string, Module3User> _users = new(StringComparer.OrdinalIgnoreCase);

    public InMemoryUserRepository(IEnumerable<Module3User>? users = null)
    {
        foreach (var user in users ?? [])
        {
            _users[user.Account] = user;
        }
    }

    public Task<IReadOnlyList<Module3User>> GetAllAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Module3User>>(_users.Values.OrderBy(x => x.Role).ToArray());

    public Task<Module3User?> FindByAccountAsync(string account, CancellationToken cancellationToken = default)
    {
        _users.TryGetValue(account, out var user);
        return Task.FromResult(user);
    }

    public Task UpsertAsync(Module3User user, CancellationToken cancellationToken = default)
    {
        _users[user.Account] = user;
        return Task.CompletedTask;
    }
}

public sealed class MySqlUserRepository : IUserRepository
{
    private readonly string _connectionString;

    public MySqlUserRepository(string connectionString)
    {
        _connectionString = connectionString;
    }

    public async Task<IReadOnlyList<Module3User>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        const string sql = "SELECT account, display_name, role_code, password_hash, enabled FROM auth_alarm_users ORDER BY role_code;";
        var items = new List<Module3User>();
        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new MySqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(ReadUser(reader));
        }

        return items;
    }

    public async Task<Module3User?> FindByAccountAsync(string account, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT account, display_name, role_code, password_hash, enabled
            FROM auth_alarm_users
            WHERE account = @account
            LIMIT 1;
            """;
        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@account", account);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadUser(reader) : null;
    }

    public async Task UpsertAsync(Module3User user, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO auth_alarm_users(account, display_name, role_code, password_hash, enabled)
            VALUES(@account, @display_name, @role_code, @password_hash, @enabled)
            ON DUPLICATE KEY UPDATE
                display_name = VALUES(display_name),
                role_code = VALUES(role_code),
                password_hash = VALUES(password_hash),
                enabled = VALUES(enabled);
            """;
        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@account", user.Account);
        command.Parameters.AddWithValue("@display_name", user.DisplayName);
        command.Parameters.AddWithValue("@role_code", user.Role.ToString());
        command.Parameters.AddWithValue("@password_hash", user.PasswordHash);
        command.Parameters.AddWithValue("@enabled", user.Enabled);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static Module3User ReadUser(MySqlDataReader reader)
        => new(
            reader.GetString("account"),
            reader.GetString("display_name"),
            Enum.Parse<Module3Role>(reader.GetString("role_code")),
            reader.GetString("password_hash"),
            reader.GetBoolean("enabled"));
}

public sealed class PermissionService
{
    private static readonly IReadOnlyDictionary<Module3Role, Module3Permission[]> RolePermissions =
        new Dictionary<Module3Role, Module3Permission[]>
        {
            [Module3Role.Operator] =
            [
                Module3Permission.ViewCamera,
                Module3Permission.ViewProduction,
                Module3Permission.QueryHistory
            ],
            [Module3Role.Technician] =
            [
                Module3Permission.ViewCamera,
                Module3Permission.ViewProduction,
                Module3Permission.QueryHistory,
                Module3Permission.EditVisionRecipe,
                Module3Permission.EditCameraParameter,
                Module3Permission.ResetFault
            ],
            [Module3Role.Administrator] = Enum.GetValues<Module3Permission>()
        };

    private readonly AuditService? _auditService;

    public PermissionService(AuditService? auditService = null)
    {
        _auditService = auditService;
    }

    public bool HasPermission(Module3User? user, Module3Permission permission)
        => user is not null
            && user.Enabled
            && RolePermissions.TryGetValue(user.Role, out var permissions)
            && permissions.Contains(permission);

    public async Task EnsurePermissionAsync(
        Module3User? user,
        Module3Permission permission,
        string stationCode = "GLOBAL",
        CancellationToken cancellationToken = default)
    {
        if (HasPermission(user, permission))
        {
            return;
        }

        if (_auditService is not null && user is not null)
        {
            await _auditService.RecordParameterChangeAsync(
                user.Account,
                user.DisplayName,
                "PERMISSION_DENIED",
                stationCode,
                permission.ToString(),
                "Denied",
                "Intercepted",
                cancellationToken);
        }

        throw new UnauthorizedAccessException($"账号 {user?.DisplayName ?? "未登录"} 无权限执行 {permission}。");
    }
}

public sealed class AuthService
{
    private readonly IUserRepository _repository;
    private readonly IPasswordHasher _passwordHasher;

    public AuthService(IUserRepository repository, IPasswordHasher passwordHasher)
    {
        _repository = repository;
        _passwordHasher = passwordHasher;
    }

    public async Task<LoginResult> LoginAsync(string account, string password, CancellationToken cancellationToken = default)
    {
        var user = await _repository.FindByAccountAsync(account, cancellationToken);
        if (user is null || !user.Enabled)
        {
            return new LoginResult(false, null, "账号不存在或已禁用。");
        }

        return _passwordHasher.Verify(password, user.PasswordHash)
            ? new LoginResult(true, user, "登录成功。")
            : new LoginResult(false, null, "密码错误。");
    }
}

public static class SeedUsers
{
    public const string OperatorAccount = "suxiaolan";
    public const string TechnicianAccount = "guchengyu";
    public const string AdministratorAccount = "chengjinghong";

    public static IReadOnlyList<Module3User> Create(IPasswordHasher hasher)
        =>
        [
            new Module3User(OperatorAccount, "苏晓岚", Module3Role.Operator, hasher.Hash("Operator@123")),
            new Module3User(TechnicianAccount, "顾承宇", Module3Role.Technician, hasher.Hash("Technician@123")),
            new Module3User(AdministratorAccount, "程景鸿", Module3Role.Administrator, hasher.Hash("Admin@123"))
        ];
}

public sealed class Module3AccountInitializer
{
    private readonly IUserRepository _repository;
    private readonly IPasswordHasher _passwordHasher;

    public Module3AccountInitializer(IUserRepository repository, IPasswordHasher passwordHasher)
    {
        _repository = repository;
        _passwordHasher = passwordHasher;
    }

    public async Task InitializeDefaultAccountsAsync(CancellationToken cancellationToken = default)
    {
        foreach (var user in SeedUsers.Create(_passwordHasher))
        {
            await _repository.UpsertAsync(user, cancellationToken);
        }
    }
}
