// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using EricksonLopez.Pagination.Abstractions;
using EricksonLopez.Result;
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.Abstractions.Nodes;
using EricksonLopez.SqlBuilder.Annotations;
using EricksonLopez.SqlBuilder.Builders;
using EricksonLopez.SqlBuilder.Dapper;
using EricksonLopez.SqlBuilder.Filters;
using EricksonLopez.SqlBuilder.PostgreSql;
using EricksonLopez.SqlBuilder.Sqlite;
using EricksonLopez.SqlBuilder.SqlServer;
using Microsoft.Data.Sqlite;

namespace EricksonLopez.SqlBuilder.Showcase.Levels;

[SqlEntity("pipeline_accounts")]
public partial class PipelineAccount
{
    [DatabaseGenerated]
    [Indexed]
    public int Id { get; set; }
    [Indexed]
    public string Code { get; set; } = string.Empty;
    public decimal Balance { get; set; }
    public bool IsActive { get; set; }
}

[SqlEntity("pipeline_orders")]
public partial class PipelineOrder
{
    [DatabaseGenerated]
    [Indexed]
    public int Id { get; set; }
    [Indexed]
    public int AccountId { get; set; }
    [Indexed]
    public decimal Amount { get; set; }
    public string Status { get; set; } = string.Empty;
}

public sealed class Level04_PipelinesAndCompileTimeTooling : ILevel
{
    public int LevelNumber => 4;
    public string Title => "Pipelines, Joins, CASE & Compile-Time Source Generators";

