// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.Annotations;
using EricksonLopez.SqlBuilder.MariaDb;
using EricksonLopez.SqlBuilder.MySql;
using EricksonLopez.SqlBuilder.Oracle;
using EricksonLopez.SqlBuilder.PostgreSql;
using EricksonLopez.SqlBuilder.Sqlite;
using EricksonLopez.SqlBuilder.SqlServer;

namespace EricksonLopez.SqlBuilder.Showcase.Levels;

[SqlEntity("concept_users")]
public partial class ConceptUser
{
    [DatabaseGenerated]
    public int Id { get; set; }
    [Indexed]
    public string Name { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    [Indexed]
    public int Age { get; set; }
    public bool IsActive { get; set; }
}

public sealed class Level00_ConceptualFoundation : ILevel
{
    public int LevelNumber => 0;
    public string Title => "Conceptual & Invariant Foundation";

    public Task RunAsync()
    {
        Console.WriteLine("\n=== LEVEL 00: CONCEPTUAL & INVARIANT FOUNDATION ===");

        DemoImmutabilityInvariant();
        DemoTypeSafetyVsMagicStrings();
        DemoMultiDialectCompilation();
        DemoCrudEntryPoints();
        DemoParameterizedRawQueries();
        DemoSqlExpressionMarkers();

        Console.WriteLine("[OK] Level 00 completed.\n");
        return Task.CompletedTask;
    }

