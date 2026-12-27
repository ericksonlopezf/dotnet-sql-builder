// Copyright © Erickson Lopez. MIT License.
using System;
using System.Linq;
using AwesomeAssertions;
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Abstractions.Nodes;
using EricksonLopez.SqlBuilder.MySql;
using EricksonLopez.SqlBuilder.Testing;
using Xunit;

namespace EricksonLopez.SqlBuilder.MySql.UnitTests;

public class MySqlExtensionsTests
{

    [Fact]
    public void WhereJsonExtract_ValidInput_ReturnsQuery()
    {
        var builder = Sql.From<DummyEntity>();
        var result = builder.WhereJsonExtract("data", "$.name", "test");
        var query = (EricksonLopez.SqlBuilder.Abstractions.IAstQuery)result;
        var compiled = query.Build(new MySqlCompiler());
        compiled.Sql.Trim().Should().Be("SELECT * FROM `dummy_entity` WHERE JSON_EXTRACT(`data`, '$.name') = @p0");
        compiled.Parameters["p0"].Should().Be("test");
    }

    [Fact]
    public void SelectJsonArrayAgg_ValidInput_ReturnsQuery()
    {
        var builder = Sql.From<DummyEntity>();
        var result = builder.SelectJsonArrayAgg("id", "ids");
        var query = (EricksonLopez.SqlBuilder.Abstractions.IAstQuery)result;
        var compiled = query.Build(new MySqlCompiler());
        compiled.Sql.Trim().Should().Be("SELECT JSON_ARRAYAGG(`id`) AS `ids` FROM `dummy_entity`");
    }

    [Fact]
    public void SelectJsonObjectAgg_ValidInput_ReturnsQuery()
    {
        var builder = Sql.From<DummyEntity>();
        var result = builder.SelectJsonObjectAgg("id", "name", "obj");
        var query = (EricksonLopez.SqlBuilder.Abstractions.IAstQuery)result;
        var compiled = query.Build(new MySqlCompiler());
        compiled.Sql.Trim().Should().Be("SELECT JSON_OBJECTAGG(`id`, `name`) AS `obj` FROM `dummy_entity`");
    }

    [Fact]
    public void WhereFullText_ValidInput_ReturnsQuery()
    {
        var builder = Sql.From<DummyEntity>();
        var result = builder.WhereFullText("keyword", "name", "bio");
        var query = (EricksonLopez.SqlBuilder.Abstractions.IAstQuery)result;
        var compiled = query.Build(new MySqlCompiler());
        compiled.Sql.Trim().Should().Be("SELECT * FROM `dummy_entity` WHERE MATCH(`name`, `bio`) AGAINST (@p0 IN BOOLEAN MODE)");
        compiled.Parameters["p0"].Should().Be("keyword");
    }

    [Fact]
    public void BuildOnDuplicateKeyUpdate_ValidInput_ReturnsString()
    {
        var result = MySqlExtensions.BuildOnDuplicateKeyUpdate("id", "name");
        result.Should().Be("`id` = VALUES(`id`), `name` = VALUES(`name`)");
    }

    [Fact]
    public void Page_ValidInput_CalculatesCorrectLimitOffset()
    {
        var builder = Sql.From<DummyEntity>().Page(2, 10);
        var query = (EricksonLopez.SqlBuilder.Abstractions.IAstQuery)builder;
        var limitNode = query.Nodes.OfType<LimitOffsetNode>().FirstOrDefault(n => n.Limit.HasValue);
        var offsetNode = query.Nodes.OfType<LimitOffsetNode>().FirstOrDefault(n => n.Offset.HasValue);
        limitNode.Should().NotBeNull();
        offsetNode.Should().NotBeNull();
        limitNode!.Limit.Should().Be(10);
        offsetNode!.Offset.Should().Be(10);
    }

    [Fact]
    public void Page_PageSizeZero_FallsBackToDefault()
    {
        var builder = Sql.From<DummyEntity>();
        var paged = builder.Page(2, 0);
        var query = (EricksonLopez.SqlBuilder.Abstractions.IAstQuery)paged;
        var limitNode = query.Nodes.OfType<LimitOffsetNode>().FirstOrDefault(n => n.Limit.HasValue);
        limitNode.Should().NotBeNull();
        limitNode!.Limit.Should().Be(10);
    }

    [Fact]
    public void Page_PageNumberZero_FallsBackToDefault()
    {
        var builder = Sql.From<DummyEntity>();
        var paged = builder.Page(0, 10);
        var query = (EricksonLopez.SqlBuilder.Abstractions.IAstQuery)paged;
        var offsetNode = query.Nodes.OfType<LimitOffsetNode>().FirstOrDefault(n => n.Offset.HasValue);
        offsetNode.Should().NotBeNull();
        offsetNode!.Offset.Should().Be(0);
    }

