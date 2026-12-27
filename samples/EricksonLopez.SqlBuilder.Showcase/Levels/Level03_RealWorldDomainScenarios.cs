// Copyright © Erickson Lopez. MIT License.
using System;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using EricksonLopez.Pagination.Abstractions;
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.Abstractions.Nodes;
using EricksonLopez.SqlBuilder.Annotations;
using EricksonLopez.SqlBuilder.Dapper;
using EricksonLopez.SqlBuilder.PostgreSql;
using EricksonLopez.SqlBuilder.Sqlite;
using EricksonLopez.SqlBuilder.SqlServer;
using Microsoft.Data.Sqlite;

namespace EricksonLopez.SqlBuilder.Showcase.Levels;

[SqlEntity("employees")]
public partial class DomainEmployee
{
    [DatabaseGenerated]
    [Indexed]
    public int Id { get; set; }
    [Indexed]
    public string Name { get; set; } = string.Empty;
    [Indexed]
    public string Department { get; set; } = string.Empty;
    [Indexed]
    public decimal Salary { get; set; }
    public int Age { get; set; }
}

[SqlEntity("departments")]
public partial class DomainDepartment
{
    [DatabaseGenerated]
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

[SqlEntity("sales_categories")]
public partial class DomainCategory
{
    [DatabaseGenerated]
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Revenue { get; set; }
    public int Year { get; set; }
    public int Month { get; set; }
}

public sealed class Level03_RealWorldDomainScenarios : ILevel
{
    public int LevelNumber => 3;
    public string Title => "Real-World Domain Scenarios (Analytics, CTEs & Mutations)";

