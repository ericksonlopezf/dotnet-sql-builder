// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.Abstractions.Nodes;
using EricksonLopez.SqlBuilder.Annotations;
using EricksonLopez.SqlBuilder.Dapper;
using EricksonLopez.SqlBuilder.MariaDb;
using EricksonLopez.SqlBuilder.MySql;
using EricksonLopez.SqlBuilder.OpenTelemetry;
using EricksonLopez.SqlBuilder.Oracle;
using EricksonLopez.SqlBuilder.PostgreSql;
using EricksonLopez.SqlBuilder.Sqlite;
using EricksonLopez.SqlBuilder.SqlServer;
using EricksonLopez.SqlBuilder.Testing;
using EricksonLopez.SqlBuilder.Testing.DataBuilders;
using EricksonLopez.SqlBuilder.Testing.Domain;
using EricksonLopez.SqlBuilder.Testing.Seeders;
using Microsoft.Data.Sqlite;

namespace EricksonLopez.SqlBuilder.Showcase.Levels;

[SqlEntity("telemetry_reports")]
public partial class TelemetryReport
{
    [DatabaseGenerated]
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public int Year { get; set; }
    [Indexed]
    public decimal Revenue { get; set; }
}

public sealed class TelemetryReportSummary
{
    public string Title { get; set; } = string.Empty;
    public decimal Revenue { get; set; }
}

public sealed class Level09_SatellitePackagesAndAdapters : ILevel
{
    public int LevelNumber => 9;
    public string Title => "Official Satellite Packages & Dialect Adapters";

