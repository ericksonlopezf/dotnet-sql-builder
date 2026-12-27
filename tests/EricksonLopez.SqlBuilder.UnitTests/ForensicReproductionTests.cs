// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using AwesomeAssertions;
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.Abstractions.Exceptions;
using EricksonLopez.SqlBuilder.Abstractions.Nodes;
using EricksonLopez.SqlBuilder.Annotations;
using EricksonLopez.SqlBuilder.PostgreSql;
using EricksonLopez.SqlBuilder.SqlServer;
using EricksonLopez.SqlBuilder.Testing;
using Xunit;

namespace EricksonLopez.SqlBuilder.UnitTests;

public class EntityWithReservedKeywords : ISqlEntity
{
    public int Order { get; set; }
    public string User { get; set; } = string.Empty;
    public string Group { get; set; } = string.Empty;
    public int Limit { get; set; }
    public string Offset { get; set; } = string.Empty;

    public string GetTableName() => "order_table";
    public string[] GetColumnNames() => new[] { "order", "user", "group", "limit", "offset" };
    public object?[] GetValues() => new object?[] { Order, User, Group, Limit, Offset };
    public string[] GetAllColumnNames() => GetColumnNames();
    public object?[] GetAllValues() => GetValues();
    public IReadOnlyDictionary<string, string> GetPropertyMap() => new Dictionary<string, string>
    {
        { "Order", "order" },
        { "User", "user" },
        { "Group", "group" },
        { "Limit", "limit" },
        { "Offset", "offset" }
    };
    public string[] GetIndexedColumns() => Array.Empty<string>();
}

public class ForensicReproductionTests
{
    private static readonly PostgreSqlCompiler PgCompiler = new();
    private static readonly SqlServerCompiler MsCompiler = new();

    [Fact]
    public void BUG_01_WindowFunction_WhenSelected_ShouldEmitSelectKeyword()
    {
        // Bug: If a query selects only a window function, the compiler omits "SELECT "
        var query = Sql.From<DummyEntity>()
            .Select(Window.RowNumber<DummyEntity>().OrderBy(e => e.Id).As("rn"));

        var result = PgCompiler.Compile(query);

        // FORENSIC EVIDENCE: Does it start with SELECT?
        // Observed behavior before fix: "ROW_NUMBER() OVER(ORDER BY \"id\" ASC) AS \"rn\" FROM \"dummy_entity\"" (Missing SELECT keyword!)
        result.Sql.TrimStart().Should().StartWith("SELECT ");
    }

    [Fact]
    public void BUG_02_WindowFunction_CombinedWithColumns_ShouldNotDropColumns()
    {
        // Bug: selectNodes[selectNodes.Count - 1] drops previous column projections
        var query = Sql.From<DummyEntity>()
            .Select("id", "name")
            .Select(Window.RowNumber<DummyEntity>().OrderBy(e => e.Id).As("rn"));

        var result = PgCompiler.Compile(query);

        // FORENSIC EVIDENCE: id and name must be present in the SELECT projection
        result.Sql.Should().Contain("\"id\"");
        result.Sql.Should().Contain("\"name\"");
        result.Sql.Should().Contain("ROW_NUMBER()");
    }

    [Fact]
    public void BUG_03_MultipleSelectCalls_ShouldNotSilentlyDropEarlierColumns()
    {
        // Bug: Chaining .Select("id").Select("name") drops "id"
        var query = Sql.From<DummyEntity>()
            .Select("id")
            .Select("name");

        var result = PgCompiler.Compile(query);

        // FORENSIC EVIDENCE: Both id and name should be selected
        result.Sql.Should().Contain("\"id\"");
        result.Sql.Should().Contain("\"name\"");
    }

    [Fact]
    public void BUG_04_ExpressionSelect_WithReservedKeywords_ShouldBeEscapedInPostgreSql()
    {
        // Bug: ExpressionSelectNode does not escape column names: string.Join(", ", cols) without Escape(col)
        var query = Sql.From<EntityWithReservedKeywords>()
            .Select(x => new { x.Order, x.User });

        var result = PgCompiler.Compile(query);

        // In PostgreSQL, "order" and "user" are keywords and must be quoted as "order", "user"
        result.Sql.Should().Contain("\"order\"");
        result.Sql.Should().Contain("\"user\"");
    }

