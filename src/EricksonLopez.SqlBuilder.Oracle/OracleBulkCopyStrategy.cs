// Copyright © Erickson Lopez. MIT License.
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.Abstractions.Metadata;
using EricksonLopez.SqlBuilder.Builders.Bulk;
using EricksonLopez.SqlBuilder.Builders.Bulk.Operations;
using EricksonLopez.SqlBuilder.ColumnSelection;
using Oracle.ManagedDataAccess.Client;

namespace EricksonLopez.SqlBuilder.Oracle;

/// <summary>
/// Provides a high-performance native bulk INSERT strategy for Oracle Database
/// using <see cref="OracleBulkCopy"/> (Oracle Direct Path load API).
/// </summary>
/// <remarks>
/// <para>
/// This strategy streams entities directly through <see cref="OracleEntityDataReader{T}"/> into
/// <see cref="OracleBulkCopy"/> without intermediate <see cref="DataTable"/> materialization or runtime reflection.
/// </para>
/// <para>
/// Requires an <see cref="OracleConnection"/> from <c>Oracle.ManagedDataAccess.Core</c>.
/// </para>
/// </remarks>
public static class OracleBulkCopyStrategy
{
    /// <summary>
    /// Asynchronously bulk-inserts a collection of entities into the Oracle table associated with <typeparamref name="T"/>
    /// using <see cref="OracleBulkCopy"/>.
    /// </summary>
    /// <typeparam name="T">
    /// The entity type. Must implement <see cref="IStaticEntityMetadata{T}"/>.
    /// </typeparam>
    /// <param name="connection">An <see cref="OracleConnection"/> instance.</param>
    /// <param name="entities">The entities to insert.</param>
    /// <param name="options">Optional bulk operation options. Defaults to <see cref="BulkOptions.Default"/>.</param>
    /// <param name="transaction">An optional <see cref="OracleTransaction"/> associated with <paramref name="connection"/>.</param>
    /// <param name="configure">An optional delegate to configure the <see cref="OracleBulkCopy"/> instance before execution.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>
    /// A task representing the asynchronous operation. The task result contains a <see cref="BulkInsertResult{T}"/> with the total number of rows inserted.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="connection"/> or <paramref name="entities"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="transaction"/> does not belong to <paramref name="connection"/>.</exception>
    /// <exception cref="OperationCanceledException">The operation was canceled via <paramref name="cancellationToken"/>.</exception>
    public static async Task<BulkInsertResult<T>> BulkInsertAsync<T>(
        OracleConnection connection,
        IEnumerable<T> entities,
        BulkOptions? options = null,
        OracleTransaction? transaction = null,
        Action<OracleBulkCopy>? configure = null,
        CancellationToken cancellationToken = default)
        where T : IStaticEntityMetadata<T>
    {
        ArgumentNullException.ThrowIfNull(connection);
        ArgumentNullException.ThrowIfNull(entities);
        cancellationToken.ThrowIfCancellationRequested();

        options ??= BulkOptions.Default;

        if (transaction is not null && !ReferenceEquals(transaction.Connection, connection))
        {
            throw new InvalidOperationException("The provided OracleTransaction does not belong to the specified OracleConnection.");
        }

        var list = entities as IList<T> ?? new List<T>(entities);
        if (list.Count == 0)
        {
            return BulkInsertResult<T>.WithoutIdentities(0);
        }

        var activeColumns = BuildActiveColumnNames(T.GetColumns(), options);

        await EnsureConnectionOpenAsync(connection, cancellationToken).ConfigureAwait(false);

        if (transaction is not null)
        {
            await ExecuteTransactionalArrayBindAsync(
                connection,
                transaction,
                T.TableName,
                list,
                activeColumns,
                options.TimeoutSeconds,
                cancellationToken).ConfigureAwait(false);
        }
        else
        {
            ExecuteOracleBulkCopyCore(
                connection,
                T.TableName,
                list,
                activeColumns,
                options.BatchSize,
                options.TimeoutSeconds,
                configure);
        }

        return options.ReturnIdentities
            ? new BulkInsertResult<T>(list.Count, list as IReadOnlyList<T> ?? new List<T>(list))
            : BulkInsertResult<T>.WithoutIdentities(list.Count);
    }

