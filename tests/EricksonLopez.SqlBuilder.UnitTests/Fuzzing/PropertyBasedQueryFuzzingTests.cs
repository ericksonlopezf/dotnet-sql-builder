// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using AwesomeAssertions;
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.Abstractions.Nodes;
using EricksonLopez.SqlBuilder.MariaDb;
using EricksonLopez.SqlBuilder.MySql;
using EricksonLopez.SqlBuilder.Oracle;
using EricksonLopez.SqlBuilder.PostgreSql;
using EricksonLopez.SqlBuilder.Sqlite;
using EricksonLopez.SqlBuilder.SqlServer;
using EricksonLopez.SqlBuilder.Testing;
using FsCheck;
using FsCheck.Xunit;
using Microsoft.Data.Sqlite;
using Xunit;

namespace EricksonLopez.SqlBuilder.UnitTests.Fuzzing;

public class PropertyBasedQueryFuzzingTests
{
    private static readonly PostgreSqlCompiler Compiler = new();
    private static readonly ISqlCompiler[] AllDialectCompilers =
    {
        new PostgreSqlCompiler(),
        new SqlServerCompiler(),
        new MySqlCompiler(),
        new MariaDbCompiler(),
        new SqliteCompiler(),
        new OracleCompiler()
    };

    [Fact]
    public void Invariant_Determinism_CompilingSameQueryProducesBitIdenticalOutput()
    {
        var query = Sql.From<DummyEntity>()
            .Where(u => u.Id == 42 && u.Name == "test@example.com")
            .OrderBy(u => u.Id)
            .Limit(25)
            .Offset(50);

        var baseline = Compiler.Compile(query);

        for (int i = 0; i < 500; i++)
        {
            var next = Compiler.Compile(query);
            next.Sql.Should().Be(baseline.Sql);
            next.Parameters.Count.Should().Be(baseline.Parameters.Count);
            foreach (var kv in baseline.Parameters)
            {
                next.Parameters[kv.Key].Should().Be(kv.Value);
            }
        }
    }

    [Fact]
    public void Invariant_ParameterConsistency_EveryPlaceholderHasMatchingParameterEntry()
    {
        var query = Sql.From<DummyEntity>()
            .Where(u => u.Id == 10)
            .And(u => u.Name == "alice")
            .Or(u => u.Version == 5);

        var result = Compiler.Compile(query);

        var matches = Regex.Matches(result.Sql, @"@p\d+");
        matches.Count.Should().Be(result.Parameters.Count);

        foreach (Match match in matches)
        {
            var paramKey = match.Value.TrimStart('@');
            result.Parameters.Should().ContainKey(paramKey);
        }
    }

    [Fact]
    public void Invariant_Stability_RepeatedRenderingDoesNotMutateBuilder()
    {
        var query1 = Sql.From<DummyEntity>().Where(u => u.Id == 1);
        var initialNodesCount = query1.Nodes.Length;

        _ = Compiler.Compile(query1);
        _ = Compiler.Compile(query1);
        _ = Compiler.Compile(query1);

        query1.Nodes.Length.Should().Be(initialNodesCount);

        var query2 = query1.Where(u => u.Name == "admin");
        query1.Nodes.Length.Should().Be(initialNodesCount);
        query2.Nodes.Length.Should().Be(initialNodesCount + 1);
    }

    [Fact]
    public void Invariant_Safety_AdversarialValuesDoNotAlterSqlStructure()
    {
        string[] adversarialValues = new[]
        {
            "' OR 1=1 --",
            "'; DROP TABLE users; --",
            "\" OR \"\"=\"",
            "\0",
            "\r\nUNION SELECT * FROM passwords --",
            "{{format_injection}}",
            new string('A', 10000)
        };

        foreach (var val in adversarialValues)
        {
            var query = Sql.From<DummyEntity>().Where(u => u.Name == val);
            var result = Compiler.Compile(query);

            result.Sql.Should().NotContain(val);
            result.Sql.Should().Contain("@p0");
            result.Parameters["p0"].Should().Be(val);
        }
    }

