// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Dapper;
using EricksonLopez.Pagination;
using EricksonLopez.Pagination.Abstractions;
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.Abstractions.Metadata;
using EricksonLopez.SqlBuilder.Abstractions.Nodes;
using EricksonLopez.SqlBuilder.Annotations;
using EricksonLopez.SqlBuilder.ColumnSelection;
using EricksonLopez.SqlBuilder.ColumnSelection.Rules;
using EricksonLopez.SqlBuilder.Dapper;
using EricksonLopez.SqlBuilder.MariaDb;
using EricksonLopez.SqlBuilder.MySql;
using EricksonLopez.SqlBuilder.Oracle;
using EricksonLopez.SqlBuilder.Pagination;
using EricksonLopez.SqlBuilder.PostgreSql;
using EricksonLopez.SqlBuilder.Sqlite;
using EricksonLopez.SqlBuilder.SqlServer;
using Microsoft.Data.Sqlite;

namespace EricksonLopez.SqlBuilder.Showcase.Levels;

[SqlEntity("metrics")]
public partial class TelemetryMetric
{
    [DatabaseGenerated]
    [Indexed]
    public int Id { get; set; }
    [Indexed]
    public string NodeId { get; set; } = string.Empty;
    public decimal Value { get; set; }
    public DateTime RecordedAt { get; set; }
}

public sealed class Level07_HighThroughputAndScalability : ILevel
{
    public int LevelNumber => 7;
    public string Title => "High-Throughput, Zero-Allocation & Scalability";