    /// <summary>
    /// Asynchronously bulk-inserts a collection of entities using a generic database connection.
    /// </summary>
    /// <typeparam name="T">The entity type. Must implement <see cref="IStaticEntityMetadata{T}"/>.</typeparam>
    /// <param name="connection">A database connection (must be an <see cref="OracleConnection"/>).</param>
    /// <param name="entities">The entities to insert.</param>
    /// <param name="options">Optional bulk operation options.</param>
    /// <param name="transaction">An optional database transaction (must be an <see cref="OracleTransaction"/> if provided).</param>
    /// <param name="configure">An optional delegate to configure the <see cref="OracleBulkCopy"/> instance before execution.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>
    /// A task representing the asynchronous operation. The task result contains a <see cref="BulkInsertResult{T}"/> with the total number of rows inserted.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="connection"/> or <paramref name="entities"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="connection"/> is not an <see cref="OracleConnection"/>, or <paramref name="transaction"/> is not an <see cref="OracleTransaction"/>.</exception>
    public static Task<BulkInsertResult<T>> BulkInsertAsync<T>(
        IDbConnection connection,
        IEnumerable<T> entities,
        BulkOptions? options = null,
        IDbTransaction? transaction = null,
        Action<OracleBulkCopy>? configure = null,
        CancellationToken cancellationToken = default)
        where T : IStaticEntityMetadata<T>
    {
        ArgumentNullException.ThrowIfNull(connection);
        ArgumentNullException.ThrowIfNull(entities);

        if (connection is not OracleConnection oracleConn)
        {
            throw new InvalidOperationException(
                $"{nameof(OracleBulkCopyStrategy)}.{nameof(BulkInsertAsync)} requires an {nameof(OracleConnection)}.");
        }

        if (transaction is not null && transaction is not OracleTransaction)
        {
            throw new InvalidOperationException(
                $"{nameof(OracleBulkCopyStrategy)}.{nameof(BulkInsertAsync)} requires an {nameof(OracleTransaction)}.");
        }

        return BulkInsertAsync<T>(oracleConn, entities, options, transaction as OracleTransaction, configure, cancellationToken);
    }

    /// <summary>
    /// Synchronously bulk-inserts a collection of entities into the Oracle table associated with <typeparamref name="T"/>
    /// using <see cref="OracleBulkCopy"/>.
    /// </summary>
    /// <typeparam name="T">
    /// The entity type. Must implement <see cref="IStaticEntityMetadata{T}"/>.
    /// </typeparam>
    /// <param name="connection">An <see cref="OracleConnection"/> instance.</param>
    /// <param name="entities">The entities to insert.</param>
    /// <param name="options">Optional bulk operation options. Defaults to <see cref="BulkOptions.Default"/>.</param>
    /// <param name="transaction">An optional <see cref="OracleTransaction"/> associated with <paramref name="connection"/>.</param>
    /// <param name="configure">An optional delegate to configure the <see cref="OracleBulkCopy"/> instance before execution.</param>
    /// <returns>
    /// A <see cref="BulkInsertResult{T}"/> containing the total number of rows inserted.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="connection"/> or <paramref name="entities"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="transaction"/> does not belong to <paramref name="connection"/>.</exception>
    public static BulkInsertResult<T> BulkInsert<T>(
        OracleConnection connection,
        IEnumerable<T> entities,
        BulkOptions? options = null,
        OracleTransaction? transaction = null,
        Action<OracleBulkCopy>? configure = null)
        where T : IStaticEntityMetadata<T>
    {
        ArgumentNullException.ThrowIfNull(connection);
        ArgumentNullException.ThrowIfNull(entities);

        options ??= BulkOptions.Default;

        if (transaction is not null && !ReferenceEquals(transaction.Connection, connection))
        {
            throw new InvalidOperationException("The provided OracleTransaction does not belong to the specified OracleConnection.");
        }

        var list = entities as IList<T> ?? new List<T>(entities);
        if (list.Count == 0)
        {
            return BulkInsertResult<T>.WithoutIdentities(0);
        }

        var activeColumns = BuildActiveColumnNames(T.GetColumns(), options);

        EnsureConnectionOpen(connection);

        if (transaction is not null)
        {
            ExecuteTransactionalArrayBind(
                connection,
                transaction,
                T.TableName,
                list,
                activeColumns,
                options.TimeoutSeconds);
        }
        else
        {
            ExecuteOracleBulkCopyCore(
                connection,
                T.TableName,
                list,
                activeColumns,
                options.BatchSize,
                options.TimeoutSeconds,
                configure);
        }

        return options.ReturnIdentities
            ? new BulkInsertResult<T>(list.Count, list as IReadOnlyList<T> ?? new List<T>(list))
            : BulkInsertResult<T>.WithoutIdentities(list.Count);
    }

