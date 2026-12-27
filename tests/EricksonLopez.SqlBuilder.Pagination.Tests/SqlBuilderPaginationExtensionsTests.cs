// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using EricksonLopez.Pagination;
using EricksonLopez.Pagination.Abstractions;
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Annotations;
using EricksonLopez.SqlBuilder.Pagination;
using EricksonLopez.SqlBuilder.PostgreSql;
using Xunit;

namespace EricksonLopez.SqlBuilder.Pagination.Tests;

internal sealed class TestEntity : ISqlEntity
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }

    public string GetTableName() => "test_entities";
    public string[] GetColumnNames() => new[] { "id", "name", "price" };
    public object?[] GetValues() => new object?[] { Id, Name, Price };
    public string[] GetAllColumnNames() => new[] { "id", "name", "price" };
    public object?[] GetAllValues() => new object?[] { Id, Name, Price };
    public IReadOnlyDictionary<string, string> GetPropertyMap() => new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["Id"] = "id",
        ["Name"] = "name",
        ["Price"] = "price"
    };
    public string[] GetIndexedColumns() => new[] { "id" };
}

internal sealed class NullToStringKey
{
    public override string? ToString() => null;
}

internal sealed class CustomTestEncoder : ICursorEncoder
{
    public bool EncodeCalled { get; private set; }
    public bool DecodeCalled { get; private set; }

    public string? Encode(string? rawCursor)
    {
        EncodeCalled = true;
        return rawCursor is null ? null : "CUSTOM_" + rawCursor;
    }

    public string? Decode(string? opaqueCursor)
    {
        DecodeCalled = true;
        return opaqueCursor is not null && opaqueCursor.StartsWith("CUSTOM_", StringComparison.Ordinal)
            ? opaqueCursor["CUSTOM_".Length..]
            : null;
    }

    public ValueTask<string?> DecodeAsync(string? opaqueCursor, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return new ValueTask<string?>(Decode(opaqueCursor));
    }
}

internal sealed class EmptyDecodingTestEncoder : ICursorEncoder
{
    public string? Encode(string? rawCursor) => "TOKEN";
    public string? Decode(string? opaqueCursor) => string.Empty;

    public ValueTask<string?> DecodeAsync(string? opaqueCursor, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return new ValueTask<string?>(Decode(opaqueCursor));
    }
}

public class SqlBuilderPaginationExtensionsTests
{
    private readonly PostgreSqlCompiler _compiler = new();

    #region Paginate Tests

