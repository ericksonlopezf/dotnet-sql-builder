// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using System.Linq.Expressions;
using EricksonLopez.Pagination;
using EricksonLopez.Pagination.Abstractions;
using EricksonLopez.SqlBuilder;

namespace EricksonLopez.SqlBuilder.Pagination;

/// <summary>
/// Provides extension methods for applying offset and keyset cursor pagination directly to <see cref="SelectQuery{T}"/> AST queries.
/// </summary>
public static class SqlBuilderPaginationExtensions
{
    /// <summary>
    /// Applies offset pagination limits and offsets to the query based on <see cref="PaginationParameters"/>.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <param name="query">The SQL query AST builder.</param>
    /// <param name="parameters">The pagination parameters specifying page number and page size.</param>
    /// <returns>A new <see cref="SelectQuery{T}"/> with limit and offset applied.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="query"/> is <see langword="null"/>.</exception>
    public static SelectQuery<T> Paginate<T>(this SelectQuery<T> query, PaginationParameters parameters)
        where T : class, new()
    {
        ArgumentNullException.ThrowIfNull(query);

        int pageSize = parameters.PageSize;
        int pageNumber = parameters.Page;

        int offset = CalculateCheckedOffset(pageNumber, pageSize, nameof(parameters));

        return query.Limit(pageSize).Offset(offset);
    }

