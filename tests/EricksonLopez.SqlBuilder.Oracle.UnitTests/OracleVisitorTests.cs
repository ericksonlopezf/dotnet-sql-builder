// Copyright © Erickson Lopez. MIT License.
using System;
using AwesomeAssertions;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.Abstractions.Nodes;
using EricksonLopez.SqlBuilder.Oracle;
using Xunit;

namespace EricksonLopez.SqlBuilder.Oracle.UnitTests;

public class OracleVisitorTests
{
    [Fact]
    public void Visit_ReturningNode_EmptyColumns_ThrowsNotSupportedException()
    {
        var compiler = new OracleCompiler();
        var context = new CompilationContext(new ParameterManager());
        var visitor = (OracleVisitor)compiler.CreateVisitor(context);

        var node = new ReturningNode(Array.Empty<string>());

        var act = () => visitor.Visit(node);

        act.Should().Throw<NotSupportedException>()
            .WithMessage("Oracle RETURNING clause requires explicit column names. Use .Returning(\"col1\", \"col2\") instead of .Returning().");
    }

    [Fact]
    public void Visit_ReturningNode_WithColumns_AppendsCorrectSql()
    {
        var compiler = new OracleCompiler();
        var context = new CompilationContext(new ParameterManager());
        var visitor = (OracleVisitor)compiler.CreateVisitor(context);

        var node = new ReturningNode(new[] { "Id", "Name" });

        visitor.Visit(node);

        context.Sql.ToString().Should().Be("RETURNING \"ID\", \"NAME\" INTO :out_id, :out_name ");
        context.Parameters.GetParameters().Should().ContainKey("out_id").And.ContainKey("out_name");
    }

    [Fact]
    public void Visit_OnConflictNode_ThrowsNotSupportedException()
    {
        var compiler = new OracleCompiler();
        var context = new CompilationContext(new ParameterManager());
        var visitor = (OracleVisitor)compiler.CreateVisitor(context);

        var node = new OnConflictNode(Array.Empty<string>(), null, null, null);

        var act = () => visitor.Visit(node);

        act.Should().Throw<NotSupportedException>()
            .WithMessage("Oracle does not support ON CONFLICT syntax. Use Sql.Raw() with a MERGE INTO statement instead.");
    }

    [Fact]
    public void Visit_WindowFunctionNode_WithFilter_ThrowsNotSupportedException()
    {
        var compiler = new OracleCompiler();
        var context = new CompilationContext(new ParameterManager());
        var visitor = (OracleVisitor)compiler.CreateVisitor(context);

        var node = new WindowFunctionNode(
            "SUM", "Amount", null, null,
            Array.Empty<string>(), Array.Empty<string>(), Array.Empty<bool>(),
            "sum_val", FilterRaw: "Status = 'Active'");

        var act = () => visitor.Visit(node);

        act.Should().Throw<NotSupportedException>()
            .WithMessage("Oracle does not support the FILTER (WHERE ...) clause on window functions. Use conditional aggregation with CASE expressions or Sql.Raw() instead.");
    }

    private sealed class OracleVisUser : EricksonLopez.SqlBuilder.Annotations.ISqlEntity
    {
        public int Id { get; set; }
        public int OrgId { get; set; }
        public string GetTableName() => "users";
        public string[] GetColumnNames() => new[] { "id", "org_id" };
        public object?[] GetValues() => new object?[] { Id, OrgId };
        public string[] GetAllColumnNames() => GetColumnNames();
        public object?[] GetAllValues() => GetValues();
        public System.Collections.Generic.IReadOnlyDictionary<string, string> GetPropertyMap() => new System.Collections.Generic.Dictionary<string, string>
        {
            ["Id"] = "id",
            ["OrgId"] = "org_id"
        };
        public string[] GetIndexedColumns() => new[] { "id" };
    }