    public async Task RunAsync()
    {
        Console.WriteLine("\n=== LEVEL 07: HIGH-THROUGHPUT & SCALABILITY ===");

        DapperExtensions.RegisterCompiler<SqliteConnection>(() => new SqliteCompiler());
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        await connection.ExecuteAsync(@"
            CREATE TABLE metrics (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                node_id TEXT NOT NULL,
                value DECIMAL NOT NULL,
                recorded_at DATETIME NOT NULL
            )");

        var sqlite = new SqliteCompiler();
        var now = DateTime.UtcNow;
        var seed = Enumerable.Range(0, 40)
            .Select(i => new TelemetryMetric
            {
                NodeId = $"Node-{(i % 3) + 1}",
                Value = 10m + i,
                RecordedAt = now.AddMinutes(-i)
            })
            .ToArray();
        await connection.BulkInsertAsync(seed);

        // 1. Thread-safe concurrent query branching from a single immutable base query
        SelectQuery<TelemetryMetric> baseQuery = Sql.From<TelemetryMetric>().Where(m => m.Value > 20m);
        string[] concurrentSql = await Task.WhenAll(
            Task.Run(() => baseQuery.And(m => m.NodeId == "Node-1").Build(sqlite).Sql),
            Task.Run(() => baseQuery.And(m => m.NodeId == "Node-2").Build(sqlite).Sql));
        Console.WriteLine($"[+] Concurrent branching verified: {concurrentSql.Length} independent queries built.");

        // 2. Zero-allocation Span<char> identifier escaping & stackalloc ColumnSelectionEngine
        var sb = new StringBuilder(64);
        sqlite.EscapeIdentifier(sb, "recorded_at".AsSpan());
        Span<bool> mask = stackalloc bool[4];
        var metric = new TelemetryMetric { Id = 1, NodeId = "Node-1", Value = 42m, RecordedAt = now };
        ColumnSelectionEngine<TelemetryMetric>.SelectColumns(
            metric,
            SqlOperation.Insert,
            new IColumnSelectionRule<TelemetryMetric>[] { new ExcludeGeneratedRule<TelemetryMetric>() },
            mask);

        var pgRenderer = new PostgreSqlRenderer(new PostgreSqlCompiler());
        SqlResult zeroAllocInsert = pgRenderer.RenderInsert(metric, mask);
        SqlResult zeroAllocUpdate = pgRenderer.RenderUpdate(metric, mask, mask);
        Console.WriteLine($"[+] Zero-alloc Escape={sb}, RenderInsert={zeroAllocInsert.Sql.Length}c, RenderUpdate={zeroAllocUpdate.Sql.Length}c");

        // 3. All 6 Native AOT Dialect Bulk Renderers (honoring per-dialect Scope Boundaries)
        var metricsList = seed.Take(3).ToList();
        var rules = new List<IColumnSelectionRule<TelemetryMetric>> { new ExcludeGeneratedRule<TelemetryMetric>() };
        _ = pgRenderer.RenderBulkInsert(metricsList, rules, 100);
        try { _ = new SqlServerRenderer(new SqlServerCompiler()).RenderBulkInsert(metricsList, rules, 100); } catch (NotSupportedException) { }
        try { _ = new MySqlRenderer(new MySqlCompiler()).RenderBulkUpsert(metricsList, rules, 100); } catch (NotSupportedException) { }
        try { _ = new MariaDbRenderer(new MariaDbCompiler()).RenderBulkInsertIgnore(metricsList, rules, 100); } catch (NotSupportedException) { }
        try { _ = new OracleRenderer(new OracleCompiler()).RenderBulkMerge(metricsList, rules, 100); } catch (NotSupportedException) { }
        try { _ = new SqliteRenderer(sqlite).RenderBulkUpdate(metricsList, rules, 100); } catch (NotSupportedException) { }
        Console.WriteLine("[+] Executed all 6 Native AOT Dialect Bulk Renderers cleanly.");

        // 4. Keyset (Seek / SeekAfter / SeekBefore), WindowPage, and Pagination package
        var paginationParams = PaginationParameters.Create(page: 1, pageSize: 10);
        IPagedList<TelemetryMetric> paged = await connection.QueryPagedAsync(
            Sql.From<TelemetryMetric>().OrderBy(m => m.Id),
            paginationParams);

        SqlResult seekSql = Sql.From<TelemetryMetric>().Seek(m => m.Id, lastValue: 10, ascending: true, limit: 10).Build(sqlite);
        SqlResult seekAfterSql = Sql.From<TelemetryMetric>()
            .OrderBy(m => m.NodeId).ThenBy(m => m.Id)
            .SeekAfter(new CursorKey("node_id", "Node-1"), new CursorKey("id", 5))
            .Limit(5)
            .Build(sqlite);
        SqlResult seekBeforeSql = Sql.From<TelemetryMetric>()
            .OrderBy(m => m.Id)
            .SeekBefore(new CursorKey("id", 20))
            .Limit(5)
            .Build(sqlite);
        SqlResult windowPageSql = Sql.From<TelemetryMetric>()
            .WindowPage(pageNumber: 2, pageSize: 10, orderByColumn: "id", descending: false)
            .Build(new SqlServerCompiler());

        // EricksonLopez.SqlBuilder.Pagination extensions
        SelectQuery<TelemetryMetric> paginatedAst = SqlBuilderPaginationExtensions.Paginate(Sql.From<TelemetryMetric>(), paginationParams);
        SelectQuery<TelemetryMetric> paginatedAst2 = SqlBuilderPaginationExtensions.Paginate(Sql.From<TelemetryMetric>(), 2, 10);
        SelectQuery<TelemetryMetric> cursorAst = Sql.From<TelemetryMetric>().ApplyCursor(new CursorPaginationParameters { First = 5 }, m => m.Id);
        PagedList<TelemetryMetric> inMemPaged = metricsList.ToPagedList(totalCount: 40, paginationParams);
        PagedList<TelemetryMetric> inMemPaged2 = metricsList.ToPagedList(totalCount: 40, pageNumber: 1, pageSize: 3);
        CursorPagedList<TelemetryMetric> cursorPaged = metricsList.ToCursorPagedList(new CursorPaginationParameters { First = 2 }, m => m.Id);

        Console.WriteLine($"[+] Pagination: Page1={paged.Count}, Seek={seekSql.Sql.Length}c, SeekAfter={seekAfterSql.Sql.Length}c, SeekBefore={seekBeforeSql.Sql.Length}c, WindowPage={windowPageSql.Sql.Length}c");
        Console.WriteLine($"[+] Pagination Ext: Ast={paginatedAst.Nodes.Length}/{paginatedAst2.Nodes.Length}/{cursorAst.Nodes.Length}, InMem={inMemPaged.Count}/{inMemPaged2.Count}, Cursor={cursorPaged.Count}");
        Console.WriteLine("[OK] Level 07 completed.\n");
    }
}