    public async Task RunAsync()
    {
        Console.WriteLine("\n=== LEVEL 04: PIPELINES & COMPILE-TIME TOOLING ===");

        DapperExtensions.RegisterCompiler<SqliteConnection>(() => new SqliteCompiler());
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        await connection.ExecuteAsync(@"
            CREATE TABLE pipeline_accounts (id INTEGER PRIMARY KEY, code TEXT NOT NULL, balance DECIMAL NOT NULL, is_active BOOLEAN NOT NULL);
            CREATE TABLE pipeline_orders (id INTEGER PRIMARY KEY AUTOINCREMENT, account_id INTEGER NOT NULL, amount DECIMAL NOT NULL, status TEXT NOT NULL);
            INSERT INTO pipeline_accounts VALUES (1, 'ACC-01', 1000, 1), (2, 'ACC-02', 50, 1), (3, 'ACC-03', 5000, 0);
            INSERT INTO pipeline_orders (account_id, amount, status) VALUES (1, 200, 'completed'), (1, 150, 'completed'), (2, 75, 'pending');
        ");

        var sqlite = new SqliteCompiler();
        var sqlServer = new SqlServerCompiler();
        var postgres = new PostgreSqlCompiler();

        // 1. Roslyn Source Generators (SqlEntityGenerator, FilterGenerator, MultiMapDescriptorGenerator)
        var alias = new PipelineAccount.SqlAlias("pa");
        string[] indexed = new PipelineAccount().GetIndexedColumns();
        var generatedFilter = new PipelineAccountFilter
        {
            IsActiveEq = true,
            BalanceGt = 100m,
            CodeStartsWith = "ACC-"
        };
        SelectQuery<PipelineAccount> genFilteredQuery = generatedFilter.Apply(Sql.From<PipelineAccount>())
            .WhereCodeContains("01")
            .WhereCodeNotEq("BLOCKED");

        Func<System.Data.IDataReader, object> multiMapFactory = PipelineAccount.GetMultiMapReaderFactory();
        Func<System.Data.IDataReader, PipelineAccount> typedFactory = PipelineAccount.GetTypedReaderFactory();
        _ = PipelineAccount.Metadata;
        _ = PipelineAccount.SelectAllTemplate;
        _ = PipelineAccount.PropertyMap;
        _ = new PipelineAccount.Parser();
        Console.WriteLine($"[+] SourceGen Table={PipelineAccount.TableName}, Alias.Code={alias.Code}, Indexed={string.Join(",", indexed)}, MultiMapFactory={multiMapFactory is not null}, TypedFactory={typedFactory is not null}");

        // 2. Functional Result Integration (ToResultAsync & ToPagedListAsync)
        Result<IReadOnlyList<PipelineAccount>> accountsResult = await genFilteredQuery.ToResultAsync(connection);
        Result<IPagedList<PipelineAccount>> pagedAccountsResult = await Sql.From<PipelineAccount>()
            .OrderBy(a => a.Id)
            .ToPagedListAsync(connection, pageNumber: 1, pageSize: 2);
        Console.WriteLine($"[+] ToResultAsync Success={accountsResult.IsSuccess}, Count={accountsResult.Value?.Count ?? 0}; PagedSuccess={pagedAccountsResult.IsSuccess}");

        // 3. Transaction + CASE Expression (both Configure lambda & explicit CaseNode implicit conversion)
        using (var tx = connection.BeginTransaction())
        {
            await connection.ExecuteAsync(
                Sql.Update<PipelineAccount>().Set(a => a.Balance, 950m).Where(a => a.Id == 1),
                tx);
            tx.Commit();
        }

        CaseNode explicitCase = new CaseExpressionBuilder()
            .When("status = {0}", "completed").Then("'DONE'")
            .When("status = {0}", "pending").Then("'WAIT'")
            .Else("'OTHER'")
            .As("status_badge");

        SqlResult caseSql = Sql.From<PipelineOrder>()
            .SelectCase(c => c.When("amount > {0}", 100m).Then("'HIGH'").Else("'LOW'").As("tier"))
            .SelectCase(explicitCase)
            .Build(sqlite);
        Console.WriteLine($"[+] SelectCase SQL: {caseSql.Sql}");

        // 4. All Join, SubqueryJoin, LateralJoin, and Apply overloads
        SelectQuery<PipelineOrder> orderAgg = Sql.From<PipelineOrder>()
            .Select("account_id")
            .AsSum("amount", "total_amount")
            .GroupBy("account_id");
        SelectQuery<PipelineOrder> topOrder = Sql.From<PipelineOrder>()
            .Where($"account_id = pipeline_accounts.id")
            .OrderByDescending(o => o.Amount)
            .Limit(1);

        SqlResult joinVariantsSql = Sql.From<PipelineAccount>()
            .InnerJoin("pipeline_orders", "o", "pipeline_accounts.id = o.account_id")
            .LeftJoin("pipeline_orders", "lo", "pipeline_accounts.id = lo.account_id")
            .RightJoin("pipeline_orders", "ro", "pipeline_accounts.id = ro.account_id")
            .FullJoin("pipeline_orders", "fo", "pipeline_accounts.id = fo.account_id")
            .CrossJoin("pipeline_orders", "co")
            .Select("id")
            .Build(sqlServer);

        SqlResult typedJoinSql = Sql.From<PipelineAccount>()
            .Join<PipelineOrder>((a, o) => a.Id == o.AccountId)
            .JoinSubquery(orderAgg, "oa", "pipeline_accounts.id = oa.account_id")
            .JoinSubquery<PipelineOrder>(orderAgg, "oa2", (a, o) => a.Id == o.AccountId)
            .LeftJoinSubquery(orderAgg, "loa", "pipeline_accounts.id = loa.account_id")
            .LeftJoinSubquery<PipelineOrder>(orderAgg, "loa2", (a, o) => a.Id == o.AccountId)
            .Build(sqlite);

        SqlResult lateralSql = Sql.From<PipelineAccount>()
            .LateralJoin(topOrder, "lat1")
            .LateralJoin<PipelineOrder>(topOrder, "lat2", (a, o) => a.Id == o.AccountId)
            .LateralJoin<PipelineOrder>(q => q.Where(o => o.Amount > 10m).Limit(1), "lat3")
            .LateralJoin<PipelineOrder>(q => q.Where(o => o.Amount > 10m).Limit(1), "lat4", (a, o) => a.Id == o.AccountId)
            .LateralLeftJoin(topOrder, "latl1")
            .LateralLeftJoin<PipelineOrder>(topOrder, "latl2", (a, o) => a.Id == o.AccountId)
            .LateralLeftJoin<PipelineOrder>(q => q.Limit(1), "latl3")
            .LateralLeftJoin<PipelineOrder>(q => q.Limit(1), "latl4", (a, o) => a.Id == o.AccountId)
            .Build(postgres);

#pragma warning disable ESQL020 // Verified dialect-specific SqlServerCompiler target
        SqlResult applySql = Sql.From<PipelineAccount>()
            .CrossApply(topOrder, "ca1")
            .CrossApply<PipelineOrder>(q => q.Limit(1), "ca2")
            .OuterApply(topOrder, "oa1")
            .OuterApply<PipelineOrder>(q => q.Limit(1), "oa2")
            .Build(sqlServer);
#pragma warning restore ESQL020

        Console.WriteLine($"[+] JoinVariants={joinVariantsSql.Sql.Length}c, TypedJoin={typedJoinSql.Sql.Length}c, Lateral={lateralSql.Sql.Length}c, Apply={applySql.Sql.Length}c");

        // 5. Exists, Set Operations, Derived Tables, RawSelect, RawJoin, Scalar Select
        SelectQuery<PipelineOrder> completedSub = Sql.From<PipelineOrder>().Where(o => o.Status == "completed");
        SelectQuery<PipelineOrder> pendingSub = Sql.From<PipelineOrder>().Where(o => o.Status == "pending");

        SqlResult existsSql = Sql.From<PipelineAccount>()
            .WhereExists(completedSub)
            .OrExists(pendingSub)
            .WhereNotExists(pendingSub)
            .OrNotExists(completedSub)
            .Build(sqlite);

        SqlResult setOpsSql = completedSub.Select("account_id")
            .Union(pendingSub.Select("account_id"))
            .UnionAll(pendingSub.Select("account_id"))
            .Intersect(pendingSub.Select("account_id"))
            .IntersectAll(pendingSub.Select("account_id"))
            .Except(pendingSub.Select("account_id"))
            .ExceptAll(pendingSub.Select("account_id"))
            .Build(sqlServer);

        SqlResult derivedSql = Sql.From<PipelineAccount>()
            .From(orderAgg, "agg")
            .RawSelect($"agg.account_id, agg.total_amount")
            .Select(Sql.From<PipelineOrder>().AsCount("cnt"), "Id")
            .RawSelect($"'USD' AS currency")
            .RawJoin($"LEFT JOIN pipeline_orders po ON agg.account_id = po.account_id AND po.amount > {10m}")
            .Alias("pipeline_summary")
            .Distinct()
            .Build(sqlite);

        Console.WriteLine($"[+] Exists={existsSql.Sql.Length}c, SetOps={setOpsSql.Sql.Length}c, Derived={derivedSql.Sql.Length}c");
        Console.WriteLine("[OK] Level 04 completed.\n");
    }
}
