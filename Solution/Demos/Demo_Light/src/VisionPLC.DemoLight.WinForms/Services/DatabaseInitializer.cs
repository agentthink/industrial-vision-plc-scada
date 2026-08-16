using MySqlConnector;
using VisionPLC.CommonCore.DataStorage;

namespace VisionPLC.DemoLight.WinForms.Services;

/// <summary>
/// 自动初始化 Demo_Light 所需数据库、表结构和默认操作工账号。
/// </summary>
internal sealed class DatabaseInitializer
{
    private readonly string _serverConnectionString;
    private readonly IDatabaseExecutor _databaseExecutor;

    public DatabaseInitializer(string serverConnectionString, IDatabaseExecutor databaseExecutor)
    {
        _serverConnectionString = serverConnectionString;
        _databaseExecutor = databaseExecutor;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await CreateDatabaseAsync(cancellationToken);

        await _databaseExecutor.ExecuteNonQueryAsync("""
            CREATE TABLE IF NOT EXISTS Operators(
                Id BIGINT PRIMARY KEY AUTO_INCREMENT,
                Account VARCHAR(64) NOT NULL UNIQUE,
                DisplayName VARCHAR(64) NOT NULL,
                RoleName VARCHAR(32) NOT NULL,
                IsEnabled TINYINT(1) NOT NULL DEFAULT 1,
                CreatedAt DATETIME(3) NOT NULL
            ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
            """, cancellationToken: cancellationToken);

        await _databaseExecutor.ExecuteNonQueryAsync("""
            CREATE TABLE IF NOT EXISTS InspectionRecords(
                Id BIGINT PRIMARY KEY AUTO_INCREMENT,
                TraceId VARCHAR(64) NOT NULL,
                FrameId VARCHAR(64) NOT NULL,
                IsOk TINYINT(1) NOT NULL,
                DefectCode INT NOT NULL,
                CycleTimeMs INT NOT NULL,
                Message VARCHAR(255) NOT NULL,
                CreatedAt DATETIME(3) NOT NULL,
                INDEX IX_InspectionRecords_CreatedAt(CreatedAt)
            ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
            """, cancellationToken: cancellationToken);

        await _databaseExecutor.ExecuteNonQueryAsync("""
            INSERT INTO Operators(Account, DisplayName, RoleName, IsEnabled, CreatedAt)
            VALUES(@Account, @DisplayName, @RoleName, 1, NOW(3))
            ON DUPLICATE KEY UPDATE
                DisplayName = VALUES(DisplayName),
                RoleName = VALUES(RoleName),
                IsEnabled = VALUES(IsEnabled);
            """,
            new Dictionary<string, object?>
            {
                ["Account"] = "suxiaolan",
                ["DisplayName"] = "苏晓岚",
                ["RoleName"] = "Operator"
            },
            cancellationToken);
    }

    private async Task CreateDatabaseAsync(CancellationToken cancellationToken)
    {
        await using var connection = new MySqlConnection(_serverConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = $"CREATE DATABASE IF NOT EXISTS `{AppSettings.DatabaseName}` CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;";
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