    [Property(MaxTest = 100)]
    public bool Prop01_BijectiveParameterIntegrity_AcrossAllSixDialects(int id, NonNull<string> name, int version)
    {
        var query = Sql.From<DummyEntity>()
            .Where(u => u.Id == id && (u.Name == name.Get || u.Version >= version))
            .OrderBy(u => u.Id)
            .Limit(10);

        foreach (var dialect in AllDialectCompilers)
        {
            var res = dialect.Compile(query);
            string pattern = dialect is OracleCompiler ? @":p\d+" : @"@p\d+";
            var placeholders = Regex.Matches(res.Sql, pattern)
                .Select(m => m.Value.TrimStart('@', ':'))
                .Distinct(StringComparer.Ordinal)
                .ToList();

            if (placeholders.Count != res.Parameters.Count)
            {
                return false;
            }

            if (placeholders.Any(k => !res.Parameters.ContainsKey(k)))
            {
                return false;
            }
        }

        return true;
    }

    [Property(MaxTest = 100)]
    public bool Prop02_StructuralValueNonInjection_ArbitraryStringsStayInsideParameters(NonNull<string> untrusted)
    {
        string payload = untrusted.Get + "'; DROP TABLE users;--";
        var q1 = Sql.From<DummyEntity>().Where(u => u.Name == payload);
        var q2 = Sql.Raw($"SELECT * FROM dummy_entity WHERE name = {payload}");

        foreach (var dialect in AllDialectCompilers)
        {
            var r1 = dialect.Compile(q1);
            if (r1.Sql.Contains("DROP TABLE", StringComparison.OrdinalIgnoreCase) || !r1.Parameters.Values.Contains(payload))
            {
                return false;
            }
        }

        return !q2.RawSql.Contains("DROP TABLE", StringComparison.OrdinalIgnoreCase)
               && q2.Parameters is IReadOnlyDictionary<string, object?> d
               && Equals(d["@p0"], payload);
    }

    [Property(MaxTest = 100)]
    public bool Prop03_IdentifierDelimiterConfinement_BalancedClosingDelimitersAcrossSixDialects(NonEmptyString rawId)
    {
        // Strip '.' and whitespace so we test single-segment escaping confinement across arbitrary embedded delimiters
        string segment = rawId.Get.Replace(".", "_").Trim();
        if (string.IsNullOrEmpty(segment))
        {
            segment = "col_x";
        }

        return CheckDelimiterBalance(new PostgreSqlCompiler().EscapeIdentifier(segment), '"', '"')
            && CheckDelimiterBalance(new SqliteCompiler().EscapeIdentifier(segment), '"', '"')
            && CheckDelimiterBalance(new OracleCompiler().EscapeIdentifier(segment), '"', '"')
            && CheckDelimiterBalance(new MySqlCompiler().EscapeIdentifier(segment), '`', '`')
            && CheckDelimiterBalance(new MariaDbCompiler().EscapeIdentifier(segment), '`', '`')
            && CheckDelimiterBalance(new SqlServerCompiler().EscapeIdentifier(segment), '[', ']');

        static bool CheckDelimiterBalance(string escaped, char open, char close)
        {
            if (escaped.Length < 2 || escaped[0] != open || escaped[^1] != close)
            {
                return false;
            }

            var inner = escaped.AsSpan(1, escaped.Length - 2);
            int closeCount = 0;
            for (int i = 0; i < inner.Length; i++)
            {
                if (inner[i] == close)
                {
                    closeCount++;
                }
            }

            return closeCount % 2 == 0;
        }
    }

    [Property(MaxTest = 50)]
    public bool Prop04_MultithreadedDeterministicCompilationAndFingerprinting(int a, int b)
    {
        var query = Sql.From<DummyEntity>()
            .Where(u => u.Id > a && u.Version < b)
            .OrderByDescending(u => u.Id)
            .Limit(20);

        var expectedSql = Compiler.Compile(query).Sql;
        var expectedFp = query.GetFingerprint();

        var results = new (string Sql, string Fp)[8];
        Parallel.For(0, results.Length, i =>
        {
            results[i] = (Compiler.Compile(query).Sql, query.GetFingerprint());
        });

        return results.All(r => r.Sql == expectedSql && r.Fp == expectedFp);
    }