    /// <summary>
    /// Applies offset pagination limits and offsets to the query using explicit page number and page size.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <param name="query">The SQL query AST builder.</param>
    /// <param name="pageNumber">The 1-based page number.</param>
    /// <param name="pageSize">The number of records per page.</param>
    /// <returns>A new <see cref="SelectQuery{T}"/> with limit and offset applied.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="query"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="pageNumber"/> or <paramref name="pageSize"/> is less than 1.</exception>
    public static SelectQuery<T> Paginate<T>(this SelectQuery<T> query, int pageNumber, int pageSize)
        where T : class, new()
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageNumber, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);

        int offset = CalculateCheckedOffset(pageNumber, pageSize, nameof(pageNumber));
        return query.Limit(pageSize).Offset(offset);
    }

    /// <summary>
    /// Applies keyset cursor pagination to the query using the specified cursor key selector.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <typeparam name="TKey">The cursor key type.</typeparam>
    /// <param name="query">The SQL query AST builder.</param>
    /// <param name="parameters">The cursor pagination parameters containing after/before tokens.</param>
    /// <param name="keySelector">The expression identifying the unique ordering key column.</param>
    /// <param name="encoder">The optional cursor encoder. If null, the development default HMAC encoder is used.</param>
    /// <param name="ascending">True for ascending order (default); false for descending order.</param>
    /// <returns>A new <see cref="SelectQuery{T}"/> with cursor predicates, ordering, and limit (pageSize + 1) applied.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="query"/> or <paramref name="keySelector"/> is <see langword="null"/>.</exception>
    public static SelectQuery<T> ApplyCursor<T, TKey>(
        this SelectQuery<T> query,
        CursorPaginationParameters parameters,
        Expression<Func<T, TKey>> keySelector,
        ICursorEncoder? encoder = null,
        bool ascending = true)
        where T : class, new()
        where TKey : notnull
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(keySelector);

        var cursorEncoder = encoder ?? HmacCursorEncoder.DevelopmentDefault;
        int pageSize = parameters.GetPageSize(10);

        bool isBackward = !string.IsNullOrEmpty(parameters.Before) || parameters.Last.HasValue;

        // Determine seek criteria based on forward / backward cursors
        if (!string.IsNullOrEmpty(parameters.After))
        {
            var rawValue = cursorEncoder.Decode(parameters.After);
            if (!string.IsNullOrEmpty(rawValue))
            {
                var convertedValue = ConvertCursorKey<TKey>(rawValue);
                var predicate = BuildSeekPredicate(keySelector, convertedValue, isGreaterThan: ascending);
                query = query.Where(predicate);
            }
        }
        else if (!string.IsNullOrEmpty(parameters.Before))
        {
            var rawValue = cursorEncoder.Decode(parameters.Before);
            if (!string.IsNullOrEmpty(rawValue))
            {
                var convertedValue = ConvertCursorKey<TKey>(rawValue);
                var predicate = BuildSeekPredicate(keySelector, convertedValue, isGreaterThan: !ascending);
                query = query.Where(predicate);
            }
        }

        // Convert keySelector to Expression<Func<T, object>> for OrderBy.
        // Backward cursor seeks invert the SQL ORDER BY direction so LIMIT (pageSize + 1) selects
        // the rows immediately preceding the cursor, which ToCursorPagedList then reverses back.
        var orderSelector = ConvertKeySelector(keySelector);
        bool queryAscending = isBackward ? !ascending : ascending;

        query = queryAscending
            ? query.OrderBy(orderSelector)
            : query.OrderByDescending(orderSelector);

        // Fetch pageSize + 1 to reliably detect HasNextPage / HasPreviousPage (pageSize < int.MaxValue already guarded above)
        return query.Limit(pageSize + 1);
    }

    /// <summary>
    /// Materializes a fetched collection into a strongly-typed <see cref="CursorPagedList{T}"/>.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <typeparam name="TKey">The cursor key type.</typeparam>
    /// <param name="items">The items fetched from the database (query limit should have been pageSize + 1).</param>
    /// <param name="parameters">The cursor pagination parameters that configure the query.</param>
    /// <param name="keySelector">The delegate for extracting the cursor key from an item.</param>
    /// <param name="encoder">The optional cursor encoder.</param>
    /// <returns>A new <see cref="CursorPagedList{T}"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="items"/> or <paramref name="keySelector"/> is <see langword="null"/>.</exception>
    public static CursorPagedList<T> ToCursorPagedList<T, TKey>(
        this IReadOnlyList<T> items,
        CursorPaginationParameters parameters,
        Func<T, TKey> keySelector,
        ICursorEncoder? encoder = null)
        where T : class
        where TKey : notnull
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(keySelector);

        var cursorEncoder = encoder ?? HmacCursorEncoder.DevelopmentDefault;
        int pageSize = parameters.GetPageSize(10);
        bool isBackward = !string.IsNullOrEmpty(parameters.Before) || parameters.Last.HasValue;
        bool hasMore = items.Count > pageSize;

        var pageItems = hasMore
            ? items.Take(pageSize).ToList()
            : items.ToList();

        if (isBackward)
        {
            pageItems.Reverse();
        }

        string? startCursor = pageItems.Count > 0
            ? cursorEncoder.Encode(FormatCursorKey(keySelector(pageItems[0])))
            : null;

        string? endCursor = pageItems.Count > 0
            ? cursorEncoder.Encode(FormatCursorKey(keySelector(pageItems[^1])))
            : null;

        bool hasNextPage = isBackward ? !string.IsNullOrEmpty(parameters.Before) : hasMore;
        bool hasPreviousPage = isBackward ? hasMore : !string.IsNullOrEmpty(parameters.After);

        return new CursorPagedList<T>(
            pageItems,
            startCursor,
            endCursor,
            hasPreviousPage,
            hasNextPage);
    }

    /// <summary>
    /// Materializes a collection and total count into a strongly-typed <see cref="PagedList{T}"/>.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <param name="items">The items of the current page.</param>
    /// <param name="totalCount">The total count of matching records across all pages.</param>
    /// <param name="parameters">The pagination parameters.</param>
    /// <returns>A new <see cref="PagedList{T}"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="items"/> is <see langword="null"/>.</exception>
    public static PagedList<T> ToPagedList<T>(
        this IEnumerable<T> items,
        int totalCount,
        PaginationParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(items);

        var list = items as IReadOnlyList<T> ?? items.ToList();
        return PagedList<T>.WithCount(list, parameters, totalCount);
    }

    /// <summary>
    /// Materializes a collection and total count into a strongly-typed <see cref="PagedList{T}"/>.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <param name="items">The items of the current page.</param>
    /// <param name="totalCount">The total count of matching records across all pages.</param>
    /// <param name="pageNumber">The 1-based page number.</param>
    /// <param name="pageSize">The number of records per page.</param>
    /// <returns>A new <see cref="PagedList{T}"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="items"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="pageNumber"/> or <paramref name="pageSize"/> is less than 1.</exception>
    public static PagedList<T> ToPagedList<T>(
        this IEnumerable<T> items,
        int totalCount,
        int pageNumber,
        int pageSize)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageNumber, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);

        var list = items as IReadOnlyList<T> ?? items.ToList();
        return PagedList<T>.WithCount(list, new PaginationParameters { Page = pageNumber, PageSize = pageSize }, totalCount);
    }

    private static int CalculateCheckedOffset(int pageNumber, int pageSize, string paramName)
    {
        long offset = (long)(pageNumber - 1) * pageSize;
        if (offset > int.MaxValue)
        {
            throw new ArgumentOutOfRangeException(paramName, "Calculated pagination offset exceeds Int32.MaxValue.");
        }

        return (int)offset;
    }

    private static string FormatCursorKey<TKey>(TKey key)
    {
        return key switch
        {
            DateTime dt => dt.ToString("O", CultureInfo.InvariantCulture),
            DateTimeOffset dto => dto.ToString("O", CultureInfo.InvariantCulture),
            DateOnly d => d.ToString("O", CultureInfo.InvariantCulture),
            TimeOnly t => t.ToString("O", CultureInfo.InvariantCulture),
            IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture) ?? string.Empty,
            _ => key?.ToString() ?? string.Empty
        };
    }

    private static TKey ConvertCursorKey<TKey>(string rawValue)
    {
        var targetType = Nullable.GetUnderlyingType(typeof(TKey)) ?? typeof(TKey);

        if (targetType == typeof(string))
        {
            return (TKey)(object)rawValue;
        }

        if (targetType == typeof(Guid))
        {
            return (TKey)(object)Guid.Parse(rawValue, CultureInfo.InvariantCulture);
        }

        if (targetType == typeof(DateTimeOffset))
        {
            return (TKey)(object)DateTimeOffset.Parse(rawValue, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
        }

        if (targetType == typeof(DateTime))
        {
            return (TKey)(object)DateTime.Parse(rawValue, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
        }

        if (targetType == typeof(DateOnly))
        {
            return (TKey)(object)DateOnly.Parse(rawValue, CultureInfo.InvariantCulture);
        }

        if (targetType == typeof(TimeOnly))
        {
            return (TKey)(object)TimeOnly.Parse(rawValue, CultureInfo.InvariantCulture);
        }

        if (targetType == typeof(TimeSpan))
        {
            return (TKey)(object)TimeSpan.Parse(rawValue, CultureInfo.InvariantCulture);
        }

        if (targetType.IsEnum)
        {
            return (TKey)Enum.Parse(targetType, rawValue, ignoreCase: true);
        }

        return (TKey)Convert.ChangeType(rawValue, targetType, CultureInfo.InvariantCulture);
    }

    private static Expression<Func<T, object>> ConvertKeySelector<T, TKey>(Expression<Func<T, TKey>> keySelector)
    {
        var parameter = keySelector.Parameters[0];
        var body = Expression.Convert(keySelector.Body, typeof(object));
        return Expression.Lambda<Func<T, object>>(body, parameter);
    }

    private static Expression<Func<T, bool>> BuildSeekPredicate<T, TKey>(
        Expression<Func<T, TKey>> keySelector,
        TKey comparisonValue,
        bool isGreaterThan)
    {
        var parameter = keySelector.Parameters[0];
        var left = keySelector.Body;
        Expression right = Expression.Constant(comparisonValue, typeof(TKey));

        var underlyingNullable = Nullable.GetUnderlyingType(typeof(TKey));
        var effectiveType = underlyingNullable ?? typeof(TKey);
        if (effectiveType.IsEnum)
        {
            var enumUnderlying = Enum.GetUnderlyingType(effectiveType);
            var targetNumericType = underlyingNullable is not null
                ? GetNullableIntegralType(enumUnderlying)
                : enumUnderlying;
            left = Expression.Convert(left, targetNumericType);
            right = Expression.Convert(right, targetNumericType);
        }

        var nodeType = isGreaterThan ? ExpressionType.GreaterThan : ExpressionType.LessThan;
        var comparison = typeof(TKey) == typeof(string)
            ? Expression.MakeBinary(nodeType, left, right, liftToNull: false, method: StringComparisonPlaceholderMethod)
            : Expression.MakeBinary(nodeType, left, right);

        return Expression.Lambda<Func<T, bool>>(comparison, parameter);
    }

    // Expression.GreaterThan/LessThan for string requires a (string?, string?) -> bool operator MethodInfo;
    // SqlExpressionVisitor inspects NodeType (GreaterThan/LessThan) rather than invoking the placeholder method.
    private static readonly System.Reflection.MethodInfo StringComparisonPlaceholderMethod =
        ((Func<string?, string?, bool>)string.Equals).Method;

    private static Type GetNullableIntegralType(Type integralType) => Type.GetTypeCode(integralType) switch
    {
        TypeCode.SByte => typeof(sbyte?),
        TypeCode.Byte => typeof(byte?),
        TypeCode.Int16 => typeof(short?),
        TypeCode.UInt16 => typeof(ushort?),
        TypeCode.Int32 => typeof(int?),
        TypeCode.UInt32 => typeof(uint?),
        TypeCode.Int64 => typeof(long?),
        TypeCode.UInt64 => typeof(ulong?),
        _ => typeof(int?)
    };
}