    [Fact]
    public void MySqlExtensions_ValidationJsonPathsAndBoundaries_KillAllExtensionMutants()
    {
        var builder = Sql.From<DummyEntity>();

        // Multipart identifier + complex valid JSON path (.*, [0], [*], AZaz09_)
        var compiled = ((EricksonLopez.SqlBuilder.Abstractions.IAstQuery)
            builder.WhereJsonExtract("t.AZaz_09", "$.AZaz_09.*[0][*]", "ok")).Build(new MySqlCompiler());
        compiled.Sql.Should().Contain("JSON_EXTRACT(`t`.`AZaz_09`, '$.AZaz_09.*[0][*]') = @p0");

        // Null query guards
        Action n1 = () => ((SelectQuery<DummyEntity>)null!).WhereJsonExtract("c", "$.a", 1);
        n1.Should().Throw<ArgumentNullException>();
        Action n2 = () => ((SelectQuery<DummyEntity>)null!).SelectJsonArrayAgg("c", "a");
        n2.Should().Throw<ArgumentNullException>();
        Action n3 = () => ((SelectQuery<DummyEntity>)null!).SelectJsonObjectAgg("k", "v", "a");
        n3.Should().Throw<ArgumentNullException>();
        Action n4 = () => ((SelectQuery<DummyEntity>)null!).WhereFullText("t", "c");
        n4.Should().Throw<ArgumentNullException>();
        Action n5 = () => ((SelectQuery<DummyEntity>)null!).Page(1, 10);
        n5.Should().Throw<ArgumentNullException>();

        // Identifier validation across every method & ASCII boundaries (@, [, `, {, /, :, leading digit)
        foreach (var badId in new[] { "", " ", "1abc", "a@b", "a[b", "a`b", "a{b", "a/b", "a:b", "a..b", "a.", ".a" })
        {
            Action a1 = () => builder.WhereJsonExtract(badId, "$.a", 1);
            a1.Should().Throw<ArgumentException>();
            Action a2 = () => builder.SelectJsonArrayAgg(badId, "alias");
            a2.Should().Throw<ArgumentException>();
            Action a3 = () => builder.SelectJsonObjectAgg(badId, "v", "alias");
            a3.Should().Throw<ArgumentException>();
            Action a4 = () => builder.SelectJsonObjectAgg("k", badId, "alias");
            a4.Should().Throw<ArgumentException>();
            Action a5 = () => builder.WhereFullText("kw", "ok", badId);
            a5.Should().Throw<ArgumentException>();
        }

        // Simple identifier validation (unqualified only + non-empty + ASCII boundary)
        foreach (var badSimple in new[] { "", " ", "a.b", "1bad", "a@b", "a[b", "a`b", "a{b", "a/b", "a:b" })
        {
            Action s1 = () => builder.SelectJsonArrayAgg("id", badSimple);
            s1.Should().Throw<ArgumentException>();
            Action s2 = () => builder.SelectJsonObjectAgg("k", "v", badSimple);
            s2.Should().Throw<ArgumentException>();
            Action s3 = () => MySqlExtensions.BuildOnDuplicateKeyUpdate("id", badSimple);
            s3.Should().Throw<ArgumentException>();
        }

        // Empty / null params arrays with exact message
        Action nullFt = () => builder.WhereFullText("kw", null!);
        nullFt.Should().Throw<ArgumentNullException>();
        Action emptyFt = () => builder.WhereFullText("kw", Array.Empty<string>());
        emptyFt.Should().Throw<ArgumentException>().WithMessage("*At least one column must be specified for full-text search.*");

        Action nullDup = () => MySqlExtensions.BuildOnDuplicateKeyUpdate(null!);
        nullDup.Should().Throw<ArgumentNullException>();
        Action emptyDup = () => MySqlExtensions.BuildOnDuplicateKeyUpdate(Array.Empty<string>());
        emptyDup.Should().Throw<ArgumentException>().WithMessage("*At least one column must be specified.*");

        // JSON path parser branches & error messages
        Action jEmpty = () => builder.WhereJsonExtract("c", "", 1);
        jEmpty.Should().Throw<ArgumentException>().WithMessage("*JSON path must start with '$'*");
        Action jDollarOnly = () => builder.WhereJsonExtract("c", "$", 1);
        jDollarOnly.Should().Throw<ArgumentException>().WithMessage("*JSON path must start with '$'*");
        Action jNotDollar = () => builder.WhereJsonExtract("c", "a.b", 1);
        jNotDollar.Should().Throw<ArgumentException>().WithMessage("*JSON path must start with '$'*");
        Action jBadDot = () => builder.WhereJsonExtract("c", "$.", 1);
        jBadDot.Should().Throw<ArgumentException>().WithMessage("*invalid member segment*");
        Action jBadBracket = () => builder.WhereJsonExtract("c", "$[]", 1);
        jBadBracket.Should().Throw<ArgumentException>().WithMessage("*invalid array index*");
        Action jBadDigit = () => builder.WhereJsonExtract("c", "$[/]", 1);
        jBadDigit.Should().Throw<ArgumentException>().WithMessage("*invalid array index*");
        Action jUnclosed = () => builder.WhereJsonExtract("c", "$[0", 1);
        jUnclosed.Should().Throw<ArgumentException>().WithMessage("*unclosed array bracket*");
        Action jUnclosedStar = () => builder.WhereJsonExtract("c", "$[*", 1);
        jUnclosedStar.Should().Throw<ArgumentException>().WithMessage("*unclosed array bracket*");
        Action jBadStep = () => builder.WhereJsonExtract("c", "$a", 1);
        jBadStep.Should().Throw<ArgumentException>().WithMessage("*unsafe or unsupported characters*");

        // Page boundary Int32.MaxValue vs overflow + negative fallback
        var negBoth = ((EricksonLopez.SqlBuilder.Abstractions.IAstQuery)builder.Page(-5, -3)).Build(new MySqlCompiler());
        negBoth.Sql.Should().Contain("LIMIT 10 OFFSET 0");

        var maxBoundary = ((EricksonLopez.SqlBuilder.Abstractions.IAstQuery)builder.Page(2, int.MaxValue)).Build(new MySqlCompiler());
        maxBoundary.Sql.Should().Contain($"OFFSET {int.MaxValue}");

        Action overflow = () => builder.Page(int.MaxValue, 2);
        overflow.Should().Throw<ArgumentOutOfRangeException>().WithMessage("*Int32.MaxValue*");
    }
}





