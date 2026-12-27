// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Dapper;
using EricksonLopez.Pagination;
using EricksonLopez.Pagination.Abstractions;
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Abstractions.Nodes;

namespace EricksonLopez.SqlBuilder.Dapper;

/// <summary>
/// Provides extension methods on <see cref="System.Data.IDbConnection"/> for executing paginated SQL queries.
/// </summary>
public static class DapperPaginationExtensions
{
    /// <summary>
    /// Executes a <see cref="SelectQuery{T}"/> with pagination, returning a <see cref="PagedList{T}"/>.
    /// If <paramref name="countTotal"/> is true, it will execute a separate COUNT query first.
    /// </summary>
    /// <typeparam name="T">The type of the returned items.</typeparam>
    /// <param name="connection">The database connection.</param>
    /// <param name="query">The base select query to paginate.</param>
    /// <param name="parameters">The pagination parameters (page number, page size).</param>
    /// <param name="countTotal">If <see langword="true"/>, executes a COUNT query to populate total count metadata.</param>
    /// <param name="transaction">An optional transaction.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains a <see cref="IPagedList{T}"/> with the requested page and optional total count.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The calculated row offset from <paramref name="parameters"/> exceeds <see cref="int.MaxValue"/>.</exception>
    public static async Task<IPagedList<T>> QueryPagedAsync<T>(
        this IDbConnection connection,
        SelectQuery<T> query,
        PaginationParameters parameters,
        bool countTotal = true,
        IDbTransaction? transaction = null,
        CancellationToken cancellationToken = default) where T : class, new()
    {
        if (countTotal)
        {
            var countNodes = query.Nodes.Where(n => n switch
            {
                SelectNode => false,
                ExpressionSelectNode => false,
                RawSelectNode => false,
                ScalarSubquerySelectNode => false,
                OrderByNode => false,
                RawOrderByNode => false,
                LimitOffsetNode => false,
                _ => true
            });

            var countQuery = query with { Nodes = ImmutableArray.CreateRange(countNodes) };
            countQuery = countQuery.RawSelect($"COUNT(*)");

            var count = await connection.QueryFirstOrDefaultAotAsync<long>(
                countQuery,
                reader => Convert.ToInt64(reader.GetValue(0), System.Globalization.CultureInfo.InvariantCulture),
                transaction,
                cancellationToken).ConfigureAwait(false);

            if (count == 0)
            {
                return PagedList<T>.Empty(parameters);
            }

            // Apply pagination to the original query
            long offsetLong = (long)(parameters.Page - 1) * parameters.PageSize;
            if (offsetLong > int.MaxValue)
            {
                throw new ArgumentOutOfRangeException(nameof(parameters), "Calculated pagination offset exceeds Int32.MaxValue.");
            }
            var pagedQuery = query.Limit(parameters.PageSize).Offset((int)offsetLong);

            var items = await connection.QueryAsync<T>(pagedQuery, transaction, cancellationToken).ConfigureAwait(false);

            return PagedList<T>.WithCount(items.ToList(), parameters, count);
        }
        else
        {
            // Fetch PageSize + 1 to check if there is a next page
            int fetchSize = checked(parameters.PageSize + 1);
            long offsetLong = (long)(parameters.Page - 1) * parameters.PageSize;
            if (offsetLong > int.MaxValue)
            {
                throw new ArgumentOutOfRangeException(nameof(parameters), "Calculated pagination offset exceeds Int32.MaxValue.");
            }

            var pagedQuery = query.Limit(fetchSize).Offset((int)offsetLong);

            var items = (await connection.QueryAsync<T>(pagedQuery, transaction, cancellationToken).ConfigureAwait(false)).ToList();

            bool hasNextPage = items.Count > parameters.PageSize;
            if (hasNextPage)
            {
                items.RemoveAt(parameters.PageSize);
            }

            return PagedList<T>.WithoutCount(items, parameters, hasNextPage);
        }
    }
}







