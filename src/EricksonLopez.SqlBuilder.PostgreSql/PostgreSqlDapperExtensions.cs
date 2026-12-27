// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.Annotations;
using Npgsql;

namespace EricksonLopez.SqlBuilder.PostgreSql;

/// <summary>
/// Provides PostgreSQL-specific extension methods for Dapper connections.
/// </summary>
[RequiresDynamicCode("PostgreSQL Dapper extensions compile ISqlQuery using dynamic code generation. Use Sql.Raw() for strict NativeAOT paths.")]
[RequiresUnreferencedCode("PostgreSQL Dapper extensions access member metadata that may be trimmed. Use Sql.Raw() for strict NativeAOT paths.")]
public static class PostgreSqlDapperExtensions
{
    /// <summary>
    /// Executes a high-performance binary bulk copy using PostgreSQL COPY protocol.
    /// Requires NpgsqlConnection.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <param name="connection">The PostgreSQL connection.</param>
    /// <param name="entities">The entities to copy.</param>
    /// <param name="cancellationToken">An optional token to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    /// <exception cref="InvalidOperationException">Entity metadata column count does not match value count.</exception>
    [ExcludeFromCodeCoverage]
    public static async Task BulkCopyAsync<T>(this NpgsqlConnection connection, IEnumerable<T> entities, CancellationToken cancellationToken = default) where T : class, ISqlEntity, new()
    {
        cancellationToken.ThrowIfCancellationRequested();
        var query = new CopyQuery<T>();
        var compiler = new PostgreSqlCompiler();
        var sqlResult = query.Build(compiler);

        using var writer = await connection.BeginBinaryImportAsync(sqlResult.Sql, cancellationToken).ConfigureAwait(false);

        var firstEntity = entities.FirstOrDefault();
        if (firstEntity != null)
        {
            var cols = firstEntity.GetColumnNames();
            var vals = firstEntity.GetValues();
            if (cols.Length != vals.Length)
            {
                throw new InvalidOperationException($"Entity metadata mismatch: GetColumnNames() returned {cols.Length} items, but GetValues() returned {vals.Length}. They must match.");
            }
        }

        foreach (var entity in entities)
        {
            var values = entity.GetValues();
            await writer.StartRowAsync(cancellationToken).ConfigureAwait(false);
            foreach (var val in values)
            {
                if (val == null)
                {
                    await writer.WriteNullAsync(cancellationToken).ConfigureAwait(false);
                }
                else
                {
                    await writer.WriteAsync(val, cancellationToken).ConfigureAwait(false);
                }
            }
        }
        await writer.CompleteAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Executes a high-performance binary bulk copy using PostgreSQL COPY protocol via IDbConnection interface.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <param name="connection">The database connection (must be an <see cref="NpgsqlConnection"/>).</param>
    /// <param name="entities">The entities to copy.</param>
    /// <param name="cancellationToken">An optional token to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    /// <exception cref="InvalidOperationException"><paramref name="connection"/> is not an active <see cref="NpgsqlConnection"/>.</exception>
    public static Task BulkCopyAsync<T>(this System.Data.IDbConnection connection, IEnumerable<T> entities, CancellationToken cancellationToken = default) where T : class, ISqlEntity, new()
    {
        cancellationToken.ThrowIfCancellationRequested();
        // Stryker disable once Block : Justification: Underlying type verification to invoke strongly-typed overload
        if (connection is NpgsqlConnection npgConn)
        {
            return BulkCopyAsync(npgConn, entities, cancellationToken);
        }
        throw new InvalidOperationException("BulkCopyAsync requires an active NpgsqlConnection.");
    }


    /// <summary>
    /// Executes a bulk INSERT using PostgreSQL's UNNEST function with array parameters.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <param name="connection">The database connection.</param>
    /// <param name="entities">The entities to insert.</param>
    /// <param name="transaction">An optional database transaction.</param>
    /// <param name="cancellationToken">An optional token to cancel the asynchronous operation.</param>
    /// <returns>
    /// A task representing the asynchronous operation. The task result contains the number of rows affected.
    /// </returns>
    /// <exception cref="InvalidOperationException">Entity metadata column count does not match value count.</exception>
    [RequiresDynamicCode("Npgsql UNNEST bulk insert constructs dynamic typed arrays.")]
    [RequiresUnreferencedCode("Npgsql UNNEST bulk insert accesses runtime entity types.")]
    [SuppressMessage("csharpsquid", "S2077:Formatting queries is susceptible to SQL injection", Justification = "Table and columns are validated identifiers, values are parameterized")]
    public static async Task<int> BulkInsertUnnestAsync<T>(
        this IDbConnection connection,
        IEnumerable<T> entities,
        DbTransaction? transaction = null,
        CancellationToken cancellationToken = default) where T : ISqlEntity, new()
    {
        cancellationToken.ThrowIfCancellationRequested();
        var list = entities switch
        {
            IReadOnlyList<T> roList => roList,
            _ => entities.ToList()
        };
        if (list.Count == 0)
        {
            return 0;
        }

        var first = list[0];
        var table = first.GetTableName();
        var cols = first.GetColumnNames();
        var allRowValues = new object?[list.Count][];
        for (int r = 0; r < list.Count; r++)
        {
            var rowVals = list[r].GetValues();
            if (cols.Length != rowVals.Length)
            {
                throw new InvalidOperationException($"Entity metadata mismatch: GetColumnNames() returned {cols.Length} items, but GetValues() returned {rowVals.Length}. They must match.");
            }
            allRowValues[r] = rowVals;
        }

        var arrays = new List<Array>(cols.Length);
        for (int i = 0; i < cols.Length; i++)
        {
            Type? nonNullType = null;
            bool hasNull = false;
            for (int r = 0; r < list.Count; r++)
            {
                var val = allRowValues[r][i];
                if (val == null)
                {
                    hasNull = true;
                }
                else if (nonNullType == null)
                {
                    nonNullType = val.GetType();
                }
            }

            Type elementType;
            if (nonNullType == null)
            {
                elementType = typeof(object);
            }
            else if (hasNull && nonNullType.IsValueType)
            {
                elementType = typeof(Nullable<>).MakeGenericType(nonNullType);
            }
            else
            {
                elementType = nonNullType;
            }

            var arr = Array.CreateInstance(elementType, list.Count);
            for (int r = 0; r < list.Count; r++)
            {
                arr.SetValue(allRowValues[r][i], r);
            }
            arrays.Add(arr);
        }

        var sql = BuildUnnestInsertSql(table, cols);

        using var cmd = connection.CreateCommand();
        if (transaction != null)
        {
            cmd.Transaction = transaction;
        }

        cmd.CommandText = sql;
        for (int i = 0; i < cols.Length; i++)
        {
            var param = cmd.CreateParameter();
            param.ParameterName = $"p{i}";
            param.Value = arrays[i];
            cmd.Parameters.Add(param);
        }

        if (cmd is DbCommand dbCmd)
        {
            return await dbCmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        return cmd.ExecuteNonQuery();
    }

    private static string BuildUnnestInsertSql(string table, string[] cols)
    {
        SqlNamingHelper.ValidateIdentifier(table, nameof(table));
        var escapedTable = table.Replace("\"", "\"\"");
        var escapedCols = new string[cols.Length];
        var paramNames = new string[cols.Length];
        for (int i = 0; i < cols.Length; i++)
        {
            SqlNamingHelper.ValidateIdentifier(cols[i], nameof(cols));
            escapedCols[i] = $"\"{cols[i].Replace("\"", "\"\"")}\"";
            paramNames[i] = $"@p{i}";
        }

        var colList = string.Join(", ", escapedCols);
        return $"INSERT INTO \"{escapedTable}\" ({colList}) SELECT * FROM UNNEST({string.Join(", ", paramNames)})";
    }
}