    [Fact]
    public void Paginate_NullQuery_ThrowsArgumentNullException()
    {
        SelectQuery<TestEntity> query = null!;
        var act1 = () => query.Paginate(new PaginationParameters { Page = 1, PageSize = 10 });
        var act2 = () => query.Paginate(1, 10);

        act1.Should().Throw<ArgumentNullException>();
        act2.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Paginate_WithParameters_AppliesLimitAndOffsetCorrectly()
    {
        var query = Sql.From<TestEntity>();
        var parameters = new PaginationParameters { Page = 3, PageSize = 25 };

        var paginatedQuery = query.Paginate(parameters);
        var sqlResult = paginatedQuery.Build(_compiler);

        sqlResult.Sql.Should().Contain("LIMIT 25");
        sqlResult.Sql.Should().Contain("OFFSET 50");
    }

    [Fact]
    public void Paginate_WithExplicitNumbers_AppliesLimitAndOffsetCorrectly()
    {
        var query = Sql.From<TestEntity>();

        var paginatedQuery = query.Paginate(pageNumber: 2, pageSize: 10);
        var sqlResult = paginatedQuery.Build(_compiler);

        sqlResult.Sql.Should().Contain("LIMIT 10");
        sqlResult.Sql.Should().Contain("OFFSET 10");
    }

    [Fact]
    public void Paginate_WithInvalidArguments_ThrowsArgumentOutOfRangeException()
    {
        var query = Sql.From<TestEntity>();

        var act1 = () => query.Paginate(pageNumber: 0, pageSize: 10);
        var act2 = () => query.Paginate(pageNumber: 1, pageSize: 0);

        act1.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("pageNumber");
        act2.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("pageSize");
    }

    #endregion

    #region ApplyCursor Tests

    [Fact]
    public void ApplyCursor_NullQueryOrKeySelector_ThrowsArgumentNullException()
    {
        SelectQuery<TestEntity> query = Sql.From<TestEntity>();
        var parameters = new CursorPaginationParameters();

        var act1 = () => ((SelectQuery<TestEntity>)null!).ApplyCursor(parameters, x => x.Id);
        var act2 = () => query.ApplyCursor<TestEntity, int>(parameters, null!);

        act1.Should().Throw<ArgumentNullException>();
        act2.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void ApplyCursor_Default_OrdersAscendingAndSetsLimitPlusOne()
    {
        var query = Sql.From<TestEntity>();
        var parameters = new CursorPaginationParameters { First = 15 };

        var cursorQuery = query.ApplyCursor(parameters, x => x.Id, ascending: true);
        var sqlResult = cursorQuery.Build(_compiler);

        sqlResult.Sql.Should().Contain("ORDER BY \"id\"");
        sqlResult.Sql.Should().NotContain("DESC");
        sqlResult.Sql.Should().Contain("LIMIT 16");
    }

    [Fact]
    public void ApplyCursor_WhenOnlyLastProvided_ReversesOrderToFetchTailPage()
    {
        var query = Sql.From<TestEntity>();
        var parameters = new CursorPaginationParameters { Last = 7 };

        var cursorQuery = query.ApplyCursor(parameters, x => x.Id, ascending: true);
        var sqlResult = cursorQuery.Build(_compiler);

        sqlResult.Sql.Should().Contain("DESC");
        sqlResult.Sql.Should().Contain("LIMIT 8");
    }

    [Fact]
    public void ApplyCursor_WhenNeitherFirstNorLastProvided_DefaultsToPageSizeTen()
    {
        var query = Sql.From<TestEntity>();
        var parameters = new CursorPaginationParameters();

        var cursorQuery = query.ApplyCursor(parameters, x => x.Id, ascending: true);
        var sqlResult = cursorQuery.Build(_compiler);

        sqlResult.Sql.Should().Contain("LIMIT 11");
    }

    [Fact]
    public void ApplyCursor_Descending_OrdersDescendingAndSetsLimitPlusOne()
    {
        var query = Sql.From<TestEntity>();
        var parameters = new CursorPaginationParameters { First = 10 };

        var cursorQuery = query.ApplyCursor(parameters, x => x.Id, ascending: false);
        var sqlResult = cursorQuery.Build(_compiler);

        sqlResult.Sql.Should().Contain("ORDER BY");
        sqlResult.Sql.Should().Contain("DESC");
        sqlResult.Sql.Should().Contain("LIMIT 11");
    }

    [Fact]
    public void ApplyCursor_WithAfterCursor_Ascending_AppliesGreaterThanPredicate()
    {
        var encoder = HmacCursorEncoder.DevelopmentDefault;
        var cursorToken = encoder.Encode("42");

        var query = Sql.From<TestEntity>();
        var parameters = new CursorPaginationParameters { After = cursorToken, First = 10 };

        var cursorQuery = query.ApplyCursor(parameters, x => x.Id, encoder: encoder, ascending: true);
        var sqlResult = cursorQuery.Build(_compiler);

        sqlResult.Sql.Should().Contain("WHERE (id > @p0)");
        sqlResult.Sql.Should().NotContain("DESC");
        sqlResult.Parameters.Values.Should().Contain(42);
    }

    [Fact]
    public void ApplyCursor_WithAfterCursor_Descending_AppliesLessThanPredicate()
    {
        var encoder = HmacCursorEncoder.DevelopmentDefault;
        var cursorToken = encoder.Encode("42");

        var query = Sql.From<TestEntity>();
        var parameters = new CursorPaginationParameters { After = cursorToken, First = 10 };

        var cursorQuery = query.ApplyCursor(parameters, x => x.Id, encoder: encoder, ascending: false);
        var sqlResult = cursorQuery.Build(_compiler);

        sqlResult.Sql.Should().Contain("WHERE (id < @p0)");
        sqlResult.Sql.Should().Contain("DESC");
        sqlResult.Parameters.Values.Should().Contain(42);
    }

    [Fact]
    public void ApplyCursor_WithBeforeCursor_Ascending_AppliesLessThanAndReversesSortToDesc()
    {
        var encoder = HmacCursorEncoder.DevelopmentDefault;
        var cursorToken = encoder.Encode("100");

        var query = Sql.From<TestEntity>();
        var parameters = new CursorPaginationParameters { Before = cursorToken, Last = 5 };

        var cursorQuery = query.ApplyCursor(parameters, x => x.Id, encoder: encoder, ascending: true);
        var sqlResult = cursorQuery.Build(_compiler);

        sqlResult.Sql.Should().Contain("WHERE (id < @p0)");
        sqlResult.Sql.Should().Contain("DESC");
        sqlResult.Parameters.Values.Should().Contain(100);
    }

    [Fact]
    public void ApplyCursor_WithBeforeCursor_Descending_AppliesGreaterThanAndReversesSortToAsc()
    {
        var encoder = HmacCursorEncoder.DevelopmentDefault;
        var cursorToken = encoder.Encode("100");

        var query = Sql.From<TestEntity>();
        var parameters = new CursorPaginationParameters { Before = cursorToken, Last = 5 };

        var cursorQuery = query.ApplyCursor(parameters, x => x.Id, encoder: encoder, ascending: false);
        var sqlResult = cursorQuery.Build(_compiler);

        sqlResult.Sql.Should().Contain("WHERE (id > @p0)");
        sqlResult.Sql.Should().NotContain("DESC");
        sqlResult.Parameters.Values.Should().Contain(100);
    }

    [Fact]
    public void ApplyCursor_WithCustomEncoder_UsesPassedEncoderInstance()
    {
        var customEncoder = new CustomTestEncoder();
        var cursorToken = customEncoder.Encode("99");

        var query = Sql.From<TestEntity>();
        var parameters = new CursorPaginationParameters { After = cursorToken, First = 10 };

        var cursorQuery = query.ApplyCursor(parameters, x => x.Id, encoder: customEncoder, ascending: true);
        var sqlResult = cursorQuery.Build(_compiler);

        customEncoder.DecodeCalled.Should().BeTrue();
        sqlResult.Sql.Should().Contain("WHERE (id > @p0)");
        sqlResult.Parameters.Values.Should().Contain(99);
    }

    [Fact]
    public void ApplyCursor_WithEmptyDecodedCursor_DoesNotApplySeekPredicate()
    {
        var emptyEncoder = new EmptyDecodingTestEncoder();
        var query = Sql.From<TestEntity>();
        var parametersAfter = new CursorPaginationParameters { After = "TOKEN", First = 10 };
        var parametersBefore = new CursorPaginationParameters { Before = "TOKEN", Last = 10 };

        var queryAfter = query.ApplyCursor(parametersAfter, x => x.Id, encoder: emptyEncoder);
        var queryBefore = query.ApplyCursor(parametersBefore, x => x.Id, encoder: emptyEncoder);

        queryAfter.Build(_compiler).Sql.Should().NotContain("WHERE");
        queryBefore.Build(_compiler).Sql.Should().NotContain("WHERE");
    }

    #endregion

    #region Materialization Tests

    [Fact]
    public void ToCursorPagedList_NullArguments_ThrowsArgumentNullException()
    {
        IReadOnlyList<TestEntity> items = null!;
        var parameters = new CursorPaginationParameters();

        var act1 = () => items.ToCursorPagedList(parameters, x => x.Id);
        var act2 = () => new List<TestEntity>().ToCursorPagedList<TestEntity, int>(parameters, null!);

        act1.Should().Throw<ArgumentNullException>();
        act2.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void ToCursorPagedList_WhenItemsExceedPageSize_HasNextPageIsTrue()
    {
        var items = Enumerable.Range(1, 11).Select(i => new TestEntity { Id = i, Name = $"Item {i}" }).ToList();
        var parameters = new CursorPaginationParameters { First = 10 };

        var result = items.ToCursorPagedList(parameters, x => x.Id);

        result.Should().HaveCount(10);
        result.HasNextPage.Should().BeTrue();
        result.HasPreviousPage.Should().BeFalse();
        result.StartCursor.Should().NotBeNullOrEmpty();
        result.EndCursor.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public void ToCursorPagedList_WhenItemsCountEqualsPageSize_HasNextPageIsFalse()
    {
        var items = Enumerable.Range(1, 10).Select(i => new TestEntity { Id = i, Name = $"Item {i}" }).ToList();
        var parameters = new CursorPaginationParameters { First = 10 };

        var result = items.ToCursorPagedList(parameters, x => x.Id);

        result.Should().HaveCount(10);
        result.HasNextPage.Should().BeFalse();
    }

    [Fact]
    public void ToCursorPagedList_WhenItemsFitWithinPageSize_HasNextPageIsFalse()
    {
        var items = Enumerable.Range(1, 5).Select(i => new TestEntity { Id = i, Name = $"Item {i}" }).ToList();
        var parameters = new CursorPaginationParameters { First = 10 };

        var result = items.ToCursorPagedList(parameters, x => x.Id);

        result.Should().HaveCount(5);
        result.HasNextPage.Should().BeFalse();
    }

    [Fact]
    public void ToCursorPagedList_WithAfterParameter_HasPreviousPageIsTrue()
    {
        var items = Enumerable.Range(1, 5).Select(i => new TestEntity { Id = i, Name = $"Item {i}" }).ToList();
        var parameters = new CursorPaginationParameters { First = 10, After = "valid_token" };

        var result = items.ToCursorPagedList(parameters, x => x.Id);

        result.HasPreviousPage.Should().BeTrue();
    }

    [Fact]
    public void ToCursorPagedList_WithCustomEncoder_EncodesUsingPassedInstance()
    {
        var customEncoder = new CustomTestEncoder();
        var items = new List<TestEntity> { new() { Id = 77, Name = "Item 77" } };
        var parameters = new CursorPaginationParameters { First = 10 };

        var result = items.ToCursorPagedList(parameters, x => x.Id, encoder: customEncoder);

        customEncoder.EncodeCalled.Should().BeTrue();
        result.StartCursor.Should().Be("CUSTOM_77");
        result.EndCursor.Should().Be("CUSTOM_77");
    }

    [Fact]
    public void ToCursorPagedList_WithNullKeyToString_EncodesEmptyString()
    {
        var items = new List<TestEntity> { new() { Id = 1 } };
        var customEncoder = new CustomTestEncoder();

        var result = items.ToCursorPagedList(new CursorPaginationParameters(), _ => new NullToStringKey(), encoder: customEncoder);

        result.StartCursor.Should().Be("CUSTOM_");
        result.EndCursor.Should().Be("CUSTOM_");
    }

    [Fact]
    public void ToCursorPagedList_EmptyItems_ReturnsEmptyPagedList()
    {
        var items = new List<TestEntity>();
        var parameters = new CursorPaginationParameters { First = 10 };

        var result = items.ToCursorPagedList(parameters, x => x.Id);

        result.Should().BeEmpty();
        result.StartCursor.Should().BeNull();
        result.EndCursor.Should().BeNull();
        result.HasNextPage.Should().BeFalse();
        result.HasPreviousPage.Should().BeFalse();
    }

    [Fact]
    public void ToPagedList_WithParameters_MaterializesCorrectly()
    {
        var items = new List<TestEntity> { new() { Id = 1 }, new() { Id = 2 } };
        var parameters = new PaginationParameters { Page = 2, PageSize = 10 };

        var result = items.ToPagedList(totalCount: 50, parameters: parameters);

        result.Should().HaveCount(2);
        result.TotalCount.Should().Be(50);
        result.Page.Should().Be(2);
        result.PageSize.Should().Be(10);
        result.TotalPages.Should().Be(5);
        result.HasPreviousPage.Should().BeTrue();
        result.HasNextPage.Should().BeTrue();
    }

    [Fact]
    public void ToPagedList_WithExplicitNumbers_NonDefaultValues_SetsPropertiesCorrectly()
    {
        var items = new List<TestEntity> { new() { Id = 1 } };

        var result = items.ToPagedList(totalCount: 100, pageNumber: 4, pageSize: 25);

        result.Should().HaveCount(1);
        result.TotalCount.Should().Be(100);
        result.Page.Should().Be(4);
        result.PageSize.Should().Be(25);
        result.TotalPages.Should().Be(4);
        result.HasPreviousPage.Should().BeTrue();
        result.HasNextPage.Should().BeFalse();
    }

    [Fact]
    public void ToPagedList_FromEnumerable_MaterializesListCorrectly()
    {
        static IEnumerable<TestEntity> GenerateItems()
        {
            yield return new TestEntity { Id = 10 };
            yield return new TestEntity { Id = 20 };
        }

        var result = GenerateItems().ToPagedList(totalCount: 2, pageNumber: 1, pageSize: 10);

        result.Should().HaveCount(2);
        result.TotalCount.Should().Be(2);
    }

    private sealed class MultiKeyEntity : ISqlEntity
    {
        public Guid ExternalId { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
        public DateOnly BirthDate { get; set; }
        public DayOfWeek Day { get; set; }
        public string Label { get; set; } = string.Empty;
        public TimeOnly StartTime { get; set; }
        public TimeSpan Elapsed { get; set; }
        public DayOfWeek? OptionalDay { get; set; }
        public decimal Amount { get; set; }

        public string GetTableName() => "multi_key_entities";
        public string[] GetColumnNames() => new[] { "external_id", "created_at", "birth_date", "day", "label", "start_time", "elapsed", "optional_day", "amount" };
        public object?[] GetValues() => new object?[] { ExternalId, CreatedAt, BirthDate, Day, Label, StartTime, Elapsed, OptionalDay, Amount };
        public string[] GetAllColumnNames() => GetColumnNames();
        public object?[] GetAllValues() => GetValues();
        public IReadOnlyDictionary<string, string> GetPropertyMap() => new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["ExternalId"] = "external_id",
            ["CreatedAt"] = "created_at",
            ["BirthDate"] = "birth_date",
            ["Day"] = "day",
            ["Label"] = "label",
            ["StartTime"] = "start_time",
            ["Elapsed"] = "elapsed",
            ["OptionalDay"] = "optional_day",
            ["Amount"] = "amount"
        };
        public string[] GetIndexedColumns() => new[] { "external_id" };
    }

    [Fact]
    public void Paginate_WhenOffsetExceedsIntMax_ThrowsArgumentOutOfRangeException()
    {
        var query = Sql.From<TestEntity>();
        var act1 = () => query.Paginate(pageNumber: int.MaxValue, pageSize: 10);
        var act2 = () => query.Paginate(new PaginationParameters { Page = int.MaxValue, PageSize = 10 });

        act1.Should().Throw<ArgumentOutOfRangeException>();
        act2.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void ApplyCursor_MultipleKeyTypes_SupportsGuidDateTimeOffsetDateOnlyAndEnum()
    {
        var customEncoder = new CustomTestEncoder();
        var guid = Guid.Parse("a1b2c3d4-e5f6-4708-9101-112233445566");
        var dto = new DateTimeOffset(2026, 5, 1, 12, 30, 0, TimeSpan.Zero);
        var date = new DateOnly(2026, 5, 1);

        var qGuid = Sql.From<MultiKeyEntity>().ApplyCursor(new CursorPaginationParameters { After = customEncoder.Encode(guid.ToString()), First = 5 }, x => x.ExternalId, customEncoder).Build(_compiler);
        qGuid.Parameters.Values.Should().Contain(guid);

        var qDto = Sql.From<MultiKeyEntity>().ApplyCursor(new CursorPaginationParameters { After = customEncoder.Encode(dto.ToString("O")), First = 5 }, x => x.CreatedAt, customEncoder).Build(_compiler);
        qDto.Parameters.Values.Should().Contain(dto);

        var qDate = Sql.From<MultiKeyEntity>().ApplyCursor(new CursorPaginationParameters { After = customEncoder.Encode(date.ToString("O")), First = 5 }, x => x.BirthDate, customEncoder).Build(_compiler);
        qDate.Parameters.Values.Should().Contain(date);

        var qEnum = Sql.From<MultiKeyEntity>().ApplyCursor(new CursorPaginationParameters { After = customEncoder.Encode(nameof(DayOfWeek.Friday)), First = 5 }, x => x.Day, customEncoder).Build(_compiler);
        qEnum.Parameters.Values.Should().Contain(DayOfWeek.Friday);
    }

    [Fact]
    public void ToCursorPagedList_BackwardSeek_ReversesItemsAndSetsPaginationFlagsCorrectly()
    {
        // Simulates DESC query for Before=10, Last=3 returning [9, 8, 7, 6] (3 + 1 extra)
        var fetchedDescending = new List<TestEntity>
        {
            new() { Id = 9 },
            new() { Id = 8 },
            new() { Id = 7 },
            new() { Id = 6 }
        };
        var encoder = new CustomTestEncoder();
        var result = fetchedDescending.ToCursorPagedList(
            new CursorPaginationParameters { Before = encoder.Encode("10"), Last = 3 },
            x => x.Id,
            encoder);

        result.Select(x => x.Id).Should().Equal(7, 8, 9);
        result.HasPreviousPage.Should().BeTrue();
        result.HasNextPage.Should().BeTrue();
        result.StartCursor.Should().Be("CUSTOM_7");
        result.EndCursor.Should().Be("CUSTOM_9");
    }

    [Fact]
    public void Pagination_BoundaryAndMultiKeyMutantKillers_VerifyAllBranches()
    {
        var query = Sql.From<TestEntity>();
        var customEncoder = new CustomTestEncoder();

        // Paginate int overload bounds (L56-57)
        Action badPageNum = () => query.Paginate(0, 10);
        badPageNum.Should().Throw<ArgumentOutOfRangeException>();
        Action badPageSize = () => query.Paginate(1, 0);
        badPageSize.Should().Throw<ArgumentOutOfRangeException>();

        // CalculateCheckedOffset exact Int32.MaxValue vs overflow + message (L237-239)
        var maxBoundary = query.Paginate(2, int.MaxValue).Build(_compiler);
        maxBoundary.Sql.Should().Contain($"OFFSET {int.MaxValue}");
        Action overflow = () => query.Paginate(int.MaxValue, 2);
        overflow.Should().Throw<ArgumentOutOfRangeException>().WithMessage("*Int32.MaxValue*");

        // ApplyCursor isBackward via Last without Before or First/After vs Before="" (L94-95)
        var backwardLastOnly = query.ApplyCursor(new CursorPaginationParameters { Last = 5 }, x => x.Id, customEncoder).Build(_compiler);
        backwardLastOnly.Sql.Should().Contain("ORDER BY \"id\" DESC");

        var emptyBeforeForward = query.ApplyCursor(new CursorPaginationParameters { Before = "" }, x => x.Id, customEncoder).Build(_compiler);
        emptyBeforeForward.Sql.Should().Contain("ORDER BY \"id\" LIMIT 11").And.NotContain("DESC");

        var afterOnlyForward = query.ApplyCursor(new CursorPaginationParameters { After = customEncoder.Encode("5") }, x => x.Id, customEncoder).Build(_compiler);
        afterOnlyForward.Sql.Should().Contain("ORDER BY \"id\" LIMIT 11").And.NotContain("DESC");

        // ConvertCursorKey for TimeOnly, TimeSpan, case-insensitive enum, nullable enum (L267-299, L322-328)
        var timeOnly = new TimeOnly(14, 45, 30);
        var timeSpan = TimeSpan.FromMinutes(95);

        var qTimeOnly = Sql.From<MultiKeyEntity>().ApplyCursor(new CursorPaginationParameters { After = customEncoder.Encode(timeOnly.ToString("O")), First = 5 }, x => x.StartTime, customEncoder).Build(_compiler);
        qTimeOnly.Parameters.Values.Should().Contain(timeOnly);

        var qTimeSpan = Sql.From<MultiKeyEntity>().ApplyCursor(new CursorPaginationParameters { After = customEncoder.Encode(timeSpan.ToString()), First = 5 }, x => x.Elapsed, customEncoder).Build(_compiler);
        qTimeSpan.Parameters.Values.Should().Contain(timeSpan);

        var qLowerEnumQuery = Sql.From<MultiKeyEntity>().ApplyCursor(new CursorPaginationParameters { After = customEncoder.Encode("friday"), First = 5 }, x => x.Day, customEncoder);
        qLowerEnumQuery.Build(_compiler).Parameters.Values.Should().Contain(DayOfWeek.Friday);
        var dayPred = (System.Linq.Expressions.Expression<Func<MultiKeyEntity, bool>>)qLowerEnumQuery.Nodes.OfType<EricksonLopez.SqlBuilder.Abstractions.Nodes.ExpressionWhereNode>().Single().Expression;
        ((System.Linq.Expressions.BinaryExpression)dayPred.Body).Left.Type.Should().Be(typeof(int));

        var qNullEnum = (SelectQuery<MultiKeyEntity>)typeof(SqlBuilderPaginationExtensions)
            .GetMethod(nameof(SqlBuilderPaginationExtensions.ApplyCursor))!
            .MakeGenericMethod(typeof(MultiKeyEntity), typeof(DayOfWeek?))
            .Invoke(null, new object?[]
            {
                Sql.From<MultiKeyEntity>(),
                new CursorPaginationParameters { After = customEncoder.Encode("monday"), First = 5 },
                (System.Linq.Expressions.Expression<Func<MultiKeyEntity, DayOfWeek?>>)(x => x.OptionalDay),
                customEncoder,
                true
            })!;
        qNullEnum.Build(_compiler).Parameters.Values.Should().Contain(DayOfWeek.Monday);
        var nullEnumPred = (System.Linq.Expressions.Expression<Func<MultiKeyEntity, bool>>)qNullEnum.Nodes.OfType<EricksonLopez.SqlBuilder.Abstractions.Nodes.ExpressionWhereNode>().Single().Expression;
        ((System.Linq.Expressions.BinaryExpression)nullEnumPred.Body).Left.Type.Should().Be(typeof(int?));
        nullEnumPred.Compile()(new MultiKeyEntity { OptionalDay = null }).Should().BeFalse();

        // ToCursorPagedList backward without Before, forward exact count, FormatCursorKey types (L157-178, L250-254)
        var exactTwo = new List<TestEntity> { new() { Id = 1 }, new() { Id = 2 } };
        var exactForward = exactTwo.ToCursorPagedList(new CursorPaginationParameters { First = 2 }, x => x.Id, customEncoder);
        exactForward.Should().HaveCount(2);
        exactForward.HasNextPage.Should().BeFalse();
        exactForward.HasPreviousPage.Should().BeFalse();

        var lastOnlyList = exactTwo.ToCursorPagedList(new CursorPaginationParameters { Last = 2, Before = "" }, x => x.Id, customEncoder);
        lastOnlyList.Select(x => x.Id).Should().Equal(2, 1);
        lastOnlyList.HasNextPage.Should().BeFalse();

        var dto = new DateTimeOffset(2026, 5, 1, 12, 30, 0, TimeSpan.Zero);
        var dOnly = new DateOnly(2026, 5, 1);
        var multiItems = new List<MultiKeyEntity> { new() { CreatedAt = dto, BirthDate = dOnly, StartTime = timeOnly, Amount = 12.5m } };
        multiItems.ToCursorPagedList(new CursorPaginationParameters { First = 5 }, x => x.CreatedAt, customEncoder).StartCursor.Should().Be($"CUSTOM_{dto:O}");
        multiItems.ToCursorPagedList(new CursorPaginationParameters { First = 5 }, x => x.BirthDate, customEncoder).StartCursor.Should().Be($"CUSTOM_{dOnly:O}");
        multiItems.ToCursorPagedList(new CursorPaginationParameters { First = 5 }, x => x.StartTime, customEncoder).StartCursor.Should().Be($"CUSTOM_{timeOnly:O}");
        multiItems.ToCursorPagedList(new CursorPaginationParameters { First = 5 }, x => x.Amount, customEncoder).StartCursor.Should().Be("CUSTOM_12.5");

        // ToPagedList guards & non-IReadOnlyList materialization (L203-230)
        var nullPaged1 = ((Action)(() => ((IEnumerable<TestEntity>)null!).ToPagedList(0, new PaginationParameters()))).Should().Throw<ArgumentNullException>();
        nullPaged1.Which.ParamName.Should().Be("items");
        var nullPaged2 = ((Action)(() => ((IEnumerable<TestEntity>)null!).ToPagedList(0, 1, 10))).Should().Throw<ArgumentNullException>();
        nullPaged2.Which.ParamName.Should().Be("items");
        var badPagedPage = ((Action)(() => exactTwo.ToPagedList(2, 0, 10))).Should().Throw<ArgumentOutOfRangeException>();
        badPagedPage.Which.ParamName.Should().Be("pageNumber");
        var badPagedSize = ((Action)(() => exactTwo.ToPagedList(2, 1, 0))).Should().Throw<ArgumentOutOfRangeException>();
        badPagedSize.Which.ParamName.Should().Be("pageSize");

        IEnumerable<TestEntity> lazy = exactTwo.Select(x => x);
        lazy.ToPagedList(2, new PaginationParameters { Page = 1, PageSize = 10 }).Should().HaveCount(2);
        lazy.ToPagedList(2, 1, 10).Should().HaveCount(2);

        var spyList = new NonEnumeratingReadOnlyList(exactTwo);
        var pagedSpy1 = spyList.ToPagedList(2, new PaginationParameters { Page = 1, PageSize = 10 });
        spyList.EnumerationCount.Should().Be(0);
        pagedSpy1.Count.Should().Be(2);
        var pagedSpy2 = spyList.ToPagedList(2, 1, 10);
        spyList.EnumerationCount.Should().Be(0);
        pagedSpy2.Count.Should().Be(2);

        // ApplyCursor string key, and ToCursorPagedList backward/forward edge cases
        var stringCursor = Sql.From<MultiKeyEntity>().ApplyCursor(new CursorPaginationParameters { After = customEncoder.Encode("alpha"), First = 5 }, x => x.Label, customEncoder).Build(_compiler);
        stringCursor.Sql.Should().Contain(">");
        stringCursor.Parameters.Values.Should().Contain("alpha");

        var stringBackCursor = Sql.From<MultiKeyEntity>().ApplyCursor(new CursorPaginationParameters { Before = customEncoder.Encode("zeta"), Last = 5 }, x => x.Label, customEncoder).Build(_compiler);
        stringBackCursor.Sql.Should().Contain("<");
        stringBackCursor.Parameters.Values.Should().Contain("zeta");

        var forwardTwo = exactTwo.ToCursorPagedList(new CursorPaginationParameters { First = 2 }, x => x.Id, customEncoder);
        forwardTwo.Select(x => x.Id).Should().Equal(1, 2);

        var backwardSmallWithBefore = exactTwo.ToCursorPagedList(new CursorPaginationParameters { Last = 5, Before = customEncoder.Encode("10") }, x => x.Id, customEncoder);
        backwardSmallWithBefore.HasNextPage.Should().BeTrue();
        backwardSmallWithBefore.HasPreviousPage.Should().BeFalse();

        var beforeOnlyNonEmpty = exactTwo.ToCursorPagedList(new CursorPaginationParameters { Before = customEncoder.Encode("10") }, x => x.Id, customEncoder);
        beforeOnlyNonEmpty.Select(x => x.Id).Should().Equal(2, 1);

        var beforeOnlyEmpty = exactTwo.ToCursorPagedList(new CursorPaginationParameters { Before = "" }, x => x.Id, customEncoder);
        beforeOnlyEmpty.Select(x => x.Id).Should().Equal(1, 2);

        // FormatCursorKey null IFormattable and non-IFormattable custom ToString()
        var nullFmtList = new List<TestEntity> { new() { Id = 1 } };
        nullFmtList.ToCursorPagedList(new CursorPaginationParameters { First = 5 }, _ => new NullFormattableKey(), customEncoder).StartCursor.Should().Be("CUSTOM_");
        nullFmtList.ToCursorPagedList(new CursorPaginationParameters { First = 5 }, _ => new CustomToStringKey("K1"), customEncoder).StartCursor.Should().Be("CUSTOM_K1");
    }

    private sealed class NullFormattableKey : IFormattable
    {
        public string ToString(string? format, IFormatProvider? formatProvider) => null!;
    }

    private sealed class CustomToStringKey(string text)
    {
        public override string ToString() => text;
    }

    private sealed class NonEnumeratingReadOnlyList(IReadOnlyList<TestEntity> inner) : IReadOnlyList<TestEntity>
    {
        public int EnumerationCount { get; private set; }
        public TestEntity this[int index] => inner[index];
        public int Count => inner.Count;
        public IEnumerator<TestEntity> GetEnumerator()
        {
            EnumerationCount++;
            return inner.GetEnumerator();
        }
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }

    #endregion
}