    [Fact]
    public void OracleCompiler_AllVisitorsAndCapabilities_CompileAndValidateCorrectly()
    {
        // Capabilities 12c+ vs 11g (OracleCompiler L26-37, L87)
        var c12 = new OracleCompiler(OracleDialectVersion.Oracle12cPlus);
        c12.SupportsCapability(ProviderCapability.None).Should().BeTrue();
        c12.SupportsCapability(ProviderCapability.Returning).Should().BeTrue();
        c12.SupportsCapability(ProviderCapability.Merge).Should().BeTrue();
        c12.SupportsCapability(ProviderCapability.Cte).Should().BeTrue();
        c12.SupportsCapability(ProviderCapability.WindowFunctions).Should().BeTrue();
        c12.SupportsCapability(ProviderCapability.Apply).Should().BeTrue();
        c12.SupportsCapability(ProviderCapability.Lateral).Should().BeFalse();

        var c11 = new OracleCompiler(OracleDialectVersion.Oracle11g);
        c12.SupportsCapability(ProviderCapability.Apply).Should().BeTrue();
        c11.SupportsCapability(ProviderCapability.Apply).Should().BeFalse();
        c11.SupportsCapability(ProviderCapability.Returning).Should().BeTrue();
        c11.SupportsCapability(ProviderCapability.Merge).Should().BeTrue();

        // Recursive CTE omits RECURSIVE keyword in Oracle
        var anchor = Sql.From<OracleVisUser>("orgs").Select("id");
        var cteRes = ((IAstQuery)Sql.From<OracleVisUser>("o").RecursiveCTE("o", anchor).Select("id")).Build(c12);
        cteRes.Sql.Should().StartWith("WITH \"O\" AS (");
        cteRes.Sql.Should().NotContain("RECURSIVE");

        // FromNode with alias + SubqueryFromNode (OracleVisitor L22-35)
        var sub = Sql.From<OracleVisUser>("users").Select("id");
        var fromAlias = ((IAstQuery)new SelectQuery<OracleVisUser>().AddNode(new FromNode("users", "u")).Select("id")).Build(c12);
        fromAlias.Sql.Should().Contain("FROM \"USERS\" \"U\"");

        var fromSub = ((IAstQuery)new SelectQuery<OracleVisUser>().From(sub, "su").Select("id")).Build(c12);
        fromSub.Sql.Should().Contain("FROM (SELECT \"ID\" FROM \"USERS\") \"SU\"");

        // JoinNode all JoinTypes + RawCondition + ExpressionCondition + Alias (OracleVisitor L38-69)
        var ctx = new CompilationContext(new ParameterManager());
        var v = (OracleVisitor)c12.CreateVisitor(ctx);
        System.Linq.Expressions.Expression<Func<OracleVisUser, bool>> onExpr = u => u.Id == u.OrgId;
        v.Visit(new JoinNode(JoinType.Inner, "t1", "a1", "a1.id = u.id", null));
        v.Visit(new JoinNode(JoinType.Left, "t2", "", "", onExpr));
        v.Visit(new JoinNode(JoinType.Right, "t3", null, null, null));
        v.Visit(new JoinNode(JoinType.Cross, "t4", null, null, null));
        v.Visit(new JoinNode(JoinType.Full, "t5", null, null, null));
        v.Visit(new JoinNode(JoinType.CrossApply, "t6", null, null, null));
        v.Visit(new JoinNode(JoinType.OuterApply, "t7", null, null, null));
        var joinSql = ctx.Sql.ToString();
        joinSql.Should().Contain("INNER JOIN \"T1\" \"A1\" ON a1.id = u.id ");
        joinSql.Should().Contain("LEFT JOIN \"T2\" ON (id = org_id) RIGHT JOIN");
        joinSql.Should().Contain("RIGHT JOIN \"T3\" ");
        joinSql.Should().Contain("CROSS JOIN \"T4\" ");
        joinSql.Should().Contain("FULL JOIN \"T5\" ");
        joinSql.Should().Contain("CROSS APPLY JOIN \"T6\" ");
        joinSql.Should().Contain("OUTER APPLY JOIN \"T7\" ");

        // SubqueryJoinNode: CrossApply, OuterApply, IsLateral, Inner/Left/Right/Cross/Full + OnCondition + ExpressionCondition (OracleVisitor L72-123)
        var sjCtx = new CompilationContext(new ParameterManager());
        var sjV = (OracleVisitor)c12.CreateVisitor(sjCtx);
        sjV.Visit(new SubqueryJoinNode(JoinType.CrossApply, sub, "ca", null, false, null));
        sjV.Visit(new SubqueryJoinNode(JoinType.OuterApply, sub, "oa", null, false, null));
        sjV.Visit(new SubqueryJoinNode(JoinType.Inner, sub, "lat_i", "1=1", true, null));
        sjV.Visit(new SubqueryJoinNode(JoinType.Left, sub, "lat_l", null, true, onExpr));
        sjV.Visit(new SubqueryJoinNode(JoinType.Right, sub, "lat_r", null, true, null));
        sjV.Visit(new SubqueryJoinNode(JoinType.Cross, sub, "lat_c", null, true, null));
        sjV.Visit(new SubqueryJoinNode(JoinType.Full, sub, "lat_f", null, true, null));
        sjV.Visit(new SubqueryJoinNode(JoinType.Inner, sub, "std_i", "1=1", false, null));
        sjV.Visit(new SubqueryJoinNode(JoinType.Left, sub, "std_l", null, false, null));
        sjV.Visit(new SubqueryJoinNode(JoinType.Right, sub, "std_r", null, false, null));
        sjV.Visit(new SubqueryJoinNode(JoinType.Cross, sub, "std_c", null, false, null));
        sjV.Visit(new SubqueryJoinNode(JoinType.Full, sub, "std_f", null, false, null));
        var sjSql = sjCtx.Sql.ToString();
        sjSql.Should().Contain("CROSS APPLY (SELECT \"ID\" FROM \"USERS\") \"CA\" ");
        sjSql.Should().Contain("OUTER APPLY (SELECT \"ID\" FROM \"USERS\") \"OA\" ");
        sjSql.Should().Contain("INNER JOIN LATERAL (SELECT \"ID\" FROM \"USERS\") \"LAT_I\" ON 1=1 ");
        sjSql.Should().Contain("LEFT JOIN LATERAL (SELECT \"ID\" FROM \"USERS\") \"LAT_L\" ON (id = org_id) ");
        sjSql.Should().Contain("RIGHT JOIN LATERAL (SELECT \"ID\" FROM \"USERS\") \"LAT_R\" ");
        sjSql.Should().Contain("CROSS JOIN LATERAL (SELECT \"ID\" FROM \"USERS\") \"LAT_C\" ");
        sjSql.Should().Contain("FULL JOIN LATERAL (SELECT \"ID\" FROM \"USERS\") \"LAT_F\" ");
        sjSql.Should().Contain("INNER JOIN (SELECT \"ID\" FROM \"USERS\") \"STD_I\" ON 1=1 ");
        sjSql.Should().Contain("LEFT JOIN (SELECT \"ID\" FROM \"USERS\") \"STD_L\" ");
        sjSql.Should().Contain("RIGHT JOIN (SELECT \"ID\" FROM \"USERS\") \"STD_R\" ");
        sjSql.Should().Contain("CROSS JOIN (SELECT \"ID\" FROM \"USERS\") \"STD_C\" ");
        sjSql.Should().Contain("FULL JOIN (SELECT \"ID\" FROM \"USERS\") \"STD_F\" ");

        // WindowFunctionNode without Filter succeeds
        var wCtx = new CompilationContext(new ParameterManager());
        var wV = (OracleVisitor)c12.CreateVisitor(wCtx);
        wV.Visit(new WindowFunctionNode("SUM", "Amount", null, null, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<bool>(), "sum_val"));
        wCtx.Sql.ToString().Should().Contain("SUM(");

        // CompileUpdate / CompileDelete unsupported FROM/JOIN + CTE + Concurrency OrWhere (OracleCompiler L219-294)
        Action updFrom = () => ((IAstQuery)new UpdateQuery<OracleVisUser>().Update("users").AddNode(new FromNode("other")).AddNode(new SetNode("name", "a"))).Build(c12);
        updFrom.Should().Throw<NotSupportedException>().WithMessage("*FROM or JOIN*");
        Action updJoin = () => ((IAstQuery)new UpdateQuery<OracleVisUser>().Update("users").AddNode(new JoinNode(JoinType.Inner, "other", null, "other.id = users.id", null)).AddNode(new SetNode("name", "a"))).Build(c12);
        updJoin.Should().Throw<NotSupportedException>().WithMessage("*FROM or JOIN*");

        Action delFrom = () => ((IAstQuery)((DeleteQuery<OracleVisUser>)new DeleteQuery<OracleVisUser>().Delete("users")).AddNode(new FromNode("other"))).Build(c12);
        delFrom.Should().Throw<NotSupportedException>().WithMessage("*USING/FROM or JOIN*");
        Action delJoin = () => ((IAstQuery)((DeleteQuery<OracleVisUser>)new DeleteQuery<OracleVisUser>().Delete("users")).AddNode(new JoinNode(JoinType.Inner, "other", null, "other.id = users.id", null))).Build(c12);
        delJoin.Should().Throw<NotSupportedException>().WithMessage("*USING/FROM or JOIN*");

        var updCteConc = ((IAstQuery)new UpdateQuery<OracleVisUser>().Update("users")
            .AddNode(new CteNode("c", anchor))
            .AddNode(new SetNode("org_id", 5))
            .AddNode(new RawWhereNode("id = 1", null, true))
            .AddNode(new RawWhereNode("id = 2", null, true))
            .AddNode(new ConcurrencyTokenNode("org_id", 1, 2, false))).Build(c12);
        updCteConc.Sql.Should().StartWith("WITH \"C\" AS (");
        updCteConc.Sql.Should().Contain("WHERE (");

        var updOrNoToken = ((IAstQuery)new UpdateQuery<OracleVisUser>().Update("users")
            .AddNode(new SetNode("org_id", 5))
            .AddNode(new RawWhereNode("id = 1", null, false))
            .AddNode(new RawWhereNode("id = 2", null, true))).Build(c12);
        updOrNoToken.Sql.Should().NotContain("WHERE (");

        var delCte = ((IAstQuery)((DeleteQuery<OracleVisUser>)new DeleteQuery<OracleVisUser>().Delete("users")).AddNode(new CteNode("c", anchor)).AddNode(new RawWhereNode("id = 1", null, false))).Build(c12);
        delCte.Sql.Should().StartWith("WITH \"C\" AS (");
    }
}