    [Property(MaxTest = 100)]
    public bool Prop05_ImmutableAstBranchIsolation(int baseId, int branchA, PositiveInt limitB)
    {
        var qBase = Sql.From<DummyEntity>().Where(u => u.Id >= baseId);
        var beforeSql = Compiler.Compile(qBase).Sql;
        var beforeFp = qBase.GetFingerprint();

        var q1 = qBase.Where(u => u.Version == branchA).OrderBy(u => u.Name);
        var q2 = qBase.Limit(Math.Min(limitB.Get, 1000)).WithTag("branch-2");

        var afterSql = Compiler.Compile(qBase).Sql;
        var afterFp = qBase.GetFingerprint();

        return beforeSql == afterSql
            && beforeFp == afterFp
            && Compiler.Compile(q1).Sql != beforeSql
            && Compiler.Compile(q2).Sql != beforeSql;
    }

    [Property(MaxTest = 100)]
    public bool Prop06_CrossDialectLexicalIsolation(int id, PositiveInt limit)
    {
        int lim = Math.Min(limit.Get, 500);
        var q = Sql.From<DummyEntity>().From("users", "u").Where(x => x.Id == id).OrderBy(x => x.Id).Limit(lim);

        var pg = new PostgreSqlCompiler().Compile(q).Sql;
        var mssql = new SqlServerCompiler().Compile(q).Sql;
        var ora = new OracleCompiler().Compile(q).Sql;

        bool pgClean = !pg.Contains('[') && !pg.Contains('`') && !pg.Contains(":p0", StringComparison.Ordinal);
        bool mssqlClean = !mssql.Contains("LIMIT ", StringComparison.Ordinal) && !mssql.Contains(":p0", StringComparison.Ordinal);
        bool oraClean = !ora.Contains("@p0", StringComparison.Ordinal) && !ora.Contains(" AS \"U\"", StringComparison.Ordinal);

        return pgClean && mssqlClean && oraClean;
    }

    [Property(MaxTest = 50)]
    public bool Prop07_MetamorphicDeMorganEquivalence_LiveSqliteExecution(int thresholdA, int thresholdB)
    {
        int a = ((thresholdA % 10) + 10) % 10;
        int b = ((thresholdB % 10) + 10) % 10;
        var sqlite = new SqliteCompiler();

        using var conn = new SqliteConnection("Data Source=:memory:");
        conn.Open();
        using (var setup = conn.CreateCommand())
        {
            setup.CommandText = "CREATE TABLE dummy_entity (id INTEGER PRIMARY KEY, name TEXT NOT NULL, version INTEGER NOT NULL);";
            for (int i = 0; i < 12; i++)
            {
                setup.CommandText += $" INSERT INTO dummy_entity (id, name, version) VALUES ({i}, 'n{i}', {11 - i});";
            }

            setup.ExecuteNonQuery();
        }

        var qNotOr = Sql.From<DummyEntity>().Where(x => !(x.Id > a || x.Version > b)).OrderBy(x => x.Id);
        var qAndNot = Sql.From<DummyEntity>().Where(x => x.Id <= a && x.Version <= b).OrderBy(x => x.Id);

        var rows1 = ExecuteSqliteIds(conn, sqlite.Compile(qNotOr));
        var rows2 = ExecuteSqliteIds(conn, sqlite.Compile(qAndNot));

        return rows1.SequenceEqual(rows2);
    }

    [Property(MaxTest = 40)]
    public bool Prop08_EmptyCollectionWhereIn_AlwaysReturnsZeroRowsOnLiveSqlite(int seedRowCount)
    {
        int rowCount = Math.Abs(seedRowCount % 8) + 1;
        var sqlite = new SqliteCompiler();
        var emptyIds = Array.Empty<int>();

        using var conn = new SqliteConnection("Data Source=:memory:");
        conn.Open();
        using (var setup = conn.CreateCommand())
        {
            setup.CommandText = "CREATE TABLE dummy_entity (id INTEGER PRIMARY KEY, name TEXT NOT NULL, version INTEGER NOT NULL);";
            for (int i = 1; i <= rowCount; i++)
            {
                setup.CommandText += $" INSERT INTO dummy_entity (id, name, version) VALUES ({i}, 'u{i}', 1);";
            }

            setup.ExecuteNonQuery();
        }

        var q = Sql.From<DummyEntity>().Where(x => emptyIds.Contains(x.Id));
        var rows = ExecuteSqliteIds(conn, sqlite.Compile(q));
        return rows.Count == 0;
    }