    [Fact]
    public void BUG_05_ExpressionWhere_WithReservedKeywords_ShouldBeEscapedInPostgreSql()
    {
        // Bug: SqlCompilerVisitor passes null escapeFunc to SqlExpressionVisitor, emitting unquoted member names
        var query = Sql.From<EntityWithReservedKeywords>()
            .Where(x => x.Order > 10 && x.User == "admin");

        var result = PgCompiler.Compile(query);

        // In PostgreSQL, WHERE ("order" > @p0) AND ("user" = @p1)
        result.Sql.Should().Contain("\"order\"");
        result.Sql.Should().Contain("\"user\"");
    }

    [Fact]
    public void REDTEAM_01_PostgreSql_CopyNode_FormatInjection_ShouldBeSanitized()
    {
        // Bug: copyNode.Format is appended directly: WITH (FORMAT {copyNode.Format})
        var maliciousFormat = "CSV); DROP TABLE dummy; --";
        var copyNode = new CopyNode("dummy", new[] { "id" }, "STDIN", maliciousFormat);
        var astQuery = Sql.From<DummyEntity>().AddNode(copyNode);

        // FORENSIC VERIFICATION: Must reject malicious format with ArgumentException
        Action act = () => PgCompiler.Compile(astQuery);
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void AUDIT_DX_SqlEntityCache_ExceptionMessage_RefersToNonExistentMethod()
    {
        // SqlEntityCache<T> exception message tells users:
        // "To use unannotated POCOs, use Sql.From<T>(\"tableName\")."
        // But Sql.From<T>(string) doesn't exist on Sql!
        var exception = Assert.Throws<TypeInitializationException>(() =>
        {
            var _ = Sql.From<UnannotatedPocoClass>();
        });

        exception.InnerException.Should().NotBeNull();
        exception.InnerException!.Message.Should().Contain("Sql.From<T>");
    }

    [Fact]
    public void AUDIT_ROB_04_LimitOffsetNode_NegativeLimitOrOffset_ThrowsArgumentOutOfRangeException()
    {
        Action negativeLimit = () => new LimitOffsetNode(-1, 0);
        negativeLimit.Should().Throw<ArgumentOutOfRangeException>();

        Action negativeOffset = () => new LimitOffsetNode(10, -5);
        negativeOffset.Should().Throw<ArgumentOutOfRangeException>();

        var valid = new LimitOffsetNode(10, 20);
        valid.Limit.Should().Be(10);
        valid.Offset.Should().Be(20);

        var (l, o) = valid;
        l.Should().Be(10);
        o.Should().Be(20);
    }

    [Fact]
    public void AUDIT_ERR_01_DomainExceptionHierarchy_ShouldBePolymorphicallyCatchable()
    {
        var syntaxEx = new SqlSyntaxException("Invalid syntax token");
        var safetyEx = new SqlSafetyException("Unconstrained operation blocked");
        var valEx = new SqlValidationException("Validation error");

        syntaxEx.Should().BeAssignableTo<SqlBuilderException>();
        safetyEx.Should().BeAssignableTo<SqlBuilderException>();
        valEx.Should().BeAssignableTo<SqlBuilderException>();

        syntaxEx.Message.Should().Be("Invalid syntax token");
        safetyEx.Message.Should().Be("Unconstrained operation blocked");
        valEx.Message.Should().Be("Validation error");
    }

    [Fact]
    public void AUDIT_SEC_05_DeleteQuery_WhereAll_ExplicitIntent_GeneratesValidDelete()
    {
        var delete = Sql.Delete<DummyEntity>().WhereAll();
        var sql = PgCompiler.Compile((IAstQuery)delete).Sql;
        sql.Should().Be("DELETE FROM \"dummy_entity\"");
    }

    [Fact]
    public void AUDIT_SEC_05_UpdateQuery_WhereAll_ExplicitIntent_GeneratesValidUpdate()
    {
        var update = Sql.Update<DummyEntity>()
            .Set(x => x.Id, 42)
            .WhereAll();
        var sql = PgCompiler.Compile((IAstQuery)update).Sql;
        sql.Should().Be("UPDATE \"dummy_entity\" SET \"id\" = @p0");
    }

    [Fact]
    public void SQL_SEM_001_UpdateQuery_CompoundOrWhere_WithConcurrencyToken_ParenthesizesOrClauseAcrossAllDialects()
    {
        var update = Sql.Update<EntityWithReservedKeywords>()
            .Set(x => x.User, "shipped")
            .Where(x => x.Order == 10)
            .Or(x => x.Order == 20)
            .WithConcurrencyToken(x => x.Limit, 3);

        var pgResult = PgCompiler.Compile((IAstQuery)update);
        pgResult.Sql.Should().Contain("WHERE ((\"order\" = @p1) OR (\"order\" = @p2)) AND \"limit\" = @p3");

        var sqlServerCompiler = new EricksonLopez.SqlBuilder.SqlServer.SqlServerCompiler();
        var ssResult = sqlServerCompiler.Compile((IAstQuery)update);
        ssResult.Sql.Should().Contain("WHERE ((\"order\" = @p1) OR (\"order\" = @p2)) AND [limit] = @p3");

        var mySqlCompiler = new EricksonLopez.SqlBuilder.MySql.MySqlCompiler();
        var myResult = mySqlCompiler.Compile((IAstQuery)update);
        myResult.Sql.Should().Contain("WHERE ((\"order\" = @p1) OR (\"order\" = @p2)) AND `limit` = @p3");

        var oracleCompiler = new EricksonLopez.SqlBuilder.Oracle.OracleCompiler();
        var oraResult = oracleCompiler.Compile((IAstQuery)update);
        oraResult.Sql.Should().Contain("WHERE ((\"order\" = :p1) OR (\"order\" = :p2)) AND \"LIMIT\" = :p3");
    }

    [Fact]
    public void SQL_SEM_001_SelectQuery_CompoundOrWhere_WithSeekAfterAndSeekBefore_ParenthesizesOrClause()
    {
        var query = Sql.From<EntityWithReservedKeywords>()
            .Where(x => x.Group == "A")
            .Or(x => x.Group == "B")
            .SeekAfter(new CursorKey("order", 100, IsDescending: false));

        var result = PgCompiler.Compile(query);
        result.Sql.Should().Be("SELECT * FROM \"order_table\" WHERE ((\"group\" = @p0) OR (\"group\" = @p1)) AND (\"order\" > @p2)");
        result.Parameters["p0"].Should().Be("A");
        result.Parameters["p1"].Should().Be("B");
        result.Parameters["p2"].Should().Be(100);
    }

    [Fact]
    public void SQL_SEM_002_Window_NthValue_CompilesValidSqlWithEscapedColumnAndUnquotedIndex()
    {
        var query = Sql.From<EntityWithReservedKeywords>()
            .Select(
                Window.NthValue<EntityWithReservedKeywords, int>(x => x.Order, 3)
                      .PartitionBy(x => x.Group)
                      .OrderBy(x => x.Order)
                      .As("third_order"));

        var result = PgCompiler.Compile(query);
        result.Sql.Should().Be("SELECT NTH_VALUE(\"order\", 3) OVER (PARTITION BY \"group\" ORDER BY \"order\") AS \"third_order\" FROM \"order_table\"");
    }

    [Fact]
    public void SQL_SEM_003_BooleanPrecedence_DeepCombinations_PreserveExactSqlSemantics()
    {
        // 1. A AND B OR C -> ((A AND B) OR C)
        var q1 = PgCompiler.Compile(Sql.From<EntityWithReservedKeywords>().Where(x => (x.Order == 1 && x.User == "a") || x.Group == "g"));
        q1.Sql.Should().Contain("WHERE (((\"order\" = @p0) AND (\"user\" = @p1)) OR (\"group\" = @p2))");

        // 2. A OR B AND C -> (A OR (B AND C))
        var q2 = PgCompiler.Compile(Sql.From<EntityWithReservedKeywords>().Where(x => x.Order == 1 || (x.User == "a" && x.Group == "g")));
        q2.Sql.Should().Contain("WHERE ((\"order\" = @p0) OR ((\"user\" = @p1) AND (\"group\" = @p2)))");

        // 3. NOT (A OR B)
        var q3 = PgCompiler.Compile(Sql.From<EntityWithReservedKeywords>().Where(x => !(x.Order == 1 || x.Order == 2)));
        q3.Sql.Should().Contain("WHERE NOT (((\"order\" = @p0) OR (\"order\" = @p1)))");

        // 4. NOT (A AND B)
        var q4 = PgCompiler.Compile(Sql.From<EntityWithReservedKeywords>().Where(x => !(x.Order == 1 && x.Order == 2)));
        q4.Sql.Should().Contain("WHERE NOT (((\"order\" = @p0) AND (\"order\" = @p1)))");

        // 5. (A OR B) AND (C OR D)
        var q5 = PgCompiler.Compile(Sql.From<EntityWithReservedKeywords>().Where(x => (x.Order == 1 || x.Order == 2) && (x.Group == "X" || x.Group == "Y")));
        q5.Sql.Should().Contain("WHERE (((\"order\" = @p0) OR (\"order\" = @p1)) AND ((\"group\" = @p2) OR (\"group\" = @p3)))");

        // 6. (A AND (B OR C)) OR D
        var q6 = PgCompiler.Compile(Sql.From<EntityWithReservedKeywords>().Where(x => (x.Order == 1 && (x.User == "a" || x.User == "b")) || x.Offset == "z"));
        q6.Sql.Should().Contain("WHERE (((\"order\" = @p0) AND ((\"user\" = @p1) OR (\"user\" = @p2))) OR (\"offset\" = @p3))");
    }

    [Theory]
    [InlineData("id; DROP TABLE users; --")]
    [InlineData("id\" OR 1=1 --")]
    [InlineData("id' OR '1'='1")]
    [InlineData("id/*comment*/")]
    [InlineData("")]
    [InlineData("   ")]
    public void SQL_SEC_003_PostgreSqlExtensions_AdversarialIdentifiers_ThrowArgumentException(string maliciousIdentifier)
    {
        var baseQuery = Sql.From<DummyEntity>();

        Action actILike = () => baseQuery.WhereILike(maliciousIdentifier, "%test%");
        actILike.Should().Throw<ArgumentException>();

        Action actJsonbContains = () => baseQuery.WhereJsonbContains(maliciousIdentifier, "{}");
        actJsonbContains.Should().Throw<ArgumentException>();

        Action actJsonbExists = () => baseQuery.WhereJsonbExists(maliciousIdentifier, "key");
        actJsonbExists.Should().Throw<ArgumentException>();

        Action actAny = () => baseQuery.WhereAny(maliciousIdentifier, new[] { 1, 2 });
        actAny.Should().Throw<ArgumentException>();

        Action actAll = () => baseQuery.WhereAll(maliciousIdentifier, new[] { 1, 2 });
        actAll.Should().Throw<ArgumentException>();

        Action actArrContains = () => baseQuery.WhereArrayContains(maliciousIdentifier, new[] { 1 });
        actArrContains.Should().Throw<ArgumentException>();

        Action actArrOverlaps = () => baseQuery.WhereArrayOverlaps(maliciousIdentifier, new[] { 1 });
        actArrOverlaps.Should().Throw<ArgumentException>();

        Action actJsonPath = () => baseQuery.WhereJsonPath(maliciousIdentifier, "$.a");
        actJsonPath.Should().Throw<ArgumentException>();

        Action actJoinLateral = () => baseQuery.JoinLateral(Sql.From<DummyEntity>(), maliciousIdentifier);
        actJoinLateral.Should().Throw<ArgumentException>();

        Action actFromUnnest = () => baseQuery.FromUnnest(maliciousIdentifier, new object[] { new[] { 1, 2 } });
        actFromUnnest.Should().Throw<ArgumentException>();

        Action actSelectFilter = () => baseQuery.SelectFilter($"COUNT(*)", $"1 = 1", maliciousIdentifier);
        actSelectFilter.Should().Throw<ArgumentException>();

        Action actCompositeCol = () => baseQuery.WhereComposite(maliciousIdentifier, "valid_type", 1, 2);
        actCompositeCol.Should().Throw<ArgumentException>();

        Action actCompositeType = () => baseQuery.WhereComposite("valid_col", maliciousIdentifier, 1, 2);
        actCompositeType.Should().Throw<ArgumentException>();

        Action actEnumCol = () => baseQuery.WherePgEnum(maliciousIdentifier, "valid_enum", "Active");
        actEnumCol.Should().Throw<ArgumentException>();

        Action actEnumType = () => baseQuery.WherePgEnum("valid_col", maliciousIdentifier, "Active");
        actEnumType.Should().Throw<ArgumentException>();

        Action actDistinctOn = () => baseQuery.DistinctOn(maliciousIdentifier);
        actDistinctOn.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void SQL_ROB_001_Window_NtileAndNthValue_NonPositiveArguments_ThrowArgumentOutOfRangeException(int invalidValue)
    {
        Action actNtile = () => Window.Ntile<DummyEntity>(invalidValue);
        actNtile.Should().Throw<ArgumentOutOfRangeException>();

        Action actNthValue = () => Window.NthValue<DummyEntity, int>(x => x.Id, invalidValue);
        actNthValue.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Theory]
    [InlineData("id; DROP TABLE users; --")]
    [InlineData("id\" AS x")]
    [InlineData("")]
    [InlineData("   ")]
    public void SQL_ROB_002_WindowBuilder_AdversarialColumnAndAliasStrings_ThrowArgumentException(string maliciousIdentifier)
    {
        Action actPartition = () => Window.RowNumber<DummyEntity>().PartitionBy(maliciousIdentifier);
        actPartition.Should().Throw<ArgumentException>();

        Action actOrder = () => Window.RowNumber<DummyEntity>().OrderBy(maliciousIdentifier);
        actOrder.Should().Throw<ArgumentException>();

        Action actOrderDesc = () => Window.RowNumber<DummyEntity>().OrderByDescending(maliciousIdentifier);
        actOrderDesc.Should().Throw<ArgumentException>();

        Action actAlias = () => Window.RowNumber<DummyEntity>().As(maliciousIdentifier);
        actAlias.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void SQL_PARAM_001_NestedSubqueriesAndCtes_MaintainStrictSequentialParameterOrderingWithoutCollision()
    {
        var cteSub = Sql.From<EntityWithReservedKeywords>().Where(x => x.Order > 10);
        var existsSub = Sql.From<EntityWithReservedKeywords>().Where(x => x.Group == "VIP");
        var unionSub = Sql.From<EntityWithReservedKeywords>().Where(x => x.Offset == "priority");

        var mainQuery = Sql.From<EntityWithReservedKeywords>()
            .CTE("cte_filtered", cteSub)
            .Where(x => x.User == "active")
            .WhereExists(existsSub)
            .UnionAll(unionSub);

        var result = PgCompiler.Compile(mainQuery);
        result.Parameters.Should().HaveCount(4);
        result.Parameters["p0"].Should().Be(10);
        result.Parameters["p1"].Should().Be("active");
        result.Parameters["p2"].Should().Be("VIP");
        result.Parameters["p3"].Should().Be("priority");
        result.Sql.Should().Contain("@p0").And.Contain("@p1").And.Contain("@p2").And.Contain("@p3");
    }

    private class UnannotatedPocoClass
    {
        public int Id { get; set; }
    }
}

