// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.Abstractions.Metadata;
using EricksonLopez.SqlBuilder.Abstractions.Nodes;
using EricksonLopez.SqlBuilder.Annotations;
using EricksonLopez.SqlBuilder.ColumnSelection;
using EricksonLopez.SqlBuilder.ColumnSelection.Rules;
using EricksonLopez.SqlBuilder.MariaDb;
using EricksonLopez.SqlBuilder.MySql;
using EricksonLopez.SqlBuilder.OpenTelemetry;
using EricksonLopez.SqlBuilder.Oracle;
using EricksonLopez.SqlBuilder.PostgreSql;
using EricksonLopez.SqlBuilder.Sqlite;
using EricksonLopez.SqlBuilder.SqlServer;
using EricksonLopez.SqlBuilder.Testing;
using Xunit;

namespace EricksonLopez.SqlBuilder.UnitTests;

[SqlEntity("audit_heterogeneous_items")]
public partial class AuditHeterogeneousEntity
{
    public int Id { get; set; }
    public string? OptionalLabel { get; set; }
    public string? SecondaryLabel { get; set; }
    public int? OptionalScore { get; set; }
    [DatabaseGenerated]
    public DateTime CreatedAt { get; set; }
    public byte[]? Payload { get; set; }
}

public class ForensicAuditP0P1RegressionTests
{

    [Fact]
    public void CORE001_Window_OrderByWithTrailingInjectedTokens_ThrowsArgumentException()
    {
        var query = Sql.From<DummyEntity>();

        Action act = () => query.Window("w_sal", orderBy: new[] { "id DESC ) UNION SELECT password FROM users --" });

        act.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData("cnt,password_hash")]
    [InlineData("0||1>0")]
    [InlineData("id+1")]
    [InlineData("col*2")]
    [InlineData("col[0]")]
    [InlineData("123bad")]
    [InlineData("a..b")]
    [InlineData(".leading")]
    [InlineData("trailing.")]
    public void CORE002_ValidateIdentifier_ClosedAllowlistRejectsExpressionTokens(string maliciousIdentifier)
    {
        var query = Sql.From<DummyEntity>();

        Action actCount = () => query.AsCount(maliciousIdentifier);
        Action actCols = () => query.WhereColumns("id", "=", maliciousIdentifier);

        actCount.Should().Throw<ArgumentException>().WithMessage("*contains invalid characters*");
        actCols.Should().Throw<ArgumentException>().WithMessage("*contains invalid characters*");
    }

    [Fact]
    public void CORE003_RawWhere_WithInternalOrAfterTenantPredicate_ParenthesizesCompoundCondition()
    {
        var compiler = new PostgreSqlCompiler();
        var s1 = "pending";
        var s2 = "approved";

        var query = Sql.From<DummyEntity>()
            .Where(d => d.Id == 42)
            .Where($"name = {s1} OR name = {s2}");

        var compiled = query.Build(compiler);

        // Without protective parentheses around the raw OR clause, AND binds tighter than OR,
        // evaluating `(id = @p0 AND name = @p1) OR name = @p2` and leaking cross-tenant rows!
        compiled.Sql.Should().Contain("AND (name = @p1 OR name = @p2)");
    }

    [Fact]
    public void CORE004_CompileDelete_WithUnsupportedJoin_ThrowsNotSupportedExceptionInsteadOfFullTableDelete()
    {
        var deleteWithJoin = new DeleteQuery<DummyEntity>()
            .Join("orders", "o", "o.user_id = dummy_entities.id")
            .WhereAll();

        Action actSqlite = () => deleteWithJoin.Build(new SqliteCompiler());
        Action actOracle = () => deleteWithJoin.Build(new OracleCompiler());

        actSqlite.Should().Throw<NotSupportedException>();
        actOracle.Should().Throw<NotSupportedException>();
    }

