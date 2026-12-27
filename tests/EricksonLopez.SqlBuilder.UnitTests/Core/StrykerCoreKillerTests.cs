// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using System.Text;
using AwesomeAssertions;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.Abstractions.Nodes;
using EricksonLopez.SqlBuilder.Annotations;
using Xunit;

namespace EricksonLopez.SqlBuilder.UnitTests;

public class StrykerCoreKillerTests
{
    private sealed class TestCompiler : SqlCompilerBase
    {
        protected override EricksonLopez.SqlBuilder.Builders.ISqlRenderer AotRenderer => throw new NotImplementedException();
    }

    private readonly TestCompiler _compiler = new();

    public sealed class TestUser : ISqlEntity
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        public int Age { get; set; }
        public int? NullableAge { get; set; }
        public string GetTableName() => "users";
        public string[] GetColumnNames() => new[] { "id", "name", "age" };
        public object?[] GetValues() => new object?[] { Id, Name, Age };
        public string[] GetAllColumnNames() => GetColumnNames();
        public object?[] GetAllValues() => GetValues();
        public IReadOnlyDictionary<string, string> GetPropertyMap() => new Dictionary<string, string>
        {
            ["Id"] = "id",
            ["Name"] = "name",
            ["Age"] = "age"
        };
        public string[] GetIndexedColumns() => new[] { "id" };
    }

    public sealed class SinglePkOnlyEntity : ISqlEntity
    {
        public int Id { get; set; }
        public string GetTableName() => "single_pk";
        public string[] GetColumnNames() => new[] { "id" };
        public object?[] GetValues() => new object?[] { Id };
        public string[] GetAllColumnNames() => GetColumnNames();
        public object?[] GetAllValues() => GetValues();
        public IReadOnlyDictionary<string, string> GetPropertyMap() => null!;
        public string[] GetIndexedColumns() => new[] { "id" };
    }

    public sealed class LowercaseIdNoMapEntity : ISqlEntity
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string GetTableName() => "lower_no_map";
        public string[] GetColumnNames() => new[] { "name", "id" };
        public object?[] GetValues() => new object?[] { Name, Id };
        public string[] GetAllColumnNames() => GetColumnNames();
        public object?[] GetAllValues() => GetValues();
        public IReadOnlyDictionary<string, string> GetPropertyMap() => null!;
        public string[] GetIndexedColumns() => Array.Empty<string>();
    }

    public sealed class UppercaseIdMapEntity : ISqlEntity
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string GetTableName() => "upper_map";
        public string[] GetColumnNames() => new[] { "name", "user_id" };
        public object?[] GetValues() => new object?[] { Name, Id };
        public string[] GetAllColumnNames() => GetColumnNames();
        public object?[] GetAllValues() => GetValues();
        public IReadOnlyDictionary<string, string> GetPropertyMap() => new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Name"] = "name",
            ["Id"] = "user_id"
        };
        public string[] GetIndexedColumns() => Array.Empty<string>();
    }

    private sealed class CustomSqlQuery : ISqlQuery
    {
        public CustomSqlQuery(string? tag, string contribution)
        {
            Tag = tag;
            _contribution = contribution;
        }

        private readonly string _contribution;
        public string? Tag { get; }
        public SqlResult Build(ISqlCompiler compiler) => new("SELECT 1", new Dictionary<string, object?>());
        public void ContributeToFingerprint(IQueryFingerprinter fingerprinter) => fingerprinter.Contribute(_contribution);
    }

    private sealed class PgSql
    {
        public static bool ILike(string? a, string b) => true;
    }

    [Fact]
    public void GetFingerprint_AllNodeKindsAndFields_ProducesDistinctDeterministicHashes()
    {
        Action nullAct = () => ((ISqlQuery)null!).GetFingerprint();
        nullAct.Should().Throw<ArgumentNullException>();

        // RawQuery + Tag + Parameters count (same SQL, differing parameter count)
        var raw1 = new RawQuery("SELECT * FROM users WHERE id = @p0", new Dictionary<string, object?> { ["@p0"] = 1 }).WithTag("t1");
        var raw2 = new RawQuery("SELECT * FROM users WHERE id = @p0", new Dictionary<string, object?> { ["@p0"] = 2 }).WithTag("t1");
        var raw3 = new RawQuery("SELECT * FROM users WHERE id = @p0", new Dictionary<string, object?> { ["@p0"] = 1, ["@p1"] = 2 }).WithTag("t1");
        raw1.GetFingerprint().Should().Be(raw2.GetFingerprint());
        raw1.GetFingerprint().Should().NotBe(raw3.GetFingerprint());
        raw1.GetFingerprint().Should().NotBe(raw1.WithTag("t2").GetFingerprint());

        // Custom ISqlQuery (non-RawQuery, non-IAstQuery)
        new CustomSqlQuery("t", "a").GetFingerprint().Should().NotBe(new CustomSqlQuery("t", "b").GetFingerprint());

        var subA = Sql.From<TestUser>("orders").Select("id");
        var subB = Sql.From<TestUser>("invoices").Select("id");

        // SetOperationNode
        var set1 = ((SelectQuery<TestUser>)Sql.From<TestUser>("users").Select("id")).Union(subA);
        var set2 = ((SelectQuery<TestUser>)Sql.From<TestUser>("users").Select("id")).UnionAll(subA);
        var set3 = ((SelectQuery<TestUser>)Sql.From<TestUser>("users").Select("id")).Union(subB);
        set1.GetFingerprint().Should().NotBe(set2.GetFingerprint());
        set1.GetFingerprint().Should().NotBe(set3.GetFingerprint());

        // ExistsWhereNode
        var ex1 = Sql.From<TestUser>("users").WhereExists(subA);
        var ex2 = Sql.From<TestUser>("users").WhereNotExists(subA);
        var ex3 = Sql.From<TestUser>("users").AddNodeForTest(new ExistsWhereNode(subA, IsNot: false, IsOr: true));
        var ex4 = Sql.From<TestUser>("users").WhereExists(subB);
        ex1.GetFingerprint().Should().NotBe(ex2.GetFingerprint());
        ex1.GetFingerprint().Should().NotBe(ex3.GetFingerprint());
        ex1.GetFingerprint().Should().NotBe(ex4.GetFingerprint());

        // CteNode
        var c1 = Sql.From<TestUser>("users").CTE("c1", subA);
        var c2 = Sql.From<TestUser>("users").CTE("c2", subA);
        var c3 = Sql.From<TestUser>("users").RecursiveCTE("c1", subA);
        var c4 = Sql.From<TestUser>("users").CTE("c1", subA, MaterializationHint.Materialized);
        var c5 = Sql.From<TestUser>("users").CTE("c1", subB);
        c1.GetFingerprint().Should().NotBe(c2.GetFingerprint());
        c1.GetFingerprint().Should().NotBe(c3.GetFingerprint());
        c1.GetFingerprint().Should().NotBe(c4.GetFingerprint());
        c1.GetFingerprint().Should().NotBe(c5.GetFingerprint());

        // SubqueryFromNode & ScalarSubquerySelectNode
        new SelectQuery<TestUser>().From(subA, "s").GetFingerprint().Should().NotBe(new SelectQuery<TestUser>().From(subB, "s").GetFingerprint());
        Sql.From<TestUser>("users").Select(subA, "s").GetFingerprint().Should().NotBe(Sql.From<TestUser>("users").Select(subB, "s").GetFingerprint());

        // SubqueryJoinNode with and without ExpressionCondition
        Expression<Func<TestUser, bool>> je1 = u => u.Id == 1;
        Expression<Func<TestUser, bool>> je2 = u => u.Id == 2;
        var sj1 = new SelectQuery<TestUser>().AddNodeForTest(new SubqueryJoinNode(JoinType.Inner, subA, "s", null, false, je1));
        var sj2 = new SelectQuery<TestUser>().AddNodeForTest(new SubqueryJoinNode(JoinType.Inner, subB, "s", null, false, je1));
        var sj3 = new SelectQuery<TestUser>().AddNodeForTest(new SubqueryJoinNode(JoinType.Inner, subA, "s", null, false, je2));
        var sj4 = new SelectQuery<TestUser>().AddNodeForTest(new SubqueryJoinNode(JoinType.Inner, subA, "s", null, false, null));
        sj1.GetFingerprint().Should().NotBe(sj2.GetFingerprint());
        sj1.GetFingerprint().Should().NotBe(sj3.GetFingerprint());
        sj1.GetFingerprint().Should().NotBe(sj4.GetFingerprint());

        // InsertSelectNode (vary 1 field at a time, including null vs empty Columns)
        var isBase = new InsertQuery<TestUser>().AddNodeForTest(new InsertSelectNode("t", new[] { "a" }, subA));
        var isDiffTbl = new InsertQuery<TestUser>().AddNodeForTest(new InsertSelectNode("t2", new[] { "a" }, subA));
        var isDiffLen = new InsertQuery<TestUser>().AddNodeForTest(new InsertSelectNode("t", new[] { "a", "b" }, subA));
        var isDiffCol = new InsertQuery<TestUser>().AddNodeForTest(new InsertSelectNode("t", new[] { "b" }, subA));
        var isDiffSub = new InsertQuery<TestUser>().AddNodeForTest(new InsertSelectNode("t", new[] { "a" }, subB));
        var isNullCols = new InsertQuery<TestUser>().AddNodeForTest(new InsertSelectNode("t", null, subA));
        var isEmptyCols = new InsertQuery<TestUser>().AddNodeForTest(new InsertSelectNode("t", Array.Empty<string>(), subA));
        isBase.GetFingerprint().Should().NotBe(isDiffTbl.GetFingerprint()).And.NotBe(isDiffLen.GetFingerprint()).And.NotBe(isDiffCol.GetFingerprint()).And.NotBe(isDiffSub.GetFingerprint()).And.NotBe(isNullCols.GetFingerprint());
        isNullCols.GetFingerprint().Should().NotBe(isEmptyCols.GetFingerprint());

        // OnConflictNode (vary 1 field at a time, including null vs empty TargetColumns)
        Expression<Func<TestUser, string?>> ocExpr1 = u => u.Name;
        Expression<Func<TestUser, int>> ocExpr2 = u => u.Age;
        var ocBase = new SelectQuery<TestUser>().AddNodeForTest(new OnConflictNode(new[] { "id" }, "DO NOTHING", ocExpr1, null));
        var ocDiffCol = new SelectQuery<TestUser>().AddNodeForTest(new OnConflictNode(new[] { "email" }, "DO NOTHING", ocExpr1, null));
        var ocDiffAct = new SelectQuery<TestUser>().AddNodeForTest(new OnConflictNode(new[] { "id" }, "DO UPDATE", ocExpr1, null));
        var ocDiffExpr = new SelectQuery<TestUser>().AddNodeForTest(new OnConflictNode(new[] { "id" }, "DO NOTHING", ocExpr2, null));
        var ocNullCols = new SelectQuery<TestUser>().AddNodeForTest(new OnConflictNode(null!, "DO NOTHING", ocExpr1, null));
        var ocEmptyCols = new SelectQuery<TestUser>().AddNodeForTest(new OnConflictNode(Array.Empty<string>(), "DO NOTHING", ocExpr1, null));
        ocBase.GetFingerprint().Should().NotBe(ocDiffCol.GetFingerprint()).And.NotBe(ocDiffAct.GetFingerprint()).And.NotBe(ocDiffExpr.GetFingerprint()).And.NotBe(ocNullCols.GetFingerprint());
        ocNullCols.GetFingerprint().Should().NotBe(ocEmptyCols.GetFingerprint());

        // CompositeCursorNode (vary 1 field at a time)
        var ccBase = new SelectQuery<TestUser>().AddNodeForTest(new CompositeCursorNode(new[] { new CursorKey("id", 1, false) }, true));
        var ccDiffDir = new SelectQuery<TestUser>().AddNodeForTest(new CompositeCursorNode(new[] { new CursorKey("id", 1, false) }, false));
        var ccDiffCol = new SelectQuery<TestUser>().AddNodeForTest(new CompositeCursorNode(new[] { new CursorKey("name", 1, false) }, true));
        var ccDiffDesc = new SelectQuery<TestUser>().AddNodeForTest(new CompositeCursorNode(new[] { new CursorKey("id", 1, true) }, true));
        var ccNull = new SelectQuery<TestUser>().AddNodeForTest(new CompositeCursorNode(null!, true));
        ccBase.GetFingerprint().Should().NotBe(ccDiffDir.GetFingerprint()).And.NotBe(ccDiffCol.GetFingerprint()).And.NotBe(ccDiffDesc.GetFingerprint()).And.NotBe(ccNull.GetFingerprint());

        // ConcurrencyTokenNode (vary 1 field at a time)
        var ctBase = new SelectQuery<TestUser>().AddNodeForTest(new ConcurrencyTokenNode("ver", 1, null, true));
        var ctDiffCol = new SelectQuery<TestUser>().AddNodeForTest(new ConcurrencyTokenNode("ver2", 1, null, true));
        var ctDiffInc = new SelectQuery<TestUser>().AddNodeForTest(new ConcurrencyTokenNode("ver", 1, null, false));
        ctBase.GetFingerprint().Should().NotBe(ctDiffCol.GetFingerprint()).And.NotBe(ctDiffInc.GetFingerprint());

        // ValuesNode (vary empty, single-row col count, multi-row)
        var valEmpty = new InsertQuery<TestUser>().AddNodeForTest(new ValuesNode(Array.Empty<IReadOnlyList<object?>>()));
        var valOneCol = new InsertQuery<TestUser>().AddNodeForTest(new ValuesNode(new IReadOnlyList<object?>[] { new object?[] { 1 } }));
        var valTwoCol = new InsertQuery<TestUser>().AddNodeForTest(new ValuesNode(new IReadOnlyList<object?>[] { new object?[] { 1, 2 } }));
        var valTwoRows = new InsertQuery<TestUser>().AddNodeForTest(new ValuesNode(new IReadOnlyList<object?>[] { new object?[] { 1 }, new object?[] { 2 } }));
        valEmpty.GetFingerprint().Should().NotBe(valOneCol.GetFingerprint());
        valOneCol.GetFingerprint().Should().NotBe(valTwoCol.GetFingerprint()).And.NotBe(valTwoRows.GetFingerprint());

        // CaseNode (vary 1 field at a time)
        var caseBase = new SelectQuery<TestUser>().AddNodeForTest(new CaseNode(new[] { new CaseWhenBranch("a = 1", null, "'X'", null) }, "'Y'", null, "lbl"));
        var caseDiffAlias = new SelectQuery<TestUser>().AddNodeForTest(new CaseNode(new[] { new CaseWhenBranch("a = 1", null, "'X'", null) }, "'Y'", null, "lbl2"));
        var caseDiffElse = new SelectQuery<TestUser>().AddNodeForTest(new CaseNode(new[] { new CaseWhenBranch("a = 1", null, "'X'", null) }, "'Z'", null, "lbl"));
        var caseDiffWhen = new SelectQuery<TestUser>().AddNodeForTest(new CaseNode(new[] { new CaseWhenBranch("a = 2", null, "'X'", null) }, "'Y'", null, "lbl"));
        var caseDiffThen = new SelectQuery<TestUser>().AddNodeForTest(new CaseNode(new[] { new CaseWhenBranch("a = 1", null, "'W'", null) }, "'Y'", null, "lbl"));
        var caseNullBranches = new SelectQuery<TestUser>().AddNodeForTest(new CaseNode(null!, "'Y'", null, "lbl"));
        var caseEmptyBranches = new SelectQuery<TestUser>().AddNodeForTest(new CaseNode(Array.Empty<CaseWhenBranch>(), "'Y'", null, "lbl"));
        caseBase.GetFingerprint().Should().NotBe(caseDiffAlias.GetFingerprint()).And.NotBe(caseDiffElse.GetFingerprint()).And.NotBe(caseDiffWhen.GetFingerprint()).And.NotBe(caseDiffThen.GetFingerprint()).And.NotBe(caseNullBranches.GetFingerprint()).And.NotBe(caseEmptyBranches.GetFingerprint());

        // WindowNode (vary 1 field at a time, including null vs empty PartitionBy / OrderBy)
        var winBase = new SelectQuery<TestUser>().AddNodeForTest(new WindowNode("w1", new[] { "dept" }, new[] { "id" }));
        var winDiffName = new SelectQuery<TestUser>().AddNodeForTest(new WindowNode("w2", new[] { "dept" }, new[] { "id" }));
        var winDiffPart = new SelectQuery<TestUser>().AddNodeForTest(new WindowNode("w1", new[] { "team" }, new[] { "id" }));
        var winDiffOrd = new SelectQuery<TestUser>().AddNodeForTest(new WindowNode("w1", new[] { "dept" }, new[] { "name" }));
        var winNullPart = new SelectQuery<TestUser>().AddNodeForTest(new WindowNode("w1", null, new[] { "id" }));
        var winEmptyPart = new SelectQuery<TestUser>().AddNodeForTest(new WindowNode("w1", Array.Empty<string>(), new[] { "id" }));
        var winNullOrd = new SelectQuery<TestUser>().AddNodeForTest(new WindowNode("w1", new[] { "dept" }, null));
        var winEmptyOrd = new SelectQuery<TestUser>().AddNodeForTest(new WindowNode("w1", new[] { "dept" }, Array.Empty<string>()));
        winBase.GetFingerprint().Should().NotBe(winDiffName.GetFingerprint()).And.NotBe(winDiffPart.GetFingerprint()).And.NotBe(winDiffOrd.GetFingerprint());
        winNullPart.GetFingerprint().Should().NotBe(winEmptyPart.GetFingerprint());
        winNullOrd.GetFingerprint().Should().NotBe(winEmptyOrd.GetFingerprint());

        // WindowFunctionNode (vary 1 field at a time)
        Expression<Func<TestUser, bool>> wfFilter1 = u => u.Age > 18;
        Expression<Func<TestUser, bool>> wfFilter2 = u => u.Age > 21;
        var wfBase = new SelectQuery<TestUser>().AddNodeForTest(new WindowFunctionNode("SUM", "Age", null, null, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<bool>(), "s1", FilterRaw: "x=1", FilterExpression: wfFilter1));
        var wfDiffFn = new SelectQuery<TestUser>().AddNodeForTest(new WindowFunctionNode("AVG", "Age", null, null, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<bool>(), "s1", FilterRaw: "x=1", FilterExpression: wfFilter1));
        var wfDiffCol = new SelectQuery<TestUser>().AddNodeForTest(new WindowFunctionNode("SUM", "Id", null, null, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<bool>(), "s1", FilterRaw: "x=1", FilterExpression: wfFilter1));
        var wfDiffAlias = new SelectQuery<TestUser>().AddNodeForTest(new WindowFunctionNode("SUM", "Age", null, null, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<bool>(), "s2", FilterRaw: "x=1", FilterExpression: wfFilter1));
        var wfDiffRaw = new SelectQuery<TestUser>().AddNodeForTest(new WindowFunctionNode("SUM", "Age", null, null, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<bool>(), "s1", FilterRaw: "x=2", FilterExpression: wfFilter1));
        var wfDiffExpr = new SelectQuery<TestUser>().AddNodeForTest(new WindowFunctionNode("SUM", "Age", null, null, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<bool>(), "s1", FilterRaw: "x=1", FilterExpression: wfFilter2));
        wfBase.GetFingerprint().Should().NotBe(wfDiffFn.GetFingerprint()).And.NotBe(wfDiffCol.GetFingerprint()).And.NotBe(wfDiffAlias.GetFingerprint()).And.NotBe(wfDiffRaw.GetFingerprint()).And.NotBe(wfDiffExpr.GetFingerprint());

        // WindowPageNode (vary 1 field at a time)
        var wpBase = new SelectQuery<TestUser>().AddNodeForTest(new WindowPageNode(1, 10, "id", true));
        var wpDiffCol = new SelectQuery<TestUser>().AddNodeForTest(new WindowPageNode(1, 10, "name", true));
        var wpDiffDesc = new SelectQuery<TestUser>().AddNodeForTest(new WindowPageNode(1, 10, "id", false));
        wpBase.GetFingerprint().Should().NotBe(wpDiffCol.GetFingerprint()).And.NotBe(wpDiffDesc.GetFingerprint());

        // GroupByNode (vary null Sets, empty Sets, single set size, multi set)
        var gNullSets = new SelectQuery<TestUser>().AddNodeForTest(new GroupByNode(new[] { "dept" }, GroupByType.Standard, null));
        var gEmptySets = new SelectQuery<TestUser>().AddNodeForTest(new GroupByNode(new[] { "dept" }, GroupByType.Standard, Array.Empty<IReadOnlyList<string>>()));
        var gOneColSet = new SelectQuery<TestUser>().AddNodeForTest(new GroupByNode(Array.Empty<string>(), GroupByType.GroupingSets, new IReadOnlyList<string>[] { new[] { "dept" } }));
        var gTwoColSet = new SelectQuery<TestUser>().AddNodeForTest(new GroupByNode(Array.Empty<string>(), GroupByType.GroupingSets, new IReadOnlyList<string>[] { new[] { "dept", "role" } }));
        gNullSets.GetFingerprint().Should().NotBe(gEmptySets.GetFingerprint());
        gOneColSet.GetFingerprint().Should().NotBe(gTwoColSet.GetFingerprint());
    }

    [Fact]
    public void RawQuery_ParsingAndValidationBoundaries_KillAllFormatMutants()
    {
        Action empty = () => _ = new RawQuery("   ");
        empty.Should().Throw<ArgumentException>().WithMessage("*SQL cannot be empty*");

        Action emptyInterpolated = () => _ = new RawQuery($"   ");
        emptyInterpolated.Should().Throw<ArgumentException>().WithMessage("*SQL cannot be empty*");

        // SqlInterpolatedStringHandler multi-param, alignment, format, string literal
        int iv = 7;
        string? sv = "ok";
        var rawInterp = new RawQuery($"SELECT {iv,3:D2} AS a, {sv} AS b, {9} AS c");
        rawInterp.RawSql.Should().Be("SELECT @p0 AS a, @p1 AS b, @p2 AS c");
        ((IReadOnlyDictionary<string, object?>)rawInterp.Parameters!).Should().ContainKey("@p0").And.ContainKey("@p1").And.ContainKey("@p2");

        Action nullFs = () => _ = new RawQuery((FormattableString)null!);
        nullFs.Should().Throw<ArgumentNullException>();

        // Escaped {{ and }} around parameter
        var escaped = new RawQuery((FormattableString)$"SELECT '{{' || {42} || '}}'");
        escaped.RawSql.Should().Be("SELECT '{' || @p0 || '}'");
        ((IReadOnlyDictionary<string, object?>)escaped.Parameters!)["@p0"].Should().Be(42);

        // Alignment and format specifier combinations: {0,5:D2}, {0:N2,5}, {0,-1}
        var fsAlignFmt = FormattableStringFactory.Create("SELECT {0,5:D2} + {1:N2} + {2,-1}", 7, 3.5m, "x");
        var qAlignFmt = new RawQuery(fsAlignFmt);
        qAlignFmt.RawSql.Should().Be("SELECT @p0 + @p1 + @p2");

        var fsColonBeforeComma = FormattableStringFactory.Create("SELECT {0:N2,5}", 3.5m);
        new RawQuery(fsColonBeforeComma).RawSql.Should().Be("SELECT @p0");

        // Malformed placeholders
        static FormattableString MakeRawFs(string fmt, params object?[] args) => FormattableStringFactory.Create(fmt, args);

        Action unclosed = () => _ = new RawQuery(MakeRawFs("SELECT {", 1));
        unclosed.Should().Throw<FormatException>().WithMessage("*Unclosed placeholder brace*");

        Action strayClose = () => _ = new RawQuery(MakeRawFs("SELECT }", 1));
        strayClose.Should().Throw<FormatException>().WithMessage("*Unescaped closing brace*");

        Action badIndex1 = () => _ = new RawQuery(MakeRawFs("SELECT {99}", 1));
        badIndex1.Should().Throw<FormatException>().WithMessage("*Invalid FormattableString argument index*");

        Action badIndex2 = () => _ = new RawQuery(MakeRawFs("SELECT {abc}", 1));
        badIndex2.Should().Throw<FormatException>().WithMessage("*Invalid FormattableString argument index*");
    }

    [Fact]
    public void SelectQuery_OperatorsLimitsCtesAndWindowOrderBy_KillAllSelectMutants()
    {
        var q = Sql.From<TestUser>("users");

        // AsCount("") empty alias vs explicit alias
        q.AsCount("").Build(_compiler).Sql.Should().Contain("COUNT(*)").And.NotContain("AS");
        q.AsCount("total").Build(_compiler).Sql.Should().Contain("COUNT(*) AS total");

        // Empty @operator across all 5 methods (assert null/whitespace message before ValidateOperator)
        Action op1 = () => q.WhereColumns("id", " ", "id");
        op1.Should().Throw<ArgumentException>().WithMessage("*cannot be null or whitespace*");
        Action op2 = () => q.WhereDate("id", " ", 1);
        op2.Should().Throw<ArgumentException>().WithMessage("*cannot be null or whitespace*");
        Action op3 = () => q.WhereYear("id", " ", 2020);
        op3.Should().Throw<ArgumentException>().WithMessage("*cannot be null or whitespace*");
        Action op4 = () => q.WhereMonth("id", " ", 1);
        op4.Should().Throw<ArgumentException>().WithMessage("*cannot be null or whitespace*");
        Action op5 = () => q.WhereDay("id", "", 1);
        op5.Should().Throw<ArgumentException>().WithMessage("*cannot be null or whitespace*");

        // Limit(-1) & Offset(-1) param names
        ((Action)(() => q.Limit(-1))).Should().Throw<ArgumentOutOfRangeException>().WithParameterName("limit");
        ((Action)(() => q.Offset(-1))).Should().Throw<ArgumentOutOfRangeException>().WithParameterName("offset");

        // CTE / RecursiveCTE / Window name whitespace validation
        var cte = Sql.From<TestUser>("t").Select("id");
        Action w1 = () => q.CTE(" ", cte);
        w1.Should().Throw<ArgumentException>().WithParameterName("name").WithMessage("*empty*whitespace*");
        Action w2 = () => q.CTE("bad name!", cte);
        w2.Should().Throw<ArgumentException>();
        Action w3 = () => q.RecursiveCTE(" ", cte);
        w3.Should().Throw<ArgumentException>().WithParameterName("name").WithMessage("*empty*whitespace*");
        Action w4 = () => q.RecursiveCTE("bad name!", cte);
        w4.Should().Throw<ArgumentException>();
        Action w5 = () => q.CTE("valid_cte", cte, MaterializationHint.Default);
        w5.Should().NotThrow();
        Action w6 = () => q.CTE("   ", cte, MaterializationHint.Materialized);
        w6.Should().Throw<ArgumentException>().WithParameterName("name").WithMessage("*empty*whitespace*");
        Action w7 = () => q.CTE("bad name!", cte, MaterializationHint.Materialized);
        w7.Should().Throw<ArgumentException>();
        Action w8 = () => q.RecursiveCTE("valid_cte", cte, MaterializationHint.Materialized);
        w8.Should().NotThrow();
        Action w9 = () => q.RecursiveCTE("   ", cte, MaterializationHint.Materialized);
        w9.Should().Throw<ArgumentException>().WithParameterName("name").WithMessage("*empty*whitespace*");
        Action w10 = () => q.RecursiveCTE("bad name!", cte, MaterializationHint.Materialized);
        w10.Should().Throw<ArgumentException>();
        Action wWinEmpty = () => q.Window(" ", null, null);
        wWinEmpty.Should().Throw<ArgumentException>().WithParameterName("name").WithMessage("*empty*whitespace*");

        // RawHavingNode + ContainsTopLevelOrKeyword quotes, brackets, depth, empty, word boundaries
        var grp = q.GroupBy("id");
        grp.Having($"a = {1} or b = {2}").Build(_compiler).Sql.Should().Contain("HAVING (a = @p0 or b = @p1)");
        grp.Having($"'or''or' = {1}").Build(_compiler).Sql.Should().Contain("HAVING 'or''or' = @p0");
        grp.Having($"[or_col] = {1} AND [x] = {2}").Build(_compiler).Sql.Should().Contain("HAVING [or_col] = @p0 AND [x] = @p1");
        grp.Having($"(a = 1 OR b = 2)").Build(_compiler).Sql.Should().Contain("HAVING (a = 1 OR b = 2)");
        grp.Having($"order_id = {1}").Build(_compiler).Sql.Should().Contain("HAVING order_id = @p0");
        grp.Having($"   ").Build(_compiler).Sql.Should().EndWith("HAVING");

        // RawSelectNode with Distinct
        var rawSelDistinct = q.RawSelect($"COUNT(id)").Distinct().Build(_compiler);
        rawSelDistinct.Sql.Should().Be("SELECT DISTINCT COUNT(id) FROM \"users\"");

        // CompositeCursorNode empty & null guards (Visit returns cleanly without cursor predicates)
        var ccEmptySql = new SelectQuery<TestUser>().From("users").AddNodeForTest(new CompositeCursorNode(Array.Empty<CursorKey>(), true)).Build(_compiler).Sql;
        ccEmptySql.Should().EndWith("WHERE");
        var ccNullSql = new SelectQuery<TestUser>().From("users").AddNodeForTest(new CompositeCursorNode(null!, true)).Build(_compiler).Sql;
        ccNullSql.Should().EndWith("WHERE");

        // DeleteQuery with CTE
        var delWithCte = ((ISqlQuery)((DeleteQuery<TestUser>)new DeleteQuery<TestUser>().Delete("users")).AddNode(new CteNode("c_del", cte)).AddNode(new RawWhereNode("id = 1", null))).Build(_compiler);
        delWithCte.Sql.Should().StartWith("WITH \"c_del\" AS (");

        // Window OrderBy validation branches (2, 3, 4, 5 parts + NULLS FIRST / LAST)
        Action woEmpty = () => q.Window("w", null, new[] { "  " });
        woEmpty.Should().Throw<ArgumentException>();

        Action woBadDir = () => q.Window("w", null, new[] { "id SIDEWAYS" });
        woBadDir.Should().Throw<ArgumentException>().WithMessage("*Invalid sort direction*");

        Action woBad3Parts = () => q.Window("w", null, new[] { "id NULLS MIDDLE" });
        woBad3Parts.Should().Throw<ArgumentException>().WithMessage("*Invalid orderBy clause*");

        Action woBad4Parts = () => q.Window("w", null, new[] { "id BAD NULLS FIRST" });
        woBad4Parts.Should().Throw<ArgumentException>().WithMessage("*Invalid orderBy clause*");

        Action woBad4PartsNulls = () => q.Window("w", null, new[] { "id ASC NOTNULLS FIRST" });
        woBad4PartsNulls.Should().Throw<ArgumentException>().WithMessage("*Invalid orderBy clause*");

        Action woBad4PartsPos = () => q.Window("w", null, new[] { "id ASC NULLS MIDDLE" });
        woBad4PartsPos.Should().Throw<ArgumentException>().WithMessage("*Invalid orderBy clause*");

        Action woTooMany = () => q.Window("w", null, new[] { "id ASC NULLS FIRST EXTRA" });
        woTooMany.Should().Throw<ArgumentException>().WithMessage("*Invalid orderBy clause*");

        var woGoodNullsFirst = q.Window("w", new[] { "dept" }, new[] { "id ASC NULLS FIRST", "name NULLS LAST" }).Build(_compiler);
        woGoodNullsFirst.Sql.Should().Contain("NULLS FIRST").And.Contain("NULLS LAST");
    }

    [Fact]
    public void SqlBuilderCore_BoundaryValidationAndOperators_KillMutants()
    {
        // DynamicSortingExtensions & SqlNamingHelper ASCII boundaries (A, Z, a, z, 0, 9, _ vs @, [, `, {, /, :)
        Action badAliasEmpty = () => Sql.From<TestUser>("users").OrderByDynamic(".Name");
        badAliasEmpty.Should().Throw<ArgumentException>();

        Action validBounds = () => Sql.From<TestUser>("users").OrderByDynamic("AZaz09_.Name");
        validBounds.Should().NotThrow();

        foreach (var badAlias in new[] { "A@b", "A[b", "A`b", "A{b", "A/b", "A:b", "@bad", "[bad", "`bad", "{bad" })
        {
            Action a = () => Sql.From<TestUser>("users").OrderByDynamic($"{badAlias}.Name");
            a.Should().Throw<ArgumentException>();
        }

        SqlNamingHelper.ValidateIdentifier("AZ_az09", "col");

        // ParameterManager boundary, prefix-only, empty, invalid, GetParameters, ValuesEqual
        var pm = new ParameterManager(maxParameters: 2);
        pm.Add(10);
        pm.AddNamed("p_two", 20);
        pm.GetParameters().TryGetValue("p0", out var found).Should().BeTrue();
        found.Should().Be(10);
        pm.GetParameters().TryGetValue("missing", out _).Should().BeFalse();

        var pmArr = new ParameterManager();
        pmArr.AddNamed("arr", new[] { 1, 2 });
        pmArr.AddNamed("arr", new[] { 1, 2 });
        Action arrDiffElem = () => pmArr.AddNamed("arr", new[] { 1, 3 });
        arrDiffElem.Should().Throw<InvalidOperationException>().WithMessage("*Parameter collision*");
        Action arrDiffLen = () => pmArr.AddNamed("arr", new[] { 1 });
        arrDiffLen.Should().Throw<InvalidOperationException>().WithMessage("*Parameter collision*");
        Action arrDiffType = () => pmArr.AddNamed("arr", new long[] { 1, 2 });
        arrDiffType.Should().Throw<InvalidOperationException>().WithMessage("*Parameter collision*");

        Action maxAdd = () => pm.Add(30);
        maxAdd.Should().Throw<InvalidOperationException>().WithMessage("*Maximum number of parameters (2)*");

        Action maxNamed = () => pm.AddNamed("p_three", 30);
        maxNamed.Should().Throw<InvalidOperationException>().WithMessage("*Maximum number of parameters (2)*");

        Action emptyNamed = () => new ParameterManager().AddNamed("  ", 1);
        emptyNamed.Should().Throw<ArgumentException>().WithMessage("*cannot be null or whitespace*");

        Action prefixOnly = () => new ParameterManager().AddNamed("@", 1);
        prefixOnly.Should().Throw<ArgumentException>().WithMessage("*solely of prefix*");

        Action badNamed = () => new ParameterManager().AddNamed("@bad!", 1);
        badNamed.Should().Throw<ArgumentException>();

        // UpdateQuery & DiffUpdateExtensions
        Action emptyUpd = () => new UpdateQuery<TestUser>().Update(" ");
        emptyUpd.Should().Throw<ArgumentException>();

        var singlePk = new SinglePkOnlyEntity { Id = 42 };
        var singleSql = ((ISqlQuery)new UpdateQuery<SinglePkOnlyEntity>().Update("single_pk").Set(singlePk)).Build(_compiler);
        singleSql.Sql.Should().Contain("SET \"id\" =");

        var diffSingle = new UpdateQuery<SinglePkOnlyEntity>().Update("single_pk").ApplyDiff(new SinglePkOnlyEntity { Id = 1 }, new SinglePkOnlyEntity { Id = 2 }).Build(_compiler);
        diffSingle.Sql.Should().Contain("SET \"id\" =");

        var lowerNoMap = new LowercaseIdNoMapEntity { Id = 5, Name = "Bob" };
        var lowerSql = ((ISqlQuery)new UpdateQuery<LowercaseIdNoMapEntity>().Update("lower_no_map").Set(lowerNoMap)).Build(_compiler);
        lowerSql.Sql.Should().Contain("SET \"name\" =").And.NotContain("SET \"id\" =");

        var upperMap = new UppercaseIdMapEntity { Id = 5, Name = "Bob" };
        var upperSql = ((ISqlQuery)new UpdateQuery<UppercaseIdMapEntity>().Update("upper_map").Set(upperMap)).Build(_compiler);
        upperSql.Sql.Should().Contain("SET \"name\" =").And.NotContain("SET \"user_id\" =");

        // Window exact messages
        Action ntileZero = () => Window.Ntile<TestUser>(0);
        ntileZero.Should().Throw<ArgumentOutOfRangeException>().WithMessage("*Bucket count must be*");

        Action nthZero = () => Window.NthValue<TestUser, int>(u => u.Id, 0);
        nthZero.Should().Throw<ArgumentOutOfRangeException>().WithMessage("*nth position index must be*");
    }

    [Fact]
    public void SqlExpressionVisitor_AndSqlCompilerBase_KillVisitorAndPrecedenceMutants()
    {
        // null == null and null != null expressions built via Expression tree (prevents C# constant folding)
        var userParam = Expression.Parameter(typeof(TestUser), "u");
        var nullStr = Expression.Constant(null, typeof(string));
        var eqNullExpr = Expression.Lambda<Func<TestUser, bool>>(Expression.Equal(nullStr, nullStr), userParam);
        var neqNullExpr = Expression.Lambda<Func<TestUser, bool>>(Expression.NotEqual(nullStr, nullStr), userParam);

        var eqNull = Sql.From<TestUser>("users").Where(eqNullExpr).Build(_compiler);
        eqNull.Sql.Should().Contain("(1 = 1)");

        var neqNull = Sql.From<TestUser>("users").Where(neqNullExpr).Build(_compiler);
        neqNull.Sql.Should().Contain("(1 = 0)");

        // PgSql.ILike
        var pgLike = Sql.From<TestUser>("users").Where(u => PgSql.ILike(u.Name, "%a%")).Build(_compiler);
        pgLike.Sql.Should().Contain("ILIKE");

        // Static Enumerable.Contains with parameterized vs non-parameterized
        var ids = new[] { 1, 2, 3 };
        var staticContains = Sql.From<TestUser>("users").Where(u => Enumerable.Contains(ids, u.Id)).Build(_compiler);
        staticContains.Sql.Should().Contain("IN (");

        var listIds = new List<int> { 4, 5 };
        var instContains = Sql.From<TestUser>("users").Where(u => listIds.Contains(u.Id)).Build(_compiler);
        instContains.Sql.Should().Contain("IN (");

        // Binary with parameter on right only (1 == u.Id)
        var paramOnRight = Sql.From<TestUser>("users").Where(u => 1 + 2 == u.Id).Build(_compiler);
        paramOnRight.Sql.Should().Contain("@p0 = id");

        // EscapeIdentifier(StringBuilder, ReadOnlySpan<char>) with embedded quotes
        var sb = new StringBuilder();
        _compiler.EscapeIdentifier(sb, "col\"name".AsSpan());
        sb.ToString().Should().Be("\"col\"\"name\"");

        // Select("*") combined with explicit Select("id")
        var multiSelectWithStar = Sql.From<TestUser>("users").Select("*").Select("id").Build(_compiler);
        multiSelectWithStar.Sql.Should().Be("SELECT \"id\" FROM \"users\"");

        // ContainsTopLevelOr word-boundary checks (order_id / for_update should NOT wrap; OR / or should wrap when concurrency token present)
        var noWrapOrWord = new UpdateQuery<TestUser>().Update("users").Set(u => u.Name, "A").Where(new FormattableString[] { $"order_id = {1}" }[0]).WithConcurrencyToken(u => u.Age, 1, 2).Build(_compiler);
        noWrapOrWord.Sql.Should().NotContain("WHERE ((");

        var wrapLowerOr = new UpdateQuery<TestUser>().Update("users").Set(u => u.Name, "A").Where(FormattableStringFactory.Create("id = {0} or age = {1}", 1, 2)).WithConcurrencyToken(u => u.Age, 1, 2).Build(_compiler);
        wrapLowerOr.Sql.Should().Contain("WHERE ((");

        var noTokenOr = new UpdateQuery<TestUser>().Update("users").Set(u => u.Name, "A").Where(FormattableStringFactory.Create("id = {0} or age = {1}", 1, 2)).Build(_compiler);
        noTokenOr.Sql.Should().NotContain("WHERE ((");

        // Nullable.HasValue on parameter vs constant
        var hasValParam = Sql.From<TestUser>("users").Where(u => u.NullableAge.HasValue).Build(_compiler);
        hasValParam.Sql.Should().Contain("(nullable_age IS NOT NULL)");

        int? constNullable = 5;
        var hasValConst = Sql.From<TestUser>("users").Where(u => constNullable.HasValue).Build(_compiler);
        hasValConst.Sql.Should().NotContain("IS NOT NULL");

        // Static Enumerable.Contains with constant vs List.Contains with constant, plus ContainsParameter on MethodCallExpression Object/Arg
        var constStaticContains = Sql.From<TestUser>("users").Where(u => Enumerable.Contains(ids, 2)).Build(_compiler);
        constStaticContains.Sql.Should().Contain("IN (");

        var constListContains = Sql.From<TestUser>("users").Where(u => listIds.Contains(4)).Build(_compiler);
        constListContains.Sql.Should().Contain("IN (");

        Action mceWithParamObj = () => Sql.From<TestUser>("users").Where(u => u.Name!.Trim() == "a").Build(_compiler);
        mceWithParamObj.Should().Throw<NotSupportedException>().WithMessage("*NativeAOT*");

        var mceConstArg = Sql.From<TestUser>("users").Where(u => string.Concat("a", "b") == u.Name).Build(_compiler);
        mceConstArg.Sql.Should().Contain("@p0 = name");
    }
}

internal static class StrykerTestQueryExtensions
{
    public static SelectQuery<T> AddNodeForTest<T>(this SelectQuery<T> q, ISqlNode node) where T : class, new()
        => q with { Nodes = q.Nodes.Add(node) };

    public static InsertQuery<T> AddNodeForTest<T>(this InsertQuery<T> q, ISqlNode node) where T : class, new()
        => q with { Nodes = q.Nodes.Add(node) };
}
