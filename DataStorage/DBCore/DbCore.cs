using System.Data;
using System.Text;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;

namespace DataStorage.DBCore;

public enum DatabaseProvider
{
    SQLite,
    MySQL
}

public sealed record DatabaseOptions(DatabaseProvider Provider, string ConnectionString, string DatabaseName, string BackupPath);

public interface IDbHelper
{
    DatabaseProvider Provider { get; }

    Task<bool> TestConnectionAsync(CancellationToken cancellationToken = default);

    Task<int> ExecuteNonQueryAsync(string sql, IReadOnlyDictionary<string, object?>? parameters = null, CancellationToken cancellationToken = default);

    Task<DataTable> QueryAsync(string sql, IReadOnlyDictionary<string, object?>? parameters = null, CancellationToken cancellationToken = default);

    Task<TResult> ExecuteInTransactionAsync<TResult>(Func<VisionDataContext, Task<TResult>> action, IsolationLevel isolationLevel = IsolationLevel.ReadCommitted, CancellationToken cancellationToken = default);

    Task InitializeAsync(CancellationToken cancellationToken = default);
}

public abstract class DbHelperBase : IDbHelper
{
    private readonly SemaphoreSlim _writeLock = new(1, 1);
    private readonly SemaphoreSlim _readGate = new(12, 12);

    protected DbHelperBase(DatabaseOptions options)
    {
        Options = options;
    }

    protected DatabaseOptions Options { get; }

    public abstract DatabaseProvider Provider { get; }

    public abstract Task<bool> TestConnectionAsync(CancellationToken cancellationToken = default);

    public abstract Task<int> ExecuteNonQueryAsync(string sql, IReadOnlyDictionary<string, object?>? parameters = null, CancellationToken cancellationToken = default);

    public abstract Task<DataTable> QueryAsync(string sql, IReadOnlyDictionary<string, object?>? parameters = null, CancellationToken cancellationToken = default);

    public async Task<TResult> ExecuteInTransactionAsync<TResult>(Func<VisionDataContext, Task<TResult>> action, IsolationLevel isolationLevel = IsolationLevel.ReadCommitted, CancellationToken cancellationToken = default)
    {
        await _writeLock.WaitAsync(cancellationToken);
        try
        {
            await using var context = CreateContext();
            await using var transaction = await context.Database.BeginTransactionAsync(isolationLevel, cancellationToken);
            var result = await action(context);
            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return result;
        }
        finally
        {
            _writeLock.Release();
        }
    }

    public async Task<T> ExecuteReadAsync<T>(Func<VisionDataContext, Task<T>> action, CancellationToken cancellationToken = default)
    {
        await _readGate.WaitAsync(cancellationToken);
        try
        {
            await using var context = CreateContext();
            return await action(context);
        }
        finally
        {
            _readGate.Release();
        }
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await using var context = CreateContext();
        await context.Database.EnsureCreatedAsync(cancellationToken);
    }

    protected abstract VisionDataContext CreateContext();
}

public sealed class SqliteHelper : DbHelperBase
{
    public SqliteHelper(DatabaseOptions options) : base(options)
    {
    }

    public override DatabaseProvider Provider => DatabaseProvider.SQLite;

    public override async Task<bool> TestConnectionAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = new SqliteConnection(GetConnectionString());
        await connection.OpenAsync(cancellationToken);
        return connection.State == ConnectionState.Open;
    }

    public override async Task<int> ExecuteNonQueryAsync(string sql, IReadOnlyDictionary<string, object?>? parameters = null, CancellationToken cancellationToken = default)
    {
        await using var connection = new SqliteConnection(GetConnectionString());
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        Fill(command, parameters);
        return await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public override async Task<DataTable> QueryAsync(string sql, IReadOnlyDictionary<string, object?>? parameters = null, CancellationToken cancellationToken = default)
    {
        await using var connection = new SqliteConnection(GetConnectionString());
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        Fill(command, parameters);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var table = new DataTable();
        table.Load(reader);
        return table;
    }

    protected override VisionDataContext CreateContext()
    {
        var builder = new DbContextOptionsBuilder<VisionDataContext>();
        builder.UseSqlite(GetConnectionString());
        return new VisionDataContext(builder.Options);
    }

    private string GetConnectionString()
    {
        if (!Options.ConnectionString.Contains("Data Source=", StringComparison.OrdinalIgnoreCase))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Options.ConnectionString)!);
            return $"Data Source={Options.ConnectionString}";
        }

        return Options.ConnectionString;
    }

    private static void Fill(SqliteCommand command, IReadOnlyDictionary<string, object?>? parameters)
    {
        foreach (var item in parameters ?? new Dictionary<string, object?>())
        {
            command.Parameters.AddWithValue(item.Key, item.Value ?? DBNull.Value);
        }
    }
}

