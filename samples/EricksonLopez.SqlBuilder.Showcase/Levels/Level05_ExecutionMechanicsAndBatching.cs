// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Dapper;
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.Annotations;
using EricksonLopez.SqlBuilder.Aot;
using EricksonLopez.SqlBuilder.Builders.Bulk;
using EricksonLopez.SqlBuilder.Builders.Bulk.Operations;
using EricksonLopez.SqlBuilder.Dapper;
using EricksonLopez.SqlBuilder.Dapper.Aot;
using EricksonLopez.SqlBuilder.PostgreSql;
using EricksonLopez.SqlBuilder.Sqlite;
using Microsoft.Data.Sqlite;

namespace EricksonLopez.SqlBuilder.Showcase.Levels;

[SqlEntity("exec_logs")]
public partial class ExecutionLog
{
    [DatabaseGenerated]
    [Indexed]
    public int Id { get; set; }
    public string Message { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

[SqlEntity("exec_owners")]
public partial class ExecutionOwner
{
    [DatabaseGenerated]
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public sealed class Level05_ExecutionMechanicsAndBatching : ILevel
{
    public int LevelNumber => 5;
    public string Title => "Execution Mechanics, Batching, AOT & Streaming";

    public async Task RunAsync()
    {
        Console.WriteLine("\n=== LEVEL 05: EXECUTION MECHANICS & BATCHING ===");

        DapperExtensions.RegisterCompiler<SqliteConnection>(() => new SqliteCompiler());
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        await connection.ExecuteAsync(@"
            CREATE TABLE exec_owners (id INTEGER PRIMARY KEY AUTOINCREMENT, name TEXT NOT NULL);
            CREATE TABLE exec_logs (id INTEGER PRIMARY KEY AUTOINCREMENT, message TEXT NOT NULL, created_at DATETIME NOT NULL);
            INSERT INTO exec_owners (name) VALUES ('Platform Team');
        ");

        var sqlite = new SqliteCompiler();

        // 1. BulkBuilder<T> pipeline (Insert, Update, Upsert, Merge, InsertIgnore)
        ExecutionLog[] batch = Enumerable.Range(1, 20)
            .Select(i => new ExecutionLog { Message = $"Batch entry #{i}", CreatedAt = DateTime.UtcNow })
            .ToArray();

        BulkBuilder<ExecutionLog> bulkBuilder = Sql.Bulk(batch)
            .WithBatchSize(10)
            .IgnoreNulls()
            .ExcludeGenerated()
            .Only(1, 2);

        IBulkOperation<ExecutionLog> insertOp = bulkBuilder.Insert();
        IBulkOperation<ExecutionLog> updateOp = bulkBuilder.Update();
        IBulkOperation<ExecutionLog> upsertOp = bulkBuilder.Upsert();
        IBulkOperation<ExecutionLog> mergeOp = bulkBuilder.Merge();
        IBulkOperation<ExecutionLog> insertIgnoreOp = bulkBuilder.InsertIgnore();
        _ = (insertOp, updateOp, upsertOp, mergeOp, insertIgnoreOp);

        int insertedCount = await connection.BulkInsertAsync(batch);
        SqlResult multiRowBatch = Sql.BulkInsert(batch.Take(2)).Build(sqlite);
        await connection.ExecuteBulkAsync(new BulkSqlResult([multiRowBatch]));

        // PostgreSQL native UNNEST AOT bulk SQL generation
        BulkSqlResult pgUnnestBulk = new PostgreSqlRenderer(new PostgreSqlCompiler())
            .RenderBulkInsert(batch.Take(2), new(), 100);
        Console.WriteLine($"[+] BulkInsertAsync inserted {insertedCount} rows; PG UNNEST SQL={pgUnnestBulk.Batches[0].Sql}");

        // 2. Native AOT Execution (AotQueryExecutor, AotConnectionExtensions, AotDapperExtensions)
        SelectQuery<ExecutionLog> aotSelect = Sql.From<ExecutionLog>().OrderBy(l => l.Id).Limit(5);
        SqlResult compiledSelect = aotSelect.Build(sqlite);
        SqlResult compiledCount = Sql.From<ExecutionLog>().AsCount("cnt").Build(sqlite);

        IReadOnlyList<ExecutionLog> aotList1 = await AotConnectionExtensions.AotQueryAsync<ExecutionLog>(connection, compiledSelect);
        IReadOnlyList<ExecutionLog> aotList2 = await AotDapperExtensions.AotQueryAsync(connection, compiledSelect, ExecutionLog.GetReaderParser());
        ExecutionLog? aotFirst = await AotConnectionExtensions.AotQueryFirstOrDefaultAsync<ExecutionLog>(connection, compiledSelect);
        ExecutionLog aotSingle = await AotConnectionExtensions.AotQuerySingleAsync<ExecutionLog>(
            connection,
            Sql.From<ExecutionLog>().Where(l => l.Id == 1).Build(sqlite));
        long scalarCount = await AotDapperExtensions.AotExecuteScalarAsync<long>(connection, compiledCount);
        int affected = await AotDapperExtensions.AotExecuteAsync(
            connection,
            Sql.Update<ExecutionLog>().Set(l => l.Message, "Updated via AOT").Where(l => l.Id == 1).Build(sqlite));

        // Direct AotQueryExecutor calls (zero reflection)
        IReadOnlyList<ExecutionLog> execList = await AotQueryExecutor.QueryAsync(connection, compiledSelect, ExecutionLog.GetReaderParser());
        ExecutionLog? execFirst = await AotQueryExecutor.QueryFirstOrDefaultAsync(connection, compiledSelect, ExecutionLog.GetReaderParser());
        ExecutionLog execSingle = await AotQueryExecutor.QuerySingleAsync(
            connection,
            Sql.From<ExecutionLog>().Where(l => l.Id == 1).Build(sqlite),
            ExecutionLog.GetReaderParser());
        long execScalar = await AotQueryExecutor.QueryScalarAsync<long>(connection, compiledCount);
        int execNonQuery = await AotQueryExecutor.ExecuteAsync(
            connection,
            Sql.Update<ExecutionLog>().Set(l => l.Message, "Updated via Executor").Where(l => l.Id == 2).Build(sqlite));

        Console.WriteLine($"[+] AOT Execution: list={aotList1.Count}/{aotList2.Count}, firstId={aotFirst?.Id}, singleId={aotSingle.Id}, count={scalarCount}, updated={affected}/{execNonQuery}, execList={execList.Count}, execFirst={execFirst?.Id}, execSingle={execSingle.Id}, execScalar={execScalar}");

        // 3. Dapper AOT & Sequential & Streaming + Multi-Mapping
        IEnumerable<ExecutionLog> dapperAot = await connection.QueryAotAsync(aotSelect, ExecutionLog.GetReaderParser());
        ExecutionLog? dapperAotFirst = await connection.QueryFirstOrDefaultAotAsync(aotSelect, ExecutionLog.GetReaderParser());
        IEnumerable<string> seqMsgs = await connection.QuerySequentialAsync(aotSelect, r => r.GetString(1));

        int streamCount = 0;
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await foreach (ExecutionLog item in aotSelect.ToStreamAsync(connection, cancellationToken: cts.Token))
        {
            streamCount++;
        }

        await foreach (ExecutionLog item in connection.QueryStreamAsync<ExecutionLog>(aotSelect, cancellationToken: cts.Token))
        {
            _ = item.Id;
            break;
        }

        // Synchronous & Multi-mapping Dapper calls
        IEnumerable<ExecutionLog> syncLogs = connection.Query<ExecutionLog>(aotSelect);
        int syncExec = connection.Execute(Sql.Delete<ExecutionLog>().Where(l => l.Id == 20));

        SelectQuery<ExecutionOwner> multiMapQuery = Sql.From<ExecutionOwner>()
            .Join("exec_logs", "l", "exec_owners.id = l.id")
            .RawSelect($"exec_owners.id, exec_owners.name, l.id, l.message, l.created_at");
        IEnumerable<(ExecutionOwner Owner, ExecutionLog Log)> mappedAsync =
            await connection.QueryAsync<ExecutionOwner, ExecutionLog, (ExecutionOwner, ExecutionLog)>(
                multiMapQuery,
                (o, l) => (o, l),
                splitOn: "id");

        Console.WriteLine($"[+] Streaming={streamCount}, DapperAot={dapperAot.Count()}, First={dapperAotFirst?.Id}, Seq={seqMsgs.Count()}, Sync={syncLogs.Count()}/{syncExec}, MultiMap={mappedAsync.Count()}");
        Console.WriteLine("[OK] Level 05 completed.\n");
    }
}