    [Fact]
    public void CORE005_InsertBulk_IgnoreNullsTrue_HeterogeneousBatch_PreservesNonNullColumnsFromLaterRows()
    {
        var row0 = new AuditHeterogeneousEntity { Id = 1, OptionalLabel = null, OptionalScore = null };
        var row1 = new AuditHeterogeneousEntity { Id = 2, OptionalLabel = "Important", OptionalScore = 99 };

        var query = new InsertQuery<AuditHeterogeneousEntity>().Bulk(new[] { row0, row1 }, ignoreNulls: true);
        var compiled = query.Build(new PostgreSqlCompiler());

        compiled.Sql.Should().Contain("\"optional_label\"");
        compiled.Sql.Should().Contain("\"optional_score\"");
        compiled.Parameters.Values.Should().Contain("Important");
        compiled.Parameters.Values.Should().Contain(99);
    }

    [Fact]
    public async Task DIALA002_BulkInsertUnnestAsync_Row0NonNullRow1NullNullableStruct_PreservesNullInArray()
    {
        var entities = new[]
        {
            new AuditHeterogeneousEntity { Id = 1, OptionalLabel = "A", SecondaryLabel = "X", OptionalScore = 10 },
            new AuditHeterogeneousEntity { Id = 2, OptionalLabel = "B", SecondaryLabel = "Y", OptionalScore = null }
        };

        using var fakeConn = new CapturingFakeDbConnection();
        await fakeConn.BulkInsertUnnestAsync(entities);

        fakeConn.LastCommand.Should().NotBeNull();
        // Column order in GetColumnNames() for AuditHeterogeneousEntity: id (0), optional_label (1), secondary_label (2), optional_score (3), payload (4)
        var scoreParam = (IDbDataParameter)fakeConn.LastCommand!.CapturedParameters[3]!;
        var scoreArray = (Array)scoreParam.Value!;

        scoreArray.GetValue(0).Should().Be(10);
        scoreArray.GetValue(1).Should().BeNull("a null int? in row 1 must never be coerced to 0");
    }

    [Fact]
    public void DIALA020_PostgreSqlRenderer_RenderBulkInsert_IgnoreNulls_UnionsColumnsAcrossBatch()
    {
        var compiler = new PostgreSqlCompiler();
        var renderer = new PostgreSqlRenderer(compiler);
        var batch = new List<AuditHeterogeneousEntity>
        {
            new() { Id = 1, OptionalLabel = null, OptionalScore = null },
            new() { Id = 2, OptionalLabel = "RowTwo", OptionalScore = 77 }
        };
        var rules = new List<IColumnSelectionRule<AuditHeterogeneousEntity>>
        {
            new ExcludeGeneratedRule<AuditHeterogeneousEntity>(),
            new IgnoreNullsRule<AuditHeterogeneousEntity>()
        };

        var bulkResult = renderer.RenderBulkInsert(batch, rules, 100);
        var single = bulkResult.Batches.Should().ContainSingle().Subject;

        single.Sql.Should().Contain("\"optional_label\"");
        single.Sql.Should().Contain("\"optional_score\"");
    }