public sealed class MysqlHelper : DbHelperBase
{
    public MysqlHelper(DatabaseOptions options) : base(options)
    {
    }

    public override DatabaseProvider Provider => DatabaseProvider.MySQL;

    public override async Task<bool> TestConnectionAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = new MySqlConnection(Options.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        return connection.State == ConnectionState.Open;
    }

    public override async Task<int> ExecuteNonQueryAsync(string sql, IReadOnlyDictionary<string, object?>? parameters = null, CancellationToken cancellationToken = default)
    {
        await using var connection = new MySqlConnection(Options.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new MySqlCommand(sql, connection);
        Fill(command, parameters);
        return await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public override async Task<DataTable> QueryAsync(string sql, IReadOnlyDictionary<string, object?>? parameters = null, CancellationToken cancellationToken = default)
    {
        await using var connection = new MySqlConnection(Options.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new MySqlCommand(sql, connection);
        Fill(command, parameters);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var table = new DataTable();
        table.Load(reader);
        return table;
    }

    protected override VisionDataContext CreateContext()
    {
        var builder = new DbContextOptionsBuilder<VisionDataContext>();
        builder.UseMySql(Options.ConnectionString, ServerVersion.AutoDetect(Options.ConnectionString));
        return new VisionDataContext(builder.Options);
    }

    private static void Fill(MySqlCommand command, IReadOnlyDictionary<string, object?>? parameters)
    {
        foreach (var item in parameters ?? new Dictionary<string, object?>())
        {
            command.Parameters.AddWithValue(item.Key, item.Value ?? DBNull.Value);
        }
    }
}

public sealed class VisionDataContext : DbContext
{
    public VisionDataContext(DbContextOptions<VisionDataContext> options) : base(options)
    {
    }

    public DbSet<UserAccount> UserAccounts => Set<UserAccount>();
    public DbSet<ProductionInspectionRecord> ProductionInspectionRecords => Set<ProductionInspectionRecord>();
    public DbSet<DefectCategory> DefectCategories => Set<DefectCategory>();
    public DbSet<DeviceAlarm> DeviceAlarms => Set<DeviceAlarm>();
    public DbSet<OperationAudit> OperationAudits => Set<OperationAudit>();
    public DbSet<ProductRecipe> ProductRecipes => Set<ProductRecipe>();
    public DbSet<MesOutboxMessage> MesOutboxMessages => Set<MesOutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UserAccount>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.Account).IsUnique();
            entity.Property(x => x.Account).HasMaxLength(64).IsRequired();
            entity.Property(x => x.DisplayName).HasMaxLength(64).IsRequired();
            entity.Property(x => x.RoleCode).HasMaxLength(32).IsRequired();
            entity.Property(x => x.PasswordHash).HasMaxLength(128).IsRequired();
        });