    public async Task RunAsync()
    {
        Console.WriteLine("\n=== LEVEL 03: REAL-WORLD DOMAIN SCENARIOS ===");

        DapperExtensions.RegisterCompiler<SqliteConnection>(() => new SqliteCompiler());
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        await connection.ExecuteAsync(@"
            CREATE TABLE departments (id INTEGER PRIMARY KEY, name TEXT NOT NULL);
            CREATE TABLE employees (id INTEGER PRIMARY KEY, name TEXT NOT NULL, department TEXT NOT NULL, salary DECIMAL NOT NULL, age INTEGER NOT NULL DEFAULT 30);
            CREATE TABLE sales_categories (id INTEGER PRIMARY KEY, name TEXT NOT NULL, revenue DECIMAL NOT NULL, year INTEGER NOT NULL, month INTEGER NOT NULL);
            INSERT INTO departments (id, name) VALUES (1, 'Engineering'), (2, 'HR');
            INSERT INTO employees (id, name, department, salary, age) VALUES
                (1, 'Alice', 'Engineering', 90000, 35),
                (2, 'Bob', 'Engineering', 85000, 28),
                (3, 'Charlie', 'HR', 60000, 42),
                (4, 'Diana', 'HR', 65000, 31);
            INSERT INTO sales_categories (id, name, revenue, year, month) VALUES
                (1, 'Software', 150000, 2024, 1),
                (2, 'Hardware', 80000, 2024, 1),
                (3, 'Software', 200000, 2024, 2),
                (4, 'Services', 50000, 2024, 3);
        ");

        var sqlite = new SqliteCompiler();
        var sqlServer = new SqlServerCompiler();
        var postgres = new PostgreSqlCompiler();

        // 1. CTEs with MaterializationHint (Default, Materialized, NotMaterialized) + RecursiveCTE
        SelectQuery<DomainEmployee> cteBody = Sql.From<DomainEmployee>()
            .Select("department")
            .AsAvg("salary", "AvgSalary")
            .GroupBy("department");

        SqlResult reportSql = Sql.From<DomainEmployee>()
            .CTE("DeptStats", cteBody, MaterializationHint.Default)
            .CTE("MatStats", cteBody, MaterializationHint.Materialized)
            .Join("DeptStats", "ds", "employees.department = ds.department")
            .RawSelect($"employees.name, employees.salary, ds.AvgSalary")
            .Window("RowNumber", partitionBy: ["employees.department"], orderBy: ["employees.salary DESC"])
            .Build(postgres);
        Console.WriteLine($"[+] CTE + Window SQL (PG): {reportSql.Sql}");

        RawQuery seriesBody = Sql.Raw($"SELECT 1 AS n UNION ALL SELECT n + 1 FROM series WHERE n < {5}");
        SqlResult recSql = Sql.From<DomainEmployee>()
            .RecursiveCTE("series", seriesBody, MaterializationHint.NotMaterialized)
            .Select("name")
            .Limit(3)
            .Build(sqlite);
        Console.WriteLine($"[+] Recursive CTE SQL: {recSql.Sql}");

        // 2. Aggregates + GroupByRollup / GroupByCube / GroupingSets
        SqlResult aggSql = Sql.From<DomainEmployee>()
            .AsCount("total_employees")
            .AsSum("salary", "total_salary")
            .AsAvg("salary", "avg_salary")
            .AsMin("salary", "min_salary")
            .AsMax("salary", "max_salary")
            .GroupBy("department")
            .Having(e => e.Salary > 70000m)
            .OrHaving(e => e.Age < 30)
            .Build(sqlite);
        Console.WriteLine($"[+] Aggregates + Having SQL: {aggSql.Sql}");

        decimal minAvg = 70000m;
        SqlResult havingRawSql = Sql.From<DomainEmployee>()
            .Select("department")
            .AsAvg("salary", "avg_salary")
            .GroupBy("department")
            .Having($"AVG(salary) > {minAvg}")
            .OrHaving($"COUNT(*) > {1}")
            .Build(sqlite);
        Console.WriteLine($"[+] Having (FormattableString) SQL: {havingRawSql.Sql}");

        SqlResult rollupSql = Sql.From<DomainCategory>().Select("name", "year").AsSum("revenue", "total_revenue").GroupByRollup("name", "year").Build(sqlServer);
        SqlResult cubeSql = Sql.From<DomainCategory>().Select("name", "year").AsSum("revenue", "total_revenue").GroupByCube("name", "year").Build(sqlServer);
        SqlResult setsSql = Sql.From<DomainCategory>().Select("name", "year").AsSum("revenue", "total_revenue").GroupingSets(["name", "year"], ["name"], Array.Empty<string>()).Build(sqlServer);
        Console.WriteLine($"[+] OLAP Groupings: ROLLUP={rollupSql.Sql.Length}c, CUBE={cubeSql.Sql.Length}c, SETS={setsSql.Sql.Length}c");

        // 3. Date & Column predicates + NullsPosition (None, First, Last) + FormattableString OrderBy
        SqlResult dateSql = Sql.From<DomainCategory>()
            .WhereYear("year", "=", 2024)
            .WhereMonth("month", ">=", 1)
            .WhereDay("month", "<=", 31)
            .WhereDate("year", "=", 2024)
            .Build(sqlite);
        SqlResult colCmpSql = Sql.From<DomainEmployee>().WhereColumns("salary", ">", "age").Build(sqlite);
        SqlResult sortSql = Sql.From<DomainEmployee>()
            .OrderBy(e => e.Department, NullsPosition.None)
            .ThenBy(e => e.Name, NullsPosition.First)
            .ThenByDescending(e => e.Salary, NullsPosition.Last)
            .Build(sqlite);
        SqlResult rawSortSql = Sql.From<DomainEmployee>()
            .OrderBy($"salary")
            .OrderByDescending($"age")
            .Build(sqlite);
        Console.WriteLine($"[+] Date SQL: {dateSql.Sql}");
        Console.WriteLine($"[+] ColCmp SQL: {colCmpSql.Sql}");
        Console.WriteLine($"[+] NullsPosition SQL: {sortSql.Sql}");
        Console.WriteLine($"[+] Raw OrderBy SQL: {rawSortSql.Sql}");

        // 4. All Window Functions & Filter overloads
        SqlResult windowSuite = Sql.From<DomainEmployee>()
            .Select(
                Window.RowNumber<DomainEmployee>().PartitionBy(e => e.Department).OrderByDescending(e => e.Salary).Filter(e => e.Age > 20).As("rn"),
                Window.Rank<DomainEmployee>().OrderBy(e => e.Salary).Filter($"age > {20}").As("rnk"),
                Window.DenseRank<DomainEmployee>().OrderBy(e => e.Salary).Filter("age > @p0", 20).As("drnk"),
                Window.Ntile<DomainEmployee>(4).OrderBy(e => e.Salary).As("quartile"),
                Window.Lag<DomainEmployee, decimal>(e => e.Salary, 1, 0m).OrderBy(e => e.Id).As("prev_sal"),
                Window.Lead<DomainEmployee, decimal>(e => e.Salary, 1, 0m).OrderBy(e => e.Id).As("next_sal"),
                Window.Sum<DomainEmployee, decimal>(e => e.Salary).PartitionBy(e => e.Department).As("dept_sum"),
                Window.Avg<DomainEmployee, decimal>(e => e.Salary).PartitionBy(e => e.Department).As("dept_avg"),
                Window.Count<DomainEmployee>().PartitionBy(e => e.Department).As("dept_cnt"),
                Window.Min<DomainEmployee, decimal>(e => e.Salary).PartitionBy(e => e.Department).As("dept_min"),
                Window.Max<DomainEmployee, decimal>(e => e.Salary).PartitionBy(e => e.Department).As("dept_max"),
                Window.FirstValue<DomainEmployee, decimal>(e => e.Salary).OrderBy(e => e.Id).As("first_sal"),
                Window.LastValue<DomainEmployee, decimal>(e => e.Salary).OrderBy(e => e.Id).As("last_sal"),
                Window.NthValue<DomainEmployee, decimal>(e => e.Salary, 2).OrderBy(e => e.Id).As("second_sal"),
                Window.CumeDist<DomainEmployee>().OrderBy(e => e.Salary).As("cume"),
                Window.PercentRank<DomainEmployee>().OrderBy(e => e.Salary).As("pct"),
                Window.StdDev<DomainEmployee, decimal>(e => e.Salary).As("stddev"),
                Window.Variance<DomainEmployee, decimal>(e => e.Salary).As("var"))
            .Build(postgres);
        Console.WriteLine($"[+] Window suite generated ({windowSuite.Sql.Length} chars).");

        // 5. Differential Update (ApplyDiff) + DefaultValues + Paginated execution
        var original = new DomainEmployee { Id = 1, Name = "Alice", Department = "Engineering", Salary = 90000m, Age = 35 };
        var modified = new DomainEmployee { Id = 1, Name = "Alice", Department = "Engineering", Salary = 95000m, Age = 35 };
        var diffUpdate = Sql.Update<DomainEmployee>().ApplyDiff(original, modified).And(e => e.Id == original.Id);
        int updated = await connection.ExecuteAsync(diffUpdate);

        SqlResult defaultsSql = new InsertQuery<DomainEmployee>().DefaultValues().Build(sqlite);
        var paged = await connection.QueryPagedAsync(
            Sql.From<DomainEmployee>().OrderBy(e => e.Name),
            PaginationParameters.Create(page: 1, pageSize: 2));

        Console.WriteLine($"[+] ApplyDiff updated {updated} row(s); DefaultValues={defaultsSql.Sql}; Page1Count={paged.Count}");
        Console.WriteLine("[OK] Level 03 completed.\n");
    }
}
