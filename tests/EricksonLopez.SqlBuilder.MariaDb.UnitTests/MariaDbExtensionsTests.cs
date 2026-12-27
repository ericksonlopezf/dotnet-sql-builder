// Copyright © Erickson Lopez. MIT License.
using System;
using System.Linq;
using AwesomeAssertions;
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Abstractions.Nodes;
using Xunit;

namespace EricksonLopez.SqlBuilder.MariaDb.Tests;

public class MariaDbExtensionsTests
{
    private readonly MariaDbCompiler _compiler = new();

    [Fact]
    public void WhereJsonExtract_ValidInput_GeneratesCorrectSql()
    {
        var builder = Sql.From<DummyEntity>();
        var result = builder.WhereJsonExtract("data", "$.name", "test");
        var query = (EricksonLopez.SqlBuilder.Abstractions.IAstQuery)result;
        var compiled = query.Build(_compiler);

        compiled.Sql.Trim().Should().Be("SELECT * FROM `dummy_entity` WHERE JSON_EXTRACT(`data`, '$.name') = @p0");
        compiled.Parameters["p0"].Should().Be("test");
    }

    [Fact]
    public void SelectJsonArrayAgg_ValidInput_GeneratesCorrectSql()
    {
        var builder = Sql.From<DummyEntity>();
        var result = builder.SelectJsonArrayAgg("id", "ids");
        var query = (EricksonLopez.SqlBuilder.Abstractions.IAstQuery)result;
        var compiled = query.Build(_compiler);

        compiled.Sql.Trim().Should().Be("SELECT JSON_ARRAYAGG(`id`) AS `ids` FROM `dummy_entity`");
    }

    [Fact]
    public void SelectJsonObjectAgg_ValidInput_GeneratesCorrectSql()
    {
        var builder = Sql.From<DummyEntity>();
        var result = builder.SelectJsonObjectAgg("id", "name", "obj");
        var query = (EricksonLopez.SqlBuilder.Abstractions.IAstQuery)result;
        var compiled = query.Build(_compiler);

        compiled.Sql.Trim().Should().Be("SELECT JSON_OBJECTAGG(`id`, `name`) AS `obj` FROM `dummy_entity`");
    }

    [Fact]
    public void WhereFullText_ValidInput_GeneratesCorrectSql()
    {
        var builder = Sql.From<DummyEntity>();
        var result = builder.WhereFullText("keyword", "name", "bio");
        var query = (EricksonLopez.SqlBuilder.Abstractions.IAstQuery)result;
        var compiled = query.Build(_compiler);

        compiled.Sql.Trim().Should().Be("SELECT * FROM `dummy_entity` WHERE MATCH(`name`, `bio`) AGAINST (@p0 IN BOOLEAN MODE)");
        compiled.Parameters["p0"].Should().Be("keyword");
    }

    [Fact]
    public void BuildOnDuplicateKeyUpdate_ValidInput_ReturnsCorrectString()
    {
        var result = MariaDbExtensions.BuildOnDuplicateKeyUpdate("id", "name");

        result.Should().Be("`id` = VALUES(`id`), `name` = VALUES(`name`)");
    }

    [Fact]
    public void BuildOnDuplicateKeyUpdate_SingleColumn_ReturnsCorrectString()
    {
        var result = MariaDbExtensions.BuildOnDuplicateKeyUpdate("email");

        result.Should().Be("`email` = VALUES(`email`)");
    }

    [Fact]
    public void Page_ValidInput_CalculatesCorrectLimitOffset()
    {
        var builder = Sql.From<DummyEntity>().Page(2, 10);
        var query = (EricksonLopez.SqlBuilder.Abstractions.IAstQuery)builder;
        var compiled = query.Build(_compiler);

        compiled.Sql.Trim().Should().Contain("LIMIT 10 OFFSET 10");
    }

