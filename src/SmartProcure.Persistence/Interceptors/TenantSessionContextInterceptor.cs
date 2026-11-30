using System.Data;
using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;
using SmartProcure.Application.Abstractions;

namespace SmartProcure.Persistence.Interceptors;

/// <summary>
/// Layer 4 of tenant isolation. Writes the current tenant into SQL Server SESSION_CONTEXT on every
/// physical connection open, where the Row-Level Security predicate reads it. read_only = 1 stops
/// any later statement on the same connection from changing it. A null tenant means zero rows.
/// </summary>
public sealed class TenantSessionContextInterceptor(ITenantContext tenant) : DbConnectionInterceptor
{
    private const string Sql = "EXEC sys.sp_set_session_context @key = N'TenantId', @value = @tid, @read_only = 1;";

    public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData)
    {
        using var command = CreateCommand(connection);
        command.ExecuteNonQuery();
    }

    public override async Task ConnectionOpenedAsync(DbConnection connection, ConnectionEndEventData eventData, CancellationToken cancellationToken = default)
    {
        await using var command = CreateCommand(connection);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private DbCommand CreateCommand(DbConnection connection)
    {
        var command = connection.CreateCommand();
        command.CommandText = Sql;
        var parameter = command.CreateParameter();
        parameter.ParameterName = "@tid";
        parameter.DbType = DbType.Guid;
        parameter.Value = (object?)tenant.TenantId ?? DBNull.Value;
        command.Parameters.Add(parameter);
        return command;
    }
}