        modelBuilder.Entity<DefectCategory>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.Code).IsUnique();
            entity.Property(x => x.Code).HasMaxLength(64).IsRequired();
            entity.Property(x => x.Name).HasMaxLength(128).IsRequired();
        });

        modelBuilder.Entity<ProductionInspectionRecord>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.WorkOrderNo);
            entity.HasIndex(x => x.ProductSn).IsUnique();
            entity.HasIndex(x => x.InspectedAt);
            entity.HasOne(x => x.DefectCategory).WithMany().HasForeignKey(x => x.DefectCategoryId).OnDelete(DeleteBehavior.SetNull);
            entity.Property(x => x.WorkOrderNo).HasMaxLength(64).IsRequired();
            entity.Property(x => x.ProductSn).HasMaxLength(128).IsRequired();
            entity.Property(x => x.ProductModel).HasMaxLength(128).IsRequired();
            entity.Property(x => x.OperatorAccount).HasMaxLength(64).IsRequired();
            entity.Property(x => x.BatchNo).HasMaxLength(64).IsRequired();
        });

        modelBuilder.Entity<DeviceAlarm>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.AlarmCode);
            entity.HasIndex(x => x.TriggeredAt);
            entity.Property(x => x.AlarmCode).HasMaxLength(128).IsRequired();
            entity.Property(x => x.StationCode).HasMaxLength(64).IsRequired();
            entity.Property(x => x.Level).HasMaxLength(32).IsRequired();
        });

        modelBuilder.Entity<OperationAudit>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.OperatorAccount);
            entity.HasIndex(x => x.OccurredAt);
            entity.Property(x => x.OperatorAccount).HasMaxLength(64).IsRequired();
            entity.Property(x => x.OperationCode).HasMaxLength(64).IsRequired();
        });

        modelBuilder.Entity<ProductRecipe>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.RecipeCode).IsUnique();
            entity.Property(x => x.RecipeCode).HasMaxLength(64).IsRequired();
            entity.Property(x => x.ProductModel).HasMaxLength(128).IsRequired();
        });

        modelBuilder.Entity<MesOutboxMessage>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.CreatedAt);
            entity.Property(x => x.MessageType).HasMaxLength(64).IsRequired();
            entity.Property(x => x.PayloadJson).IsRequired();
        });
    }
}