    public async Task RunAsync()
    {
        Console.WriteLine("\n=== LEVEL 09: SATELLITE PACKAGES & ADAPTERS ===");

        DapperExtensions.RegisterCompiler<SqliteConnection>(() => new SqliteCompiler());
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        await connection.ExecuteAsync(@"
            CREATE TABLE telemetry_reports (id INTEGER PRIMARY KEY AUTOINCREMENT, title TEXT NOT NULL, year INTEGER NOT NULL, revenue DECIMAL NOT NULL);
            INSERT INTO telemetry_reports (title, year, revenue) VALUES ('Q1', 2024, 150000), ('Q2', 2024, 210000);
        ");

        var sqlite = new SqliteCompiler();
        var pg = new PostgreSqlCompiler();
        var my = new MySqlCompiler();
        var maria = new MariaDbCompiler();
        var ora = new OracleCompiler(OracleDialectVersion.Oracle12cPlus);
        var mssql = new SqlServerCompiler();

        // 1. PostgreSQL Satellite Extensions + CopyQuery<T> + Npgsql types
        SelectQuery<Customer> pgExtended = Sql.From<Customer>()
            .DistinctOn("id")
            .WhereILike("name", "acme%")
            .WhereJsonbContains("email", "{}")
            .WhereJsonbExists("email", "verified")
            .WhereJsonPath("email", "$.domain")
            .WhereAny("id", new[] { 1, 2 })
            .WhereAll("id", new[] { 1, 2 })
            .WhereArrayContains("id", new[] { 1 })
            .WhereArrayOverlaps("id", new[] { 1, 2 })
            .WherePgEnum("name", "status_enum", "ACTIVE")
            .WhereComposite("name", "address_type", "NYC", "US")
            .FromUnnest("u_rows", new[] { 1, 2 })
            .JoinLateral(Sql.From<Order>().Limit(1), "lat_o")
            .SelectFilter($"COUNT(*)", $"id > {0}", "active_cnt");

        SqlResult pgCompiled = pgExtended.Build(pg);
        var copyQuery = new CopyQuery<Customer>(["id", "name", "email"]);
        SqlResult copyResult = copyQuery.Build(pg);
        PostgreSqlTypeHandlerRegistrar.RegisterJsonbHandler<Customer>();
        PostgreSqlTypeHandlerRegistrar.RegisterJsonbHandlers(() => { });
        Console.WriteLine($"[+] PostgreSQL extensions={pgCompiled.Sql.Length}c, CopyQuery={copyResult.Sql}");

        // 2. MySQL & MariaDB Satellite Extensions
        SelectQuery<Customer> myQuery = Sql.From<Customer>();
        myQuery = MySqlExtensions.WhereJsonExtract(myQuery, "email", "$.domain", "acme.com");
        myQuery = MySqlExtensions.SelectJsonArrayAgg(myQuery, "id", "id_array");
        myQuery = MySqlExtensions.SelectJsonObjectAgg(myQuery, "id", "name", "name_map");
        myQuery = MySqlExtensions.WhereFullText(myQuery, "acme", "name", "email");
        myQuery = MySqlExtensions.Page(myQuery, 1, 10);
        string dupMy = MySqlExtensions.BuildOnDuplicateKeyUpdate("name", "email");

        SelectQuery<Customer> mariaQuery = Sql.From<Customer>();
        mariaQuery = MariaDbExtensions.WhereJsonExtract(mariaQuery, "email", "$.domain", "acme.com");
        mariaQuery = MariaDbExtensions.SelectJsonArrayAgg(mariaQuery, "id", "id_array");
        mariaQuery = MariaDbExtensions.SelectJsonObjectAgg(mariaQuery, "id", "name", "name_map");
        mariaQuery = MariaDbExtensions.WhereFullText(mariaQuery, "acme", "name");
        mariaQuery = MariaDbExtensions.Page(mariaQuery, 1, 10);
        string dupMaria = MariaDbExtensions.BuildOnDuplicateKeyUpdate("name");
        Console.WriteLine($"[+] MySQL={myQuery.Build(my).Sql.Length}c ({dupMy.Length}c), MariaDB={mariaQuery.Build(maria).Sql.Length}c ({dupMaria.Length}c)");

        // 3. ProviderCapabilities across all 6 compilers
        Console.WriteLine($"[+] Capabilities: PG.Lateral={pg.SupportsCapability(ProviderCapability.Lateral)}, MSSQL.Apply={mssql.SupportsCapability(ProviderCapability.Apply)}, ORA.Merge={ora.SupportsCapability(ProviderCapability.Merge)}, SQLite.Returning={sqlite.SupportsCapability(ProviderCapability.Returning)}");

        // 4. OpenTelemetry Instrumentation
        SelectQuery<TelemetryReport> taggedQuery = Sql.From<TelemetryReport>()
            .Where(r => r.Year == 2024)
            .WithTag("telemetry-report-q1");
        using Activity? activity = SqlBuilderInstrumentation.StartQueryActivity(taggedQuery, "showcase_db", sqlite);
        string dbSystem = SqlBuilderInstrumentation.ResolveDbSystem(pg);
        using DiagnosticActivityScope scope = DiagnosticActivityScope.Start("ShowcaseSpan");
        Console.WriteLine($"[+] OpenTelemetry DbSystem={dbSystem}, ActivityStarted={activity is not null}, ScopeActive={scope is not null}");

        // 5. Dapper Projection + Result + Testing package assertions/seeders
        IEnumerable<TelemetryReportSummary> projected = await connection.QueryAsync<TelemetryReportSummary>(
            taggedQuery.ProjectTo<TelemetryReport, TelemetryReportSummary>());
        var toRes = await taggedQuery.ToResultAsync(connection);
        var pagedRes = await taggedQuery.OrderByDescending(r => r.Revenue).ToPagedListAsync(connection, 1, 2);

        StandardDataset dataset = TestDataSeeder.Generate(42);
        Customer builtCustomer = new CustomerBuilder().WithId(1).WithName("Acme").WithEmail("a@acme.com").WithPhone("555").WithActive(true).Build();
        SelectQuery<Customer> assertQuery = Sql.From<Customer>().Where(c => c.Id == builtCustomer.Id);
        QueryAssert.SqlMatchesSqlite(assertQuery, "SELECT * FROM \"customers\" WHERE (id = @p0)");
        QueryComparerResult cmp = QueryComparer.Compare(assertQuery, assertQuery, sqlite);
        Console.WriteLine($"[+] Projected={projected.Count()}, ToResult={toRes.IsSuccess}, Paged={pagedRes.IsSuccess}, DatasetCustomers={dataset.Customers.Count}, QueryComparerEqual={cmp.AreEqual}");
        Console.WriteLine("[OK] Level 09 completed.\n");
    }
}