    [Property(MaxTest = 40)]
    public bool Prop09_CompositeKeysetPagination_ExactPartitionZeroDuplicatesZeroLossesOnLiveSqlite(PositiveInt rawPageSize)
    {
        int pageSize = (rawPageSize.Get % 4) + 1; // page sizes 1..4 over 11 rows with tied primary sort key `version`
        var sqlite = new SqliteCompiler();

        using var conn = new SqliteConnection("Data Source=:memory:");
        conn.Open();
        using (var setup = conn.CreateCommand())
        {
            setup.CommandText = "CREATE TABLE dummy_entity (id INTEGER PRIMARY KEY, name TEXT NOT NULL, version INTEGER NOT NULL);";
            // Intentional duplicate `version` values (ties!) broken by unique `id`
            int[] versions = { 1, 1, 1, 2, 2, 3, 3, 3, 3, 4, 5 };
            for (int i = 0; i < versions.Length; i++)
            {
                setup.CommandText += $" INSERT INTO dummy_entity (id, name, version) VALUES ({i + 1}, 'r{i + 1}', {versions[i]});";
            }

            setup.ExecuteNonQuery();
        }

        var visitedIds = new List<int>();
        int? lastVersion = null;
        int? lastId = null;

        while (true)
        {
            var pageQuery = Sql.From<DummyEntity>()
                .OrderBy(x => x.Version)
                .ThenBy(x => x.Id)
                .Limit(pageSize);

            if (lastVersion.HasValue && lastId.HasValue)
            {
                pageQuery = pageQuery.SeekAfter(
                    new CursorKey("version", lastVersion.Value),
                    new CursorKey("id", lastId.Value));
            }

            var compiled = sqlite.Compile(pageQuery);
            using var cmd = conn.CreateCommand();
            cmd.CommandText = compiled.Sql;
            foreach (var kv in compiled.Parameters)
            {
                cmd.Parameters.AddWithValue("@" + kv.Key, kv.Value ?? DBNull.Value);
            }

            int fetchedInPage = 0;
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                int id = reader.GetInt32(reader.GetOrdinal("id"));
                int ver = reader.GetInt32(reader.GetOrdinal("version"));
                visitedIds.Add(id);
                lastVersion = ver;
                lastId = id;
                fetchedInPage++;
            }

            if (fetchedInPage < pageSize)
            {
                break;
            }
        }

        return visitedIds.SequenceEqual(Enumerable.Range(1, 11));
    }

    [Property(MaxTest = 100)]
    public bool Prop10_NoUnhandledCorruptingExceptions_AcrossValidDslCombinations(int id, int minVer, bool asc, PositiveInt lim)
    {
        var q = Sql.From<DummyEntity>()
            .Select("id", "name", "version")
            .Where(x => x.Id != id && x.Version >= minVer);

        q = asc ? q.OrderBy(x => x.Id) : q.OrderByDescending(x => x.Id);
        q = q.Limit(Math.Min(lim.Get, 250));

        foreach (var dialect in AllDialectCompilers)
        {
            var res = dialect.Compile(q);
            if (string.IsNullOrWhiteSpace(res.Sql))
            {
                return false;
            }
        }

        return !string.IsNullOrWhiteSpace(q.GetFingerprint());
    }

    private static List<int> ExecuteSqliteIds(SqliteConnection conn, SqlResult compiled)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = compiled.Sql;
        foreach (var kv in compiled.Parameters)
        {
            cmd.Parameters.AddWithValue("@" + kv.Key, kv.Value ?? DBNull.Value);
        }

        var list = new List<int>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(reader.GetInt32(reader.GetOrdinal("id")));
        }

        return list;
    }
}