public sealed class UserAccount
{
    public long Id { get; set; }
    public string Account { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string RoleCode { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public bool Enabled { get; set; } = true;
}

public sealed class DefectCategory
{
    public long Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string Severity { get; set; } = "";
}

public sealed class ProductionInspectionRecord
{
    public long Id { get; set; }
    public string WorkOrderNo { get; set; } = "";
    public string ProductSn { get; set; } = "";
    public string ProductModel { get; set; } = "";
    public string BatchNo { get; set; } = "";
    public bool IsOk { get; set; }
    public long? DefectCategoryId { get; set; }
    public DefectCategory? DefectCategory { get; set; }
    public string OperatorAccount { get; set; } = "";
    public string StationCode { get; set; } = "";
    public DateTimeOffset InspectedAt { get; set; }
}

public sealed class DeviceAlarm
{
    public long Id { get; set; }
    public string AlarmCode { get; set; } = "";
    public string StationCode { get; set; } = "";
    public string Level { get; set; } = "";
    public string Message { get; set; } = "";
    public DateTimeOffset TriggeredAt { get; set; }
    public DateTimeOffset? RecoveredAt { get; set; }
}

public sealed class OperationAudit
{
    public long Id { get; set; }
    public string OperatorAccount { get; set; } = "";
    public string OperationCode { get; set; } = "";
    public string BeforeValue { get; set; } = "";
    public string AfterValue { get; set; } = "";
    public string ClientIp { get; set; } = "";
    public DateTimeOffset OccurredAt { get; set; }
}

public sealed class ProductRecipe
{
    public long Id { get; set; }
    public string RecipeCode { get; set; } = "";
    public string ProductModel { get; set; } = "";
    public decimal Threshold { get; set; }
    public string JsonConfig { get; set; } = "";
}

public sealed class MesOutboxMessage
{
    public long Id { get; set; }
    public string MessageType { get; set; } = "";
    public string PayloadJson { get; set; } = "";
    public int RetryCount { get; set; }
    public bool Sent { get; set; }
    public string LastError { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? SentAt { get; set; }
}

public sealed record TraceQuery(string? WorkOrderNo, string? ProductSn, DateTimeOffset? StartTime, DateTimeOffset? EndTime);

public sealed class DataRepository
{
    private readonly DbHelperBase _helper;

    public DataRepository(DbHelperBase helper)
    {
        _helper = helper;
    }

    public Task AddInspectionAsync(ProductionInspectionRecord record, CancellationToken cancellationToken = default)
        => _helper.ExecuteInTransactionAsync(async context =>
        {
            context.ProductionInspectionRecords.Add(record);
            await Task.CompletedTask;
            return true;
        }, cancellationToken: cancellationToken);

    public Task<List<ProductionInspectionRecord>> TraceAsync(TraceQuery query, CancellationToken cancellationToken = default)
        => _helper.ExecuteReadAsync(async context =>
        {
            var records = await context.ProductionInspectionRecords
                .Include(x => x.DefectCategory)
                .Where(x => query.WorkOrderNo == null || x.WorkOrderNo == query.WorkOrderNo)
                .Where(x => query.ProductSn == null || x.ProductSn == query.ProductSn)
                .ToListAsync(cancellationToken);

            return records
                .Where(x => query.StartTime == null || x.InspectedAt >= query.StartTime)
                .Where(x => query.EndTime == null || x.InspectedAt <= query.EndTime)
                .OrderByDescending(x => x.InspectedAt)
                .ToList();
        }, cancellationToken);

    public Task SeedDefectsAsync(CancellationToken cancellationToken = default)
        => _helper.ExecuteInTransactionAsync(async context =>
        {
            if (!await context.DefectCategories.AnyAsync(cancellationToken))
            {
                context.DefectCategories.AddRange(
                    new DefectCategory { Code = "SCRATCH", Name = "划伤", Severity = "Warning" },
                    new DefectCategory { Code = "CRACK", Name = "裂纹", Severity = "Critical" },
                    new DefectCategory { Code = "DIRTY", Name = "脏污", Severity = "Warning" });
            }

            return true;
        }, cancellationToken: cancellationToken);
}

public sealed class BackupService
{
    private readonly DatabaseOptions _options;

    public BackupService(DatabaseOptions options)
    {
        _options = options;
    }

    public string BuildBackupPath(DateTime timestamp)
    {
        Directory.CreateDirectory(_options.BackupPath);
        return Path.Combine(_options.BackupPath, $"{_options.DatabaseName}_{timestamp:yyyyMMddHHmm}.bak");
    }

    public async Task<string> BackupAsync(CancellationToken cancellationToken = default)
    {
        var path = BuildBackupPath(DateTime.Now);
        if (_options.Provider == DatabaseProvider.SQLite)
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }

            await using var connection = new SqliteConnection(ToSqliteConnectionString(_options.ConnectionString));
            await connection.OpenAsync(cancellationToken);
            await using var command = connection.CreateCommand();
            command.CommandText = $"VACUUM INTO '{path.Replace("'", "''")}'";
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        else
        {
            await File.WriteAllTextAsync(path, $"MySQL logical backup placeholder for {_options.DatabaseName} at {DateTime.Now:O}", Encoding.UTF8, cancellationToken);
        }

        return path;
    }

    public Task RestoreAsync(string backupFile, CancellationToken cancellationToken = default)
    {
        if (_options.Provider == DatabaseProvider.SQLite)
        {
            SqliteConnection.ClearAllPools();
            var target = ExtractSqlitePath(_options.ConnectionString);
            if (File.Exists(target))
            {
                File.Delete(target);
            }

            File.Copy(backupFile, target, overwrite: true);
            SqliteConnection.ClearAllPools();
        }

        return Task.CompletedTask;
    }

    public static TimeSpan GetDelayToNextMidnight(DateTime now)
    {
        var next = now.Date.AddDays(1);
        return next - now;
    }

    private static string ExtractSqlitePath(string connectionString)
    {
        const string prefix = "Data Source=";
        return connectionString.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
            ? connectionString[prefix.Length..]
            : connectionString;
    }

    private static string ToSqliteConnectionString(string connectionString)
        => connectionString.Contains("Data Source=", StringComparison.OrdinalIgnoreCase)
            ? connectionString
            : $"Data Source={connectionString}";
}

public sealed class VirtualInspectionSimulator
{
    private readonly DataRepository _repository;

    public VirtualInspectionSimulator(DataRepository repository)
    {
        _repository = repository;
    }

    public async Task GenerateAsync(int count, CancellationToken cancellationToken = default)
    {
        await _repository.SeedDefectsAsync(cancellationToken);
        for (var i = 1; i <= count; i++)
        {
            await _repository.AddInspectionAsync(new ProductionInspectionRecord
            {
                WorkOrderNo = "WO-20260629",
                ProductSn = $"SN-{i:000000}",
                ProductModel = i % 2 == 0 ? "SMT-A" : "BAT-B",
                BatchNo = $"BATCH-{(i % 5) + 1}",
                IsOk = i % 7 != 0,
                DefectCategoryId = i % 7 == 0 ? (i % 3) + 1 : null,
                OperatorAccount = i % 3 == 0 ? "technician" : "operator",
                StationCode = $"ST{(i % 3) + 1:00}",
                InspectedAt = DateTimeOffset.Now.AddSeconds(-count + i)
            }, cancellationToken);
        }
    }
}
