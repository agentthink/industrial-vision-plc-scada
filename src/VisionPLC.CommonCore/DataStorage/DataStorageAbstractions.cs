using System.Data;
using MySqlConnector;

namespace VisionPLC.CommonCore.DataStorage;

/// <summary>
/// 数据库类型。
/// </summary>
public enum DatabaseProvider
{
    MySql
}

/// <summary>
/// 数据库连接配置。
/// </summary>
public sealed record DatabaseOptions(DatabaseProvider Provider, string ConnectionString);

/// <summary>
/// 数据库执行器接口。
/// </summary>
public interface IDatabaseExecutor
{
    Task<int> ExecuteNonQueryAsync(string sql, IReadOnlyDictionary<string, object?>? parameters = null, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<IReadOnlyDictionary<string, object?>>> QueryAsync(string sql, IReadOnlyDictionary<string, object?>? parameters = null, CancellationToken cancellationToken = default);
}

/// <summary>
/// 数据库连接工厂。
/// </summary>
public static class DatabaseConnectionFactory
{
    public static IDbConnection Create(DatabaseOptions options)
    {
        return options.Provider switch
        {
            DatabaseProvider.MySql => new MySqlConnection(options.ConnectionString),
            _ => throw new NotSupportedException($"不支持的数据库类型：{options.Provider}")
        };
    }
}

/// <summary>
/// MySQL 基础执行器，用于生产数据、报警、配方和系统配置。
/// </summary>
public sealed class MySqlDatabaseExecutor : IDatabaseExecutor
{
    private readonly string _connectionString;

    public MySqlDatabaseExecutor(string connectionString)
    {
        _connectionString = connectionString;
    }

    public async Task<int> ExecuteNonQueryAsync(string sql, IReadOnlyDictionary<string, object?>? parameters = null, CancellationToken cancellationToken = default)
    {
        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = CreateCommand(connection, sql, parameters);
        return await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<IReadOnlyDictionary<string, object?>>> QueryAsync(string sql, IReadOnlyDictionary<string, object?>? parameters = null, CancellationToken cancellationToken = default)
    {
        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = CreateCommand(connection, sql, parameters);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        var rows = new List<IReadOnlyDictionary<string, object?>>();
        while (await reader.ReadAsync(cancellationToken))
        {
            var row = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < reader.FieldCount; i++)
            {
                row[reader.GetName(i)] = await reader.IsDBNullAsync(i, cancellationToken) ? null : reader.GetValue(i);
            }

            rows.Add(row);
        }

        return rows;
    }

    internal static MySqlCommand CreateCommand(MySqlConnection connection, string sql, IReadOnlyDictionary<string, object?>? parameters)
    {
        var command = connection.CreateCommand();
        command.CommandText = sql;

        if (parameters is null)
        {
            return command;
        }

        foreach (var parameter in parameters)
        {
            var parameterName = parameter.Key.StartsWith('@') ? parameter.Key : $"@{parameter.Key}";
            command.Parameters.AddWithValue(parameterName, parameter.Value ?? DBNull.Value);
        }

        return command;
    }
}

/// <summary>
/// MySQL 备份配置。
/// </summary>
public sealed record MySqlBackupOptions(
    string MySqlDumpPath,
    string Host,
    int Port,
    string UserName,
    string Password,
    string DatabaseName,
    string BackupDirectory);

/// <summary>
/// 数据库备份服务。
/// </summary>
public sealed class DatabaseBackupService
{
    public string BuildBackupFilePath(MySqlBackupOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.DatabaseName))
        {
            throw new ArgumentException("数据库名称不能为空。", nameof(options));
        }

        Directory.CreateDirectory(options.BackupDirectory);
        return Path.Combine(options.BackupDirectory, $"{options.DatabaseName}_{DateTime.Now:yyyyMMddHHmmss}.sql");
    }

    public string BuildMySqlDumpArguments(MySqlBackupOptions options, string outputFile)
    {
        return $"-h{options.Host} -P{options.Port} -u{options.UserName} -p{options.Password} --single-transaction --routines --events {options.DatabaseName} --result-file=\"{outputFile}\"";
    }
}

/// <summary>
/// 事务工具，统一包装事务提交与回滚。
/// </summary>
public sealed class TransactionRunner
{
    public async Task RunAsync(IDbConnection connection, Func<IDbTransaction, Task> action)
    {
        if (connection.State != ConnectionState.Open)
        {
            connection.Open();
        }

        using var transaction = connection.BeginTransaction();
        try
        {
            await action(transaction);
            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }
}
