// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Threading.Tasks;
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.Abstractions.Metadata;
using EricksonLopez.SqlBuilder.Annotations;
using EricksonLopez.SqlBuilder.Aot;
using EricksonLopez.SqlBuilder.Dapper.Aot;
using EricksonLopez.SqlBuilder.OpenTelemetry;
using Microsoft.Data.Sqlite;

#pragma warning disable CA1050
#pragma warning disable CA1303

namespace EricksonLopez.SqlBuilder.AotSmokeTest;

[SqlEntity("aot_users")]
public partial class AotSmokeUser
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Age { get; set; }
}

internal static class Program
{
    private static int _passedTests;

    private static void Assert([DoesNotReturnIf(false)] bool condition, string testName, string? extra = null)
    {
        if (!condition)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"[FAIL] {testName} {(extra != null ? "--> " + extra : "")}");
            Console.ResetColor();
            Environment.Exit(1);
        }
        _passedTests++;
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"[PASS] {testName}");
        Console.ResetColor();
    }

    public static async Task Main()
    {
        Console.WriteLine("=================================================");
        Console.WriteLine(" EricksonLopez.SqlBuilder NativeAOT Suite        ");
        Console.WriteLine("=================================================");

        Console.WriteLine("\n--- 1. RawQuery Parameterization ---");

        int minAge = 18;
        string status = "Active' OR '1'='1";
        var rawQuery = Sql.Raw($"SELECT id, name, age FROM aot_users WHERE age >= {minAge} AND name != {status}");

        Assert(rawQuery.RawSql.Contains("@p0", StringComparison.Ordinal) && rawQuery.RawSql.Contains("@p1", StringComparison.Ordinal), "Sql.Raw interpolated string parameterized safely", rawQuery.RawSql);
        Assert(rawQuery.Parameters is IReadOnlyDictionary<string, object?>, "Parameters read-only dictionary created");

        var dict = (IReadOnlyDictionary<string, object?>)rawQuery.Parameters!;
        Assert((int)dict["@p0"]! == 18, "@p0 parameter value matches");
        Assert((string)dict["@p1"]! == status, "@p1 parameter value matches");

        Console.WriteLine("\n--- 2. Tagging, Fingerprinting & OpenTelemetry ---");

        var taggedQuery = rawQuery.WithTag("GetUserList");
        Assert(taggedQuery.Tag == "GetUserList", "Tagged query preserves tag");
        Assert(taggedQuery.GetFingerprint().Length == 64, "SHA-256 query fingerprint generated in AOT");

        using var listener = new ActivityListener
        {
            ShouldListenTo = s => s.Name == SqlBuilderInstrumentation.ActivitySourceName,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData
        };
        ActivitySource.AddActivityListener(listener);
        using (var activity = SqlBuilderInstrumentation.StartQueryActivity(taggedQuery, "sqlite_mem"))
        {
            Assert(activity is not null && Equals(activity.GetTagItem("db.query.tag"), "GetUserList"), "OpenTelemetry span emitted with query tag");
        }

        Console.WriteLine("\n--- 3. Source-Generated Metadata & ColumnSelectionEngine ---");

        var sample = new AotSmokeUser { Id = 1, Name = "Ada Lovelace", Age = 36 };
        Assert(AotSmokeUser.TableName == "aot_users", "[SqlEntity] TableName constant generated");
        ReadOnlySpan<ColumnMetadata> cols = GetColumnsFor<AotSmokeUser>();
        Assert(cols.Length == 3 && cols[0].Name == "id" && cols[1].Name == "name", "Zero-allocation ReadOnlySpan<ColumnMetadata> metadata succeeded");

        // ── 4. Live SQLite Execution via AotQueryExecutor & AotDapperExtensions ─
        Console.WriteLine("\n--- 4. Reflection-Free SQLite Execution (Aot + Dapper.Aot) ---");

        await using var conn = new SqliteConnection("Data Source=:memory:");
        await conn.OpenAsync();

        await AotQueryExecutor.ExecuteAsync(conn, new SqlResult(
            "CREATE TABLE aot_users (id INTEGER PRIMARY KEY, name TEXT NOT NULL, age INTEGER NOT NULL);",
            new Dictionary<string, object?>()));

        int inserted = await AotDapperExtensions.AotExecuteAsync(conn, new SqlResult(
            "INSERT INTO aot_users (id, name, age) VALUES (@id1, @n1, @a1), (@id2, @n2, @a2);",
            new Dictionary<string, object?>
            {
                ["@id1"] = 1,
                ["@n1"] = "Ada",
                ["@a1"] = 36,
                ["@id2"] = 2,
                ["@n2"] = "Alan",
                ["@a2"] = 41
            }));
        Assert(inserted == 2, "AotExecuteAsync inserted 2 rows");

        int count = await AotQueryExecutor.QueryScalarAsync<int>(conn, new SqlResult(
            "SELECT COUNT(*) FROM aot_users",
            new Dictionary<string, object?>()));
        Assert(count == 2, "QueryScalarAsync<int> converted SQLite Int64 to Int32 without reflection");

        var rows = await AotQueryExecutor.QueryAsync(
            conn,
            new SqlResult(rawQuery.RawSql, dict),
            AotSmokeUser.GetReaderParser());
        Assert(rows.Count == 2 && rows[0].Name == "Ada" && rows[1].Name == "Alan", "GetReaderParser() materialized rows with zero reflection");

        var single = await AotDapperExtensions.AotQueryFirstOrDefaultAsync(
            conn,
            new SqlResult("SELECT id, name, age FROM aot_users WHERE id = @id", new Dictionary<string, object?> { ["@id"] = 2 }),
            AotSmokeUser.GetTypedReaderFactory());
        Assert(single is not null && single.Name == "Alan", "Dapper.Aot AotQueryFirstOrDefaultAsync + MultiMapDescriptorGenerator succeeded");

        Console.WriteLine("\n=================================================");
        Console.WriteLine($" ALL {_passedTests} NATIVE AOT SUITE TESTS PASSED SUCCESSFULLY! ");
        Console.WriteLine("=== AOT Validator: OK ===");
        Console.WriteLine("=================================================");
    }

    private static ReadOnlySpan<ColumnMetadata> GetColumnsFor<T>() where T : IStaticEntityMetadata<T>
        => T.GetColumns();
}
