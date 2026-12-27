// Copyright © Erickson Lopez. MIT License.
using System.Collections.Generic;
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.Builders.Bulk.Operations;
using EricksonLopez.SqlBuilder.MySql;

namespace EricksonLopez.SqlBuilder.MariaDb;

/// <summary>
/// Provides AOT-optimized SQL rendering for MariaDB.
/// </summary>
/// <remarks>
/// Inherits from <see cref="MySqlRenderer"/>. MariaDB uses the same bulk operation
/// strategy as MySQL (via <c>MySqlConnector</c>), so all bulk methods delegate to
/// the MySQL renderer behavior.
/// </remarks>
public class MariaDbRenderer : MySqlRenderer
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MariaDbRenderer"/> class.
    /// </summary>
    /// <param name="compiler">The MariaDB compiler instance.</param>
    public MariaDbRenderer(ISqlCompiler compiler) : base(compiler)
    {
    }

    /// <summary>
    /// Throws <see cref="System.NotSupportedException"/> because AOT bulk insert for MariaDB uses <see cref="MySqlBatchStrategy"/>.
    /// </summary>
    /// <typeparam name="T">The type of the entities.</typeparam>
    /// <param name="entities">The collection of entities to insert.</param>
    /// <param name="rules">The column selection rules applied to the operation.</param>
    /// <param name="batchSize">The maximum number of entities to process per batch.</param>
    /// <returns>Does not return normally; always throws <see cref="System.NotSupportedException"/>.</returns>
    /// <exception cref="System.NotSupportedException">Always thrown; use <see cref="MySqlBatchStrategy"/> instead.</exception>
    public override BulkSqlResult RenderBulkInsert<T>(
        IEnumerable<T> entities, List<EricksonLopez.SqlBuilder.ColumnSelection.IColumnSelectionRule<T>> rules, int batchSize)
        => throw new System.NotSupportedException("AOT Bulk Insert for MariaDB should use MySqlBatchStrategy via EricksonLopez.SqlBuilder.MySql.Bulk (MySqlConnector is wire-compatible with MariaDB).");

    /// <summary>
    /// Throws <see cref="System.NotSupportedException"/> because AOT bulk update is not natively implemented for MariaDB.
    /// </summary>
    /// <typeparam name="T">The type of the entities.</typeparam>
    /// <param name="entities">The collection of entities to update.</param>
    /// <param name="rules">The column selection rules applied to the operation.</param>
    /// <param name="batchSize">The maximum number of entities to process per batch.</param>
    /// <returns>Does not return normally; always throws <see cref="System.NotSupportedException"/>.</returns>
    /// <exception cref="System.NotSupportedException">Always thrown because AOT bulk update is not supported for MariaDB.</exception>
    public override BulkSqlResult RenderBulkUpdate<T>(
        IEnumerable<T> entities, List<EricksonLopez.SqlBuilder.ColumnSelection.IColumnSelectionRule<T>> rules, int batchSize)
        => throw new System.NotSupportedException("AOT Bulk Update is not natively implemented for MariaDB.");

    /// <summary>
    /// Throws <see cref="System.NotSupportedException"/> because AOT bulk merge is not supported for MariaDB.
    /// </summary>
    /// <typeparam name="T">The type of the entities.</typeparam>
    /// <param name="entities">The collection of entities to merge.</param>
    /// <param name="rules">The column selection rules applied to the operation.</param>
    /// <param name="batchSize">The maximum number of entities to process per batch.</param>
    /// <returns>Does not return normally; always throws <see cref="System.NotSupportedException"/>.</returns>
    /// <exception cref="System.NotSupportedException">Always thrown because <c>MERGE</c> is not supported by MariaDB; use <c>OnConflict</c> instead.</exception>
    public override BulkSqlResult RenderBulkMerge<T>(
        IEnumerable<T> entities, List<EricksonLopez.SqlBuilder.ColumnSelection.IColumnSelectionRule<T>> rules, int batchSize)
        => throw new System.NotSupportedException("AOT Bulk Merge is not supported for MariaDB (use OnConflict).");

    /// <summary>
    /// Throws <see cref="System.NotSupportedException"/> because AOT bulk upsert is not yet implemented for MariaDB.
    /// </summary>
    /// <typeparam name="T">The type of the entities.</typeparam>
    /// <param name="entities">The collection of entities to upsert.</param>
    /// <param name="rules">The column selection rules applied to the operation.</param>
    /// <param name="batchSize">The maximum number of entities to process per batch.</param>
    /// <returns>Does not return normally; always throws <see cref="System.NotSupportedException"/>.</returns>
    /// <exception cref="System.NotSupportedException">Always thrown because AOT bulk upsert is not implemented for MariaDB.</exception>
    public override BulkSqlResult RenderBulkUpsert<T>(
        IEnumerable<T> entities, List<EricksonLopez.SqlBuilder.ColumnSelection.IColumnSelectionRule<T>> rules, int batchSize)
        => throw new System.NotSupportedException("AOT Bulk Upsert is not yet implemented for MariaDB.");

    /// <summary>
    /// Throws <see cref="System.NotSupportedException"/> because AOT bulk insert-ignore is not yet implemented for MariaDB.
    /// </summary>
    /// <typeparam name="T">The type of the entities.</typeparam>
    /// <param name="entities">The collection of entities to insert.</param>
    /// <param name="rules">The column selection rules applied to the operation.</param>
    /// <param name="batchSize">The maximum number of entities to process per batch.</param>
    /// <returns>Does not return normally; always throws <see cref="System.NotSupportedException"/>.</returns>
    /// <exception cref="System.NotSupportedException">Always thrown because AOT bulk insert-ignore is not implemented for MariaDB.</exception>
    public override BulkSqlResult RenderBulkInsertIgnore<T>(
        IEnumerable<T> entities, List<EricksonLopez.SqlBuilder.ColumnSelection.IColumnSelectionRule<T>> rules, int batchSize)
        => throw new System.NotSupportedException("AOT Bulk Insert Ignore is not yet implemented for MariaDB.");
}