    /// <summary>
    /// Synchronously bulk-inserts a collection of entities using a generic database connection.
    /// </summary>
    /// <typeparam name="T">The entity type. Must implement <see cref="IStaticEntityMetadata{T}"/>.</typeparam>
    /// <param name="connection">A database connection (must be an <see cref="OracleConnection"/>).</param>
    /// <param name="entities">The entities to insert.</param>
    /// <param name="options">Optional bulk operation options.</param>
    /// <param name="transaction">An optional database transaction (must be an <see cref="OracleTransaction"/> if provided).</param>
    /// <param name="configure">An optional delegate to configure the <see cref="OracleBulkCopy"/> instance before execution.</param>
    /// <returns>
    /// A <see cref="BulkInsertResult{T}"/> containing the total number of rows inserted.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="connection"/> or <paramref name="entities"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="connection"/> is not an <see cref="OracleConnection"/>, or <paramref name="transaction"/> is not an <see cref="OracleTransaction"/>.</exception>
    public static BulkInsertResult<T> BulkInsert<T>(
        IDbConnection connection,
        IEnumerable<T> entities,
        BulkOptions? options = null,
        IDbTransaction? transaction = null,
        Action<OracleBulkCopy>? configure = null)
        where T : IStaticEntityMetadata<T>
    {
        ArgumentNullException.ThrowIfNull(connection);
        ArgumentNullException.ThrowIfNull(entities);

        if (connection is not OracleConnection oracleConn)
        {
            throw new InvalidOperationException(
                $"{nameof(OracleBulkCopyStrategy)}.{nameof(BulkInsert)} requires an {nameof(OracleConnection)}.");
        }

        if (transaction is not null && transaction is not OracleTransaction)
        {
            throw new InvalidOperationException(
                $"{nameof(OracleBulkCopyStrategy)}.{nameof(BulkInsert)} requires an {nameof(OracleTransaction)}.");
        }

        return BulkInsert<T>(oracleConn, entities, options, transaction as OracleTransaction, configure);
    }

    /// <summary>
    /// Executes a configured bulk insert operation against the specified Oracle destination table using <see cref="OracleBulkCopy"/>.
    /// </summary>
    /// <typeparam name="T">
    /// The entity type. Must implement <see cref="IStaticEntityMetadata{T}"/>.
    /// </typeparam>
    /// <param name="operation">The bulk insert operation containing the entity data and column selection rules.</param>
    /// <param name="connection">An <see cref="OracleConnection"/> instance.</param>
    /// <param name="destinationTableName">The name of the Oracle table to copy rows into.</param>
    /// <param name="configure">An optional delegate to configure the <see cref="OracleBulkCopy"/> instance before execution.</param>
    /// <exception cref="ArgumentNullException"><paramref name="operation"/> or <paramref name="connection"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="destinationTableName"/> is <see langword="null"/>, empty, or consists only of white-space characters.</exception>
    /// <exception cref="NotSupportedException"><paramref name="operation"/> is not a bulk insert operation.</exception>
    public static void ExecuteBulkCopy<T>(
        this IBulkOperation<T> operation,
        OracleConnection connection,
        string destinationTableName,
        Action<OracleBulkCopy>? configure = null)
        where T : IStaticEntityMetadata<T>
    {
        ArgumentNullException.ThrowIfNull(operation);
        ArgumentNullException.ThrowIfNull(connection);
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationTableName);

        if (operation is not BulkInsertOperation<T> insertOperation)
        {
            throw new NotSupportedException(
                $"{nameof(OracleBulkCopyStrategy)}.{nameof(ExecuteBulkCopy)} only supports bulk insert operations constructed via Sql.Bulk<T>(entities).Insert(), but received '{operation.GetType().Name}'.");
        }

        var list = insertOperation.Entities as IList<T> ?? new List<T>(insertOperation.Entities);
        if (list.Count == 0)
        {
            return;
        }

        var activeColumns = BuildActiveColumnNamesFromRules(list, insertOperation.Rules);

        EnsureConnectionOpen(connection);