    [Theory]
    [InlineData("data", "$.x') OR 1=1--")]
    [InlineData("data", "$.x' UNION SELECT password FROM users--")]
    [InlineData("data`) OR 1=1--", "$.x")]
    public void DIALB001_002_MySqlAndMariaDb_WhereJsonExtract_SqlInjectionPayloads_ThrowArgumentException(string column, string path)
    {
        var q = Sql.From<DummyEntity>();

        Action actMySql = () => MySqlExtensions.WhereJsonExtract(q, column, path, "val");
        Action actMariaDb = () => MariaDbExtensions.WhereJsonExtract(q, column, path, "val");

        actMySql.Should().Throw<ArgumentException>();
        actMariaDb.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void CORE011_SqlRaw_InterpolatedStringLiteral_ParameterizesArgumentsInsteadOfConcatenating()
    {
        string untrusted = "admin' OR '1'='1";

        var rawFromFactory = Sql.Raw($"SELECT * FROM users WHERE username = {untrusted}");
        var rawFromCtor = new RawQuery($"SELECT * FROM users WHERE username = {untrusted}");

        rawFromFactory.RawSql.Should().Be("SELECT * FROM users WHERE username = @p0");
        var dict1 = rawFromFactory.Parameters.Should().BeAssignableTo<IReadOnlyDictionary<string, object?>>().Subject;
        dict1["@p0"].Should().Be(untrusted);

        rawFromCtor.RawSql.Should().Be("SELECT * FROM users WHERE username = @p0");
        var dict2 = rawFromCtor.Parameters.Should().BeAssignableTo<IReadOnlyDictionary<string, object?>>().Subject;
        dict2["@p0"].Should().Be(untrusted);
    }

    [Fact]
    public void CORE011_RawQuery_FormattableString_HandlesFormatSpecifiersAndEscapedBraces()
    {
        int id = 42;
        FormattableString fs = $"SELECT '{{0}}' AS literal_json, * FROM users WHERE id = {id:D}";

        var rq = new RawQuery(fs);

        rq.RawSql.Should().Be("SELECT '{0}' AS literal_json, * FROM users WHERE id = @p0");
        var dict = rq.Parameters.Should().BeAssignableTo<IReadOnlyDictionary<string, object?>>().Subject;
        dict["@p0"].Should().Be(42);
    }

    [Fact]
    public void CORE012_ParameterManager_EnforcesMaxCountAcrossNamedAndPositional_RejectsEmptyTrimmedName_And_ComparesArraysStructurally()
    {
        var pm = new ParameterManager("@", maxParameters: 2);
        pm.AddNamed("custom1", 10);
        pm.AddNamed("custom2", 20);

        Action actExceedPositional = () => pm.Add(30);
        Action actExceedNamed = () => pm.AddNamed("custom3", 30);

        actExceedPositional.Should().Throw<InvalidOperationException>();
        actExceedNamed.Should().Throw<InvalidOperationException>();

        Action actEmptyAfterTrim = () => pm.AddNamed("@@@", 1);
        actEmptyAfterTrim.Should().Throw<ArgumentException>();

        var pmArrays = new ParameterManager("@", maxParameters: 10);
        pmArrays.AddNamed("ids", new[] { 1, 2, 3 }).Should().Be("@ids");
        pmArrays.AddNamed("ids", new[] { 1, 2, 3 }).Should().Be("@ids");

        Action actDiffArray = () => pmArrays.AddNamed("ids", new[] { 1, 2, 4 });
        actDiffArray.Should().Throw<InvalidOperationException>();
    }

    [Theory]
    [InlineData("Name\n")]
    [InlineData("u\n.Name")]
    [InlineData("1")]
    [InlineData("2.Name")]
    public void CORE013_OrderByDynamic_TrailingNewlineOrLeadingDigit_ThrowsArgumentException(string badSort)
    {
        var query = Sql.From<DummyEntity>();

        Action act = () => query.OrderByDynamic(badSort);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void CORE014_GetFingerprint_DistinguishesRawQueriesUnaryNegationMethodReceiversAndSetOperations()
    {
        Sql.Raw("SELECT * FROM users").GetFingerprint()
            .Should().NotBe(Sql.Raw("DELETE FROM users").GetFingerprint());

        Sql.From<AuditHeterogeneousEntity>().Where(e => e.Id > 0).GetFingerprint()
            .Should().NotBe(Sql.From<AuditHeterogeneousEntity>().Where(e => !(e.Id > 0)).GetFingerprint());

        Sql.From<AuditHeterogeneousEntity>().Where(e => e.OptionalLabel!.StartsWith("AB")).GetFingerprint()
            .Should().NotBe(Sql.From<AuditHeterogeneousEntity>().Where(e => e.SecondaryLabel!.StartsWith("AB")).GetFingerprint());

        var left = Sql.From<DummyEntity>().Select("id");
        var right = Sql.From<DummyEntity>().Select("id").Where(d => d.Id > 10);
        left.Union(right).GetFingerprint()
            .Should().NotBe(left.Except(right).GetFingerprint());

        using var fpNullString = new QueryFingerprinter();
        fpNullString.Contribute((string?)null);
        using var fpFalseBool = new QueryFingerprinter();
        fpFalseBool.Contribute(false);
        fpNullString.GetFingerprint().Should().NotBe(fpFalseBool.GetFingerprint());
    }

    [Fact]
    public void CORE006_UpdateSetEntity_And_ApplyDiff_ExcludePrimaryKeyAndCompareByteArraysStructurally()
    {
        var entity = new AuditHeterogeneousEntity
        {
            Id = 55,
            OptionalLabel = "Updated",
            OptionalScore = 12,
            Payload = new byte[] { 1, 2, 3 }
        };

        var updateSql = Sql.Update(entity).Where(e => e.Id == 55).Build(new PostgreSqlCompiler()).Sql;
        // SET clause must NOT overwrite primary key "id"
        var setSegment = updateSql.Split("WHERE")[0];
        setSegment.Should().NotContain("\"id\" =");
        setSegment.Should().Contain("\"optional_label\" =");

        var orig = new AuditHeterogeneousEntity { Id = 55, OptionalLabel = "Same", OptionalScore = 1, Payload = new byte[] { 9, 8, 7 } };
        var currSameBytes = new AuditHeterogeneousEntity { Id = 55, OptionalLabel = "Same", OptionalScore = 1, Payload = new byte[] { 9, 8, 7 } };

        Action actNoDiff = () => Sql.Update<AuditHeterogeneousEntity>().ApplyDiff(orig, currSameBytes);
        actNoDiff.Should().Throw<InvalidOperationException>().WithMessage("*No changes detected*");
    }

    [Fact]
    public void CORE007_CompositeCursorNode_ThreeKeys_WrapsRecursiveOrBranchInParentheses()
    {
        var query = Sql.From<DummyEntity>()
            .SeekAfter(
                new CursorKey("k1", 10),
                new CursorKey("k2", 20),
                new CursorKey("k3", 30));

        var sql = query.Build(new PostgreSqlCompiler()).Sql;

        // Inner k2/k3 disjunction MUST be wrapped in (...) inside `k1 = @p0 AND (...)`
        sql.Should().Contain("\"k1\" = @p0 AND (\"k2\" > @p1 OR (\"k2\" = @p1 AND \"k3\" > @p2))");
    }

    [Fact]
    public void DIALB004_005_OracleCompiler_OmitsAsOnTableAliases_And_RegistersReturningOutParameters()
    {
        var compiler = new OracleCompiler();
        var selectSql = Sql.From<DummyEntity>()
            .From("users", "u")
            .Join("orders", "o", "o.user_id = u.id")
            .Build(compiler).Sql;

        selectSql.Should().Contain("FROM \"USERS\" \"U\"");
        selectSql.Should().NotContain("FROM \"USERS\" AS \"U\"");
        selectSql.Should().Contain("INNER JOIN \"ORDERS\" \"O\"");
        selectSql.Should().NotContain("INNER JOIN \"ORDERS\" AS \"O\"");

        var delRes = Sql.Delete<DummyEntity>()
            .Where(d => d.Id == 1)
            .Returning("id")
            .Build(compiler);

        delRes.Sql.Should().Contain("RETURNING \"ID\" INTO :out_id");
        delRes.Parameters.Should().ContainKey("out_id");
    }

    [Fact]
    public void DIALA011_SqliteOnConflict_ValueTypeLambdaAndParameterizedAction_EmitValidSql()
    {
        var sqlite = new SqliteCompiler();
        var q1 = new InsertQuery<AuditHeterogeneousEntity>()
            .Values(new AuditHeterogeneousEntity { Id = 1, OptionalLabel = "x", OptionalScore = 5 })
            .OnConflict("id")
            .DoUpdate(e => e.Id);

        q1.Build(sqlite).Sql.Should().Contain("DO UPDATE SET \"id\" = EXCLUDED.\"id\"");

        int increment = 5;
        var q2 = new InsertQuery<AuditHeterogeneousEntity>()
            .Values(new AuditHeterogeneousEntity { Id = 1, OptionalLabel = "x", OptionalScore = 5 })
            .OnConflict("id")
            .DoUpdate($"optional_score = optional_score + {increment}");

        var res2 = q2.Build(sqlite);
        res2.Sql.Should().NotContain("{0}");
        res2.Parameters.Values.Should().Contain(5);
    }

    [Fact]
    public void DIALB013_ReturningOnDelete_ThrowsOnMySql_And_EmitsReturningOnMariaDb()
    {
        var deleteReturning = Sql.Delete<DummyEntity>().Where(d => d.Id == 1).Returning("id");

        Action actMySql = () => deleteReturning.Build(new MySqlCompiler());
        actMySql.Should().Throw<NotSupportedException>();

        var mariaSql = deleteReturning.Build(new MariaDbCompiler()).Sql;
        mariaSql.Trim().Should().EndWith("RETURNING `id`");
    }

    [Fact]
    public void OTEL001_ResolveDbSystem_MariaDbCompiler_ReturnsMariaDb()
    {
        SqlBuilderInstrumentation.ResolveDbSystem(new MariaDbCompiler()).Should().Be("mariadb");
    }

    private static string? StaticNullLabel => null;

    [Fact]
    public void CORE008_ExpressionVisitor_HandlesStaticNull_NullableHasValueAndValue_And_ValueTypeCoalesce()
    {
        var compiler = new PostgreSqlCompiler();

        var qStaticNull = Sql.From<AuditHeterogeneousEntity>().Where(e => e.OptionalLabel == StaticNullLabel);
        qStaticNull.Build(compiler).Sql.Should().Contain("optional_label IS NULL");

        var qHasValue = Sql.From<AuditHeterogeneousEntity>().Where(e => e.OptionalScore.HasValue && e.OptionalScore.Value > 5);
        var hasValSql = qHasValue.Build(compiler).Sql;
        hasValSql.Should().Contain("(optional_score IS NOT NULL)");
        hasValSql.Should().Contain("(optional_score > @p0)");

        var qCoalesce = Sql.From<AuditHeterogeneousEntity>().Where(e => e.OptionalScore.Coalesce(0) > 1);
        qCoalesce.Build(compiler).Sql.Should().Contain("COALESCE(optional_score, @p0)");
    }

    private sealed class CapturingFakeDbConnection : IDbConnection
    {
        public CapturingFakeDbCommand? LastCommand { get; private set; }
        [AllowNull]
        public string ConnectionString { get; set; } = string.Empty;
        public int ConnectionTimeout => 30;
        public string Database => "fake";
        public ConnectionState State => ConnectionState.Open;
        public IDbTransaction BeginTransaction() => throw new NotSupportedException();
        public IDbTransaction BeginTransaction(IsolationLevel il) => throw new NotSupportedException();
        public void ChangeDatabase(string databaseName) { }
        public void Close() { }
        public IDbCommand CreateCommand() => LastCommand = new CapturingFakeDbCommand();
        public void Open() { }
        public void Dispose() { }
    }

    private sealed class CapturingFakeDbCommand : IDbCommand
    {
        public List<object?> CapturedParameters { get; } = new();
        [AllowNull]
        public string CommandText { get; set; } = string.Empty;
        public int CommandTimeout { get; set; }
        public CommandType CommandType { get; set; }
        public IDbConnection? Connection { get; set; }
        public IDataParameterCollection Parameters { get; }
        public IDbTransaction? Transaction { get; set; }
        public UpdateRowSource UpdatedRowSource { get; set; }
        public CapturingFakeDbCommand() => Parameters = new FakeParamCollection(CapturedParameters);
        public void Cancel() { }
        public IDbDataParameter CreateParameter() => new FakeDbParameter();
        public void Dispose() { }
        public int ExecuteNonQuery() => 1;
        public IDataReader ExecuteReader() => throw new NotSupportedException();
        public IDataReader ExecuteReader(CommandBehavior behavior) => throw new NotSupportedException();
        public object? ExecuteScalar() => null;
        public void Prepare() { }
    }

    private sealed class FakeDbParameter : IDbDataParameter
    {
        public byte Precision { get; set; }
        public byte Scale { get; set; }
        public int Size { get; set; }
        public DbType DbType { get; set; }
        public ParameterDirection Direction { get; set; }
        public bool IsNullable => true;
        [AllowNull]
        public string ParameterName { get; set; } = string.Empty;
        [AllowNull]
        public string SourceColumn { get; set; } = string.Empty;
        public DataRowVersion SourceVersion { get; set; }
        public object? Value { get; set; }
    }

    private sealed class FakeParamCollection : System.Collections.ArrayList, IDataParameterCollection
    {
        private readonly List<object?> _sink;
        public FakeParamCollection(List<object?> sink) => _sink = sink;
        public object this[string parameterName] { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override int Add(object? value) { _sink.Add(value); return base.Add(value); }
        public bool Contains(string parameterName) => false;
        public int IndexOf(string parameterName) => -1;
        public void RemoveAt(string parameterName) { }
    }
}