    [Fact]
    public void Page_FirstPage_HasZeroOffset()
    {
        var builder = Sql.From<DummyEntity>().Page(1, 25);
        var query = (EricksonLopez.SqlBuilder.Abstractions.IAstQuery)builder;
        var compiled = query.Build(_compiler);

        compiled.Sql.Trim().Should().Contain("LIMIT 25");
        compiled.Sql.Should().Contain("OFFSET 0");
    }

    [Fact]
    public void Page_PageSizeZero_FallsBackToDefault()
    {
        var builder = Sql.From<DummyEntity>().Page(2, 0);
        var query = (EricksonLopez.SqlBuilder.Abstractions.IAstQuery)builder;
        var compiled = query.Build(_compiler);

        // Default page size is 10
        compiled.Sql.Trim().Should().Contain("LIMIT 10");
    }

    [Fact]
    public void Page_PageNumberZero_FallsBackToPageOne()
    {
        var builder = Sql.From<DummyEntity>().Page(0, 10);
        var query = (EricksonLopez.SqlBuilder.Abstractions.IAstQuery)builder;
        var compiled = query.Build(_compiler);

        // Page 1 → OFFSET 0
        compiled.Sql.Trim().Should().Contain("OFFSET 0");
    }

    [Fact]
    public void MariaDbExtensions_MultipartAndValidationGuards_EnforceStrictConfinement()
    {
        var builder = Sql.From<DummyEntity>();

        var qualified = ((EricksonLopez.SqlBuilder.Abstractions.IAstQuery)builder.WhereJsonExtract("t.data", "$.items[0].*", "ok")).Build(_compiler);
        qualified.Sql.Should().Contain("JSON_EXTRACT(`t`.`data`, '$.items[0].*') = @p0");

        Action nullQuery1 = () => ((SelectQuery<DummyEntity>)null!).WhereJsonExtract("data", "$.a", 1);
        nullQuery1.Should().Throw<ArgumentNullException>();

        Action nullQuery2 = () => ((SelectQuery<DummyEntity>)null!).SelectJsonArrayAgg("id", "ids");
        nullQuery2.Should().Throw<ArgumentNullException>();

        Action nullQuery3 = () => ((SelectQuery<DummyEntity>)null!).SelectJsonObjectAgg("id", "name", "obj");
        nullQuery3.Should().Throw<ArgumentNullException>();

        Action nullQuery4 = () => ((SelectQuery<DummyEntity>)null!).WhereFullText("kw", "name");
        nullQuery4.Should().Throw<ArgumentNullException>();

        Action nullCols = () => builder.WhereFullText("kw", null!);
        nullCols.Should().Throw<ArgumentNullException>();

        Action emptyCols = () => builder.WhereFullText("kw", Array.Empty<string>());
        emptyCols.Should().Throw<ArgumentException>();

        Action nullDupCols = () => MariaDbExtensions.BuildOnDuplicateKeyUpdate(null!);
        nullDupCols.Should().Throw<ArgumentNullException>();

        Action emptyDupCols = () => MariaDbExtensions.BuildOnDuplicateKeyUpdate(Array.Empty<string>());
        emptyDupCols.Should().Throw<ArgumentException>();

        Action dottedAlias = () => builder.SelectJsonArrayAgg("id", "a.b");
        dottedAlias.Should().Throw<ArgumentException>();

        Action emptyId = () => builder.WhereJsonExtract("   ", "$.a", 1);
        emptyId.Should().Throw<ArgumentException>();

        Action badJsonPath = () => builder.WhereJsonExtract("data", "$.a') OR 1=1 --", 1);
        badJsonPath.Should().Throw<ArgumentException>();

        Action emptyJsonPath = () => builder.WhereJsonExtract("data", "", 1);
        emptyJsonPath.Should().Throw<ArgumentException>();

        Action nullQueryPage = () => ((SelectQuery<DummyEntity>)null!).Page(1, 10);
        nullQueryPage.Should().Throw<ArgumentNullException>();

        Action overflowPage = () => builder.Page(int.MaxValue, 100);
        overflowPage.Should().Throw<ArgumentOutOfRangeException>();

        _compiler.SupportsCapability(EricksonLopez.SqlBuilder.Abstractions.ProviderCapability.None).Should().BeTrue();
        _compiler.SupportsCapability(EricksonLopez.SqlBuilder.Abstractions.ProviderCapability.Returning).Should().BeTrue();
        _compiler.SupportsCapability(EricksonLopez.SqlBuilder.Abstractions.ProviderCapability.WindowFunctions).Should().BeTrue();
        _compiler.SupportsCapability(EricksonLopez.SqlBuilder.Abstractions.ProviderCapability.Cte).Should().BeTrue();
        _compiler.SupportsCapability(EricksonLopez.SqlBuilder.Abstractions.ProviderCapability.Lateral).Should().BeFalse();
        _compiler.SupportsCapability(EricksonLopez.SqlBuilder.Abstractions.ProviderCapability.Apply).Should().BeFalse();
    }

