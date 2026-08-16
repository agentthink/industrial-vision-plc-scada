using VisionPLC.CommonCore.DataStorage;

namespace VisionPLC.CommonCore.Tests;

public sealed class DataStorageTests
{
    [Fact]
    public void DatabaseConnectionFactory_CanCreateMySqlConnection()
    {
        const string connectionString = "Server=127.0.0.1;Port=3306;Database=visionplc_test;Uid=root;Pwd=123456;";

        using var connection = DatabaseConnectionFactory.Create(new DatabaseOptions(DatabaseProvider.MySql, connectionString));

        Assert.Equal("MySqlConnector.MySqlConnection", connection.GetType().FullName);
        Assert.Equal(connectionString, connection.ConnectionString);
    }

    [Fact]
    public void DatabaseBackupService_CanBuildMySqlDumpArguments()
    {
        var options = new MySqlBackupOptions(
            "D:\\DevTools\\MySQL\\bin\\mysqldump.exe",
            "127.0.0.1",
            3306,
            "root",
            "123456",
            "visionplc",
            Path.Combine(Path.GetTempPath(), "visionplc_mysql_backup"));

        var service = new DatabaseBackupService();
        var backupFile = service.BuildBackupFilePath(options);
        var arguments = service.BuildMySqlDumpArguments(options, backupFile);

        Assert.EndsWith(".sql", backupFile);
        Assert.Contains("-h127.0.0.1", arguments);
        Assert.Contains("-P3306", arguments);
        Assert.Contains("visionplc", arguments);
        Assert.Contains("--single-transaction", arguments);
    }

    [Fact]
    public async Task MySqlDatabaseExecutor_CanExecuteBasicOperation_WhenConnectionStringProvided()
    {
        var connectionString = Environment.GetEnvironmentVariable("VISIONPLC_MYSQL_TEST_CONNECTION");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return;
        }

        var executor = new MySqlDatabaseExecutor(connectionString);

        await executor.ExecuteNonQueryAsync("""
            CREATE TABLE IF NOT EXISTS InspectionRecords(
                Id BIGINT PRIMARY KEY AUTO_INCREMENT,
                TraceId VARCHAR(64) NOT NULL,
                IsOk TINYINT(1) NOT NULL
            );
            """);

        await executor.ExecuteNonQueryAsync(
            "INSERT INTO InspectionRecords(TraceId, IsOk) VALUES(@TraceId, @IsOk);",
            new Dictionary<string, object?> { ["TraceId"] = "T001", ["IsOk"] = 1 });

        var rows = await executor.QueryAsync("SELECT TraceId, IsOk FROM InspectionRecords WHERE TraceId = @TraceId ORDER BY Id DESC LIMIT 1;",
            new Dictionary<string, object?> { ["TraceId"] = "T001" });

        Assert.Single(rows);
        Assert.Equal("T001", rows[0]["TraceId"]);
        Assert.Equal(1, Convert.ToInt32(rows[0]["IsOk"]));
    }
}