    private static void DemoImmutabilityInvariant()
    {
        Console.WriteLine("\n[+] 1. Immutable AST Invariant — derived queries never mutate shared base templates");

        SelectQuery<ConceptUser> baseQuery = Sql.From<ConceptUser>()
            .Where(u => u.IsActive);

        SelectQuery<ConceptUser> youngActiveUsers = baseQuery.Where(u => u.Age < 30).Limit(5);
        SelectQuery<ConceptUser> seniorActiveUsers = baseQuery.Where(u => u.Age >= 60).OrderBy(u => u.Age);

        var compiler = new SqliteCompiler();
        string baseSql = baseQuery.Build(compiler).Sql;
        string youngSql = youngActiveUsers.Build(compiler).Sql;
        string seniorSql = seniorActiveUsers.Build(compiler).Sql;

        Console.WriteLine($"    Base SQL   : {baseSql}");
        Console.WriteLine($"    Young SQL  : {youngSql}");
        Console.WriteLine($"    Senior SQL : {seniorSql}");

        if (!string.Equals(baseQuery.Build(compiler).Sql, baseSql, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Immutable AST invariant violated.");
        }
    }

    private static void DemoTypeSafetyVsMagicStrings()
    {
        Console.WriteLine("\n[+] 2. Compile-Time Type Safety — expression trees over magic strings");

        var compiler = new SqliteCompiler();
        SqlResult result = Sql.From<ConceptUser>()
            .Where(u => u.Status == "active" && u.Age >= 18)
            .OrderByDescending(u => u.Age)
            .Select(u => new { u.Name, u.Age })
            .Limit(10)
            .Build(compiler);

        Console.WriteLine($"    Typed SQL  : {result.Sql}");
        Console.WriteLine($"    Parameters : {string.Join(", ", result.Parameters.Select(kv => $"{kv.Key}={kv.Value}"))}");
    }

    private static void DemoMultiDialectCompilation()
    {
        Console.WriteLine("\n[+] 3. Dialect Isolation — single immutable AST compiled for 6 SQL engines");

        SelectQuery<ConceptUser> query = Sql.From<ConceptUser>()
            .Where(u => u.IsActive)
            .OrderBy(u => u.Name)
            .Limit(5);

        Console.WriteLine($"    SQLite         : {query.Build(new SqliteCompiler()).Sql}");
        Console.WriteLine($"    PostgreSQL     : {query.Build(new PostgreSqlCompiler()).Sql}");
        Console.WriteLine($"    SQL Server     : {query.Build(new SqlServerCompiler()).Sql}");
        Console.WriteLine($"    MySQL          : {query.Build(new MySqlCompiler()).Sql}");
        Console.WriteLine($"    MariaDB        : {query.Build(new MariaDbCompiler()).Sql}");
        Console.WriteLine($"    Oracle 12c+    : {query.Build(new OracleCompiler(OracleDialectVersion.Oracle12cPlus)).Sql}");
        Console.WriteLine($"    Oracle 11g     : {query.Build(new OracleCompiler(OracleDialectVersion.Oracle11g)).Sql}");
    }

    private static void DemoCrudEntryPoints()
    {
        Console.WriteLine("\n[+] 4. Static Entry Points — Sql.From / Insert / BulkInsert / Update / Delete / InsertFrom");

        var compiler = new SqliteCompiler();
        var entity = new ConceptUser { Id = 1, Name = "Alice", Status = "active", Age = 30, IsActive = true };

        SqlResult selectSql = Sql.From<ConceptUser>().Where(u => u.Id == 1).Build(compiler);
        SqlResult selectExplicitSql = Sql.From<ConceptUser>("legacy_users").Where(u => u.IsActive).Build(compiler);
        SqlResult insertSql = Sql.Insert(entity).Build(compiler);

        ConceptUser[] batch =
        [
            new ConceptUser { Name = "Bob", Status = "active", Age = 25, IsActive = true },
            new ConceptUser { Name = "Carol", Status = "pending", Age = 35, IsActive = false }
        ];
        SqlResult bulkInsertSql = Sql.BulkInsert(batch).Build(compiler);

        SqlResult updateExplicitSql = Sql.Update<ConceptUser>()
            .Set(u => u.Status, "inactive")
            .Where(u => u.Id == 1)
            .Build(compiler);

        SqlResult updateEntitySql = Sql.Update(entity)
            .Where(u => u.Id == entity.Id)
            .Build(compiler);

        SqlResult deleteSql = Sql.Delete<ConceptUser>()
            .Where(u => u.Id == 1)
            .Build(compiler);

        SelectQuery<ConceptUser> archivedSource = Sql.From<ConceptUser>().Where(u => !u.IsActive);
        SqlResult insertFromSql = Sql.InsertFrom<ConceptUser>(archivedSource, "name", "status", "age", "is_active")
            .Build(compiler);

        Console.WriteLine($"    SELECT            : {selectSql.Sql}");
        Console.WriteLine($"    SELECT (explicit) : {selectExplicitSql.Sql}");
        Console.WriteLine($"    INSERT            : {insertSql.Sql}");
        Console.WriteLine($"    BULK INSERT       : {bulkInsertSql.Sql}");
        Console.WriteLine($"    UPDATE (Set)      : {updateExplicitSql.Sql}");
        Console.WriteLine($"    UPDATE (Entity)   : {updateEntitySql.Sql}");
        Console.WriteLine($"    DELETE            : {deleteSql.Sql}");
        Console.WriteLine($"    INSERT FROM       : {insertFromSql.Sql}");
    }

    private static void DemoParameterizedRawQueries()
    {
        Console.WriteLine("\n[+] 5. Parameterized Raw SQL — SqlInterpolatedStringHandler and FormattableString");

        var compiler = new SqliteCompiler();
        string status = "active";
        int minAge = 18;

        // Overload 1: SqlInterpolatedStringHandler (compile-time parameterization)
        RawQuery interpolatedRaw = Sql.Raw($"SELECT * FROM concept_users WHERE status = {status} AND age >= {minAge}")
            .WithTag("concept-interpolated");
        SqlResult interpolatedResult = interpolatedRaw.Build(compiler);

        // Overload 2: FormattableString explicit variable
        FormattableString formattable = $"SELECT COUNT(*) FROM concept_users WHERE status = {status}";
        RawQuery formattableRaw = Sql.Raw(formattable);
        SqlResult formattableResult = formattableRaw.Build(compiler);

        // Overload 3: Explicit named parameter dictionary via RawQuery constructor
        var explicitParams = new Dictionary<string, object?> { ["@status"] = status };
        var constructorRaw = new RawQuery("SELECT id, name FROM concept_users WHERE status = @status", explicitParams);
        SqlResult constructorResult = constructorRaw.Build(compiler);

        Console.WriteLine($"    Handler SQL       : {interpolatedResult.Sql} (Tag={interpolatedRaw.Tag})");
        Console.WriteLine($"    Formattable SQL   : {formattableResult.Sql}");
        Console.WriteLine($"    RawQuery(str,obj) : {constructorResult.Sql}");
    }

    private static void DemoSqlExpressionMarkers()
    {
        Console.WriteLine("\n[+] 6. SQL Expression Markers — ILike, Any, All, Between, Coalesce, NullIf, IsDistinctFrom");

        var pgCompiler = new PostgreSqlCompiler();
        var sqliteCompiler = new SqliteCompiler();
        int[] candidateIds = [1, 2, 3];

        SqlResult ilikeSql = Sql.From<ConceptUser>().Where(u => u.Name.ILike("%alice%")).Build(pgCompiler);
        SqlResult anySql = Sql.From<ConceptUser>().Where(u => u.Id.Any(candidateIds)).Build(sqliteCompiler);
        SqlResult allSql = Sql.From<ConceptUser>().Where(u => u.Id.All(candidateIds)).Build(pgCompiler);
        SqlResult betweenSql = Sql.From<ConceptUser>().Where(u => u.Age.Between(18, 65)).Build(sqliteCompiler);
        SqlResult coalesceSql = Sql.From<ConceptUser>().Where(u => u.Name.Coalesce("Unknown") == "Alice").Build(sqliteCompiler);
        SqlResult distinctSql = Sql.From<ConceptUser>().Where(u => Sql.IsDistinctFrom(u.Name, "Alice")).Build(pgCompiler);
        SqlResult notDistinctSql = Sql.From<ConceptUser>().Where(u => Sql.IsNotDistinctFrom(u.Name, "Alice")).Build(pgCompiler);

        Console.WriteLine($"    ILIKE                : {ilikeSql.Sql}");
        Console.WriteLine($"    ANY                  : {anySql.Sql}");
        Console.WriteLine($"    ALL                  : {allSql.Sql}");
        Console.WriteLine($"    BETWEEN              : {betweenSql.Sql}");
        Console.WriteLine($"    COALESCE             : {coalesceSql.Sql}");
        Console.WriteLine($"    IS DISTINCT FROM     : {distinctSql.Sql}");
        Console.WriteLine($"    IS NOT DISTINCT FROM : {notDistinctSql.Sql}");
    }
}