        ExecuteOracleBulkCopyCore(
            connection,
            destinationTableName,
            list,
            activeColumns,
            insertOperation.BatchSize,
            BulkOptions.Default.TimeoutSeconds,
            configure);
    }

    internal static List<string> BuildActiveColumnNames(
        ReadOnlySpan<ColumnMetadata> columns,
        BulkOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var names = new List<string>(columns.Length);
        for (int i = 0; i < columns.Length; i++)
        {
            var col = columns[i];
            if (col.HasFlag(ColumnFlags.Computed))
            {
                continue;
            }

            if (col.HasFlag(ColumnFlags.Identity))
            {
                if (!options.ReturnIdentities)
                {
                    continue;
                }
            }
            else if (col.HasFlag(ColumnFlags.GeneratedAlways))
            {
                continue;
            }

            names.Add(col.Name);
        }

        return names;
    }

    internal static List<string> BuildActiveColumnNamesFromRules<T>(
        T sampleEntity,
        List<IColumnSelectionRule<T>> rules)
        where T : IStaticEntityMetadata<T>
    {
        ArgumentNullException.ThrowIfNull(rules);

        int colCount = T.ColumnCount;
        bool[] maskArray = ArrayPool<bool>.Shared.Rent(colCount);
        try
        {
            Span<bool> mask = new Span<bool>(maskArray, 0, colCount);
            ColumnSelectionEngine<T>.SelectColumns(
                sampleEntity,
                SqlOperation.Insert,
                CollectionsMarshal.AsSpan(rules),
                mask);

            var activeNames = new List<string>(colCount);
            for (int i = 0; i < colCount; i++)
            {
                if (mask[i])
                {
                    activeNames.Add(T.GetColumnName(i));
                }
            }

            return activeNames;
        }
        finally
        {
            ArrayPool<bool>.Shared.Return(maskArray);
        }
    }

    internal static List<string> BuildActiveColumnNamesFromRules<T>(
        IList<T> entities,
        List<IColumnSelectionRule<T>> rules)
        where T : IStaticEntityMetadata<T>
    {
        ArgumentNullException.ThrowIfNull(entities);
        ArgumentNullException.ThrowIfNull(rules);

        if (entities.Count == 0)
        {
            return new List<string>(0);
        }

        if (entities.Count == 1)
        {
            return BuildActiveColumnNamesFromRules(entities[0], rules);
        }

        int colCount = T.ColumnCount;
        bool[] combinedMaskArray = ArrayPool<bool>.Shared.Rent(colCount);
        bool[] entityMaskArray = ArrayPool<bool>.Shared.Rent(colCount);
        try
        {
            Span<bool> combinedMask = new Span<bool>(combinedMaskArray, 0, colCount);
            Span<bool> entityMask = new Span<bool>(entityMaskArray, 0, colCount);
            combinedMask.Clear();

            var rulesSpan = CollectionsMarshal.AsSpan(rules);
            for (int e = 0; e < entities.Count; e++)
            {
                ColumnSelectionEngine<T>.SelectColumns(
                    entities[e],
                    SqlOperation.Insert,
                    rulesSpan,
                    entityMask);

                for (int c = 0; c < colCount; c++)
                {
                    if (entityMask[c])
                    {
                        combinedMask[c] = true;
                    }
                }
            }

            var activeNames = new List<string>(colCount);
            for (int i = 0; i < colCount; i++)
            {
                if (combinedMask[i])
                {
                    activeNames.Add(T.GetColumnName(i));
                }
            }

            return activeNames;
        }
        finally
        {
            ArrayPool<bool>.Shared.Return(entityMaskArray);
            ArrayPool<bool>.Shared.Return(combinedMaskArray);
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Requires live Oracle Database; covered by integration tests.")]
    private static async Task EnsureConnectionOpenAsync(OracleConnection connection, CancellationToken cancellationToken)
    {
        if (connection.State != ConnectionState.Open)
        {
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Requires live Oracle Database; covered by integration tests.")]
    private static void EnsureConnectionOpen(OracleConnection connection)
    {
        if (connection.State != ConnectionState.Open)
        {
            connection.Open();
        }
    }

    internal static string BuildTransactionalInsertSql(string destinationTableName, IReadOnlyList<string> activeColumns)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationTableName);
        ArgumentNullException.ThrowIfNull(activeColumns);
        if (activeColumns.Count == 0)
        {
            throw new InvalidOperationException("At least one active column is required for transactional Oracle bulk insert.");
        }

        var sb = new System.Text.StringBuilder(128);
        sb.Append("INSERT INTO ").Append(EscapeOracleIdentifier(destinationTableName)).Append(" (");
        for (int i = 0; i < activeColumns.Count; i++)
        {
            if (i > 0)
            {
                sb.Append(", ");
            }

            sb.Append(EscapeOracleIdentifier(activeColumns[i]));
        }

        sb.Append(") VALUES (");
        for (int i = 0; i < activeColumns.Count; i++)
        {
            if (i > 0)
            {
                sb.Append(", ");
            }

            sb.Append(":p").Append(i.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        sb.Append(')');
        return sb.ToString();
    }

    private static string EscapeOracleIdentifier(string identifier)
    {
        if (identifier.IndexOf('.') < 0)
        {
            return $"\"{identifier.ToUpperInvariant().Replace("\"", "\"\"")}\"";
        }

        var parts = identifier.Split('.');
        for (int i = 0; i < parts.Length; i++)
        {
            parts[i] = $"\"{parts[i].ToUpperInvariant().Replace("\"", "\"\"")}\"";
        }

        return string.Join(".", parts);
    }

    [ExcludeFromCodeCoverage(Justification = "Requires live Oracle Database; covered by integration tests.")]
    private static async Task ExecuteTransactionalArrayBindAsync<T>(
        OracleConnection connection,
        OracleTransaction transaction,
        string destinationTableName,
        IList<T> entities,
        List<string> activeColumns,
        int timeoutSeconds,
        CancellationToken cancellationToken)
        where T : IStaticEntityMetadata<T>
    {
        using var command = CreateTransactionalArrayBindCommand(connection, transaction, destinationTableName, entities, activeColumns, timeoutSeconds);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    [ExcludeFromCodeCoverage(Justification = "Requires live Oracle Database; covered by integration tests.")]
    private static void ExecuteTransactionalArrayBind<T>(
        OracleConnection connection,
        OracleTransaction transaction,
        string destinationTableName,
        IList<T> entities,
        List<string> activeColumns,
        int timeoutSeconds)
        where T : IStaticEntityMetadata<T>
    {
        using var command = CreateTransactionalArrayBindCommand(connection, transaction, destinationTableName, entities, activeColumns, timeoutSeconds);
        command.ExecuteNonQuery();
    }

    [ExcludeFromCodeCoverage(Justification = "Requires live Oracle Database; covered by integration tests.")]
    private static OracleCommand CreateTransactionalArrayBindCommand<T>(
        OracleConnection connection,
        OracleTransaction transaction,
        string destinationTableName,
        IList<T> entities,
        List<string> activeColumns,
        int timeoutSeconds)
        where T : IStaticEntityMetadata<T>
    {
        var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.BindByName = true;
        command.CommandTimeout = timeoutSeconds;
        command.CommandText = BuildTransactionalInsertSql(destinationTableName, activeColumns);
        command.ArrayBindCount = entities.Count;

        using var reader = new OracleEntityDataReader<T>(entities);
        var columnArrays = new object[activeColumns.Count][];
        var ordinals = new int[activeColumns.Count];
        for (int c = 0; c < activeColumns.Count; c++)
        {
            columnArrays[c] = new object[entities.Count];
            ordinals[c] = reader.GetOrdinal(activeColumns[c]);
        }

        int rowIdx = 0;
        while (reader.Read())
        {
            for (int c = 0; c < activeColumns.Count; c++)
            {
                var val = reader.GetValue(ordinals[c]);
                columnArrays[c][rowIdx] = val is bool b ? (b ? 1 : 0) : (val ?? DBNull.Value);
            }

            rowIdx++;
        }

        for (int c = 0; c < activeColumns.Count; c++)
        {
            var param = command.CreateParameter();
            param.ParameterName = $"p{c.ToString(System.Globalization.CultureInfo.InvariantCulture)}";
            param.Value = columnArrays[c];
            command.Parameters.Add(param);
        }

        return command;
    }

    [ExcludeFromCodeCoverage(Justification = "Requires live Oracle Database; covered by integration tests.")]
    private static void ExecuteOracleBulkCopyCore<T>(
        OracleConnection connection,
        string destinationTableName,
        IList<T> entities,
        List<string> activeColumns,
        int batchSize,
        int timeoutSeconds,
        Action<OracleBulkCopy>? configure)
        where T : IStaticEntityMetadata<T>
    {
        using var bulkCopy = new OracleBulkCopy(connection, OracleBulkCopyOptions.Default)
        {
            DestinationTableName = destinationTableName,
            BatchSize = batchSize,
            BulkCopyTimeout = timeoutSeconds
        };

        for (int i = 0; i < activeColumns.Count; i++)
        {
            string colName = activeColumns[i];
            bulkCopy.ColumnMappings.Add(colName, colName);
        }

        configure?.Invoke(bulkCopy);

        using var reader = new OracleEntityDataReader<T>(entities);
        bulkCopy.WriteToServer(reader);
    }
}