    [Fact]
    public void MariaDbExtensions_GuardMessagesAndBoundaries_KillAllValidationMutants()
    {
        var builder = Sql.From<DummyEntity>();

        // L59: SelectJsonArrayAgg invalid column
        Action badArrayCol = () => builder.SelectJsonArrayAgg("bad col!", "ids");
        badArrayCol.Should().Throw<ArgumentException>();

        // L80-82: SelectJsonObjectAgg invalid keyColumn, valueColumn, alias
        Action badObjKey = () => builder.SelectJsonObjectAgg("bad key!", "name", "obj");
        badObjKey.Should().Throw<ArgumentException>();

        Action badObjVal = () => builder.SelectJsonObjectAgg("id", "bad val!", "obj");
        badObjVal.Should().Throw<ArgumentException>();

        Action badObjAlias = () => builder.SelectJsonObjectAgg("id", "name", "t.obj");
        badObjAlias.Should().Throw<ArgumentException>().WithMessage("*unqualified identifier*");

        // L110, L113, L115: WhereFullText empty message & invalid column inside params
        Action emptyFullText = () => builder.WhereFullText("kw", Array.Empty<string>());
        emptyFullText.Should().Throw<ArgumentException>().WithMessage("*At least one column*");

        Action badFullTextCol = () => builder.WhereFullText("kw", "name", "bad col!");
        badFullTextCol.Should().Throw<ArgumentException>();

        // L141, L144, L146: BuildOnDuplicateKeyUpdate empty message & dotted/invalid column
        Action emptyDup = () => MariaDbExtensions.BuildOnDuplicateKeyUpdate(Array.Empty<string>());
        emptyDup.Should().Throw<ArgumentException>().WithMessage("*At least one column*");

        Action dottedDup = () => MariaDbExtensions.BuildOnDuplicateKeyUpdate("id", "t.name");
        dottedDup.Should().Throw<ArgumentException>().WithMessage("*unqualified identifier*");

        // L178, L180: Page exact Int32.MaxValue boundary does not throw; > Int32.MaxValue throws with message
        var maxBoundary = ((EricksonLopez.SqlBuilder.Abstractions.IAstQuery)builder.Page(2, int.MaxValue)).Build(_compiler);
        maxBoundary.Sql.Should().Contain($"OFFSET {int.MaxValue}");

        Action overflowPage = () => builder.Page(int.MaxValue, 100);
        overflowPage.Should().Throw<ArgumentOutOfRangeException>().WithMessage("*Int32.MaxValue*");

        // L201, L217: ValidateSimpleIdentifier & ValidateJsonPath messages
        Action dottedAlias = () => builder.SelectJsonArrayAgg("id", "a.b");
        dottedAlias.Should().Throw<ArgumentException>().WithMessage("*unqualified identifier*");

        Action badJsonPath = () => builder.WhereJsonExtract("data", "badpath", 1);
        badJsonPath.Should().Throw<ArgumentException>().WithMessage("*Invalid or unsafe JSON path*");
    }
}
