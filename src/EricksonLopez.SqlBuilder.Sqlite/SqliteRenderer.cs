// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.Builders.Bulk.Operations;

namespace EricksonLopez.SqlBuilder.Sqlite;

/// <summary>
/// Provides AOT-optimized SQL rendering for SQLite.
/// </summary>
public class SqliteRenderer : AotSqlRendererBase
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SqliteRenderer"/> class.
    /// </summary>
    /// <param name="compiler">The compiler associated with this renderer.</param>
    public SqliteRenderer(ISqlCompiler compiler) : base(compiler)
    {
    }

    /// <summary>
    /// Throws <see cref="System.NotSupportedException"/> because AOT bulk insert is not natively supported for SQLite.
    /// </summary>
    /// <typeparam name="T">The type of the entities.</typeparam>
    /// <param name="entities">The collection of entities to insert.</param>
    /// <param name="rules">The column selection rules applied to the operation.</param>
    /// <param name="batchSize">The maximum number of entities to process per batch.</param>
    /// <returns>Does not return normally; always throws <see cref="System.NotSupportedException"/>.</returns>
    /// <exception cref="System.NotSupportedException">Always thrown because AOT bulk insert is not supported natively for SQLite.</exception>
    public override BulkSqlResult RenderBulkInsert<T>(
        IEnumerable<T> entities, List<EricksonLopez.SqlBuilder.ColumnSelection.IColumnSelectionRule<T>> rules, int batchSize)
        => throw new System.NotSupportedException("AOT Bulk Insert is not supported natively for SQLite.");

    /// <summary>
    /// Throws <see cref="System.NotSupportedException"/> because AOT bulk update is not natively supported for SQLite.
    /// </summary>
    /// <typeparam name="T">The type of the entities.</typeparam>
    /// <param name="entities">The collection of entities to update.</param>
    /// <param name="rules">The column selection rules applied to the operation.</param>
    /// <param name="batchSize">The maximum number of entities to process per batch.</param>
    /// <returns>Does not return normally; always throws <see cref="System.NotSupportedException"/>.</returns>
    /// <exception cref="System.NotSupportedException">Always thrown because AOT bulk update is not supported natively for SQLite.</exception>
    public override BulkSqlResult RenderBulkUpdate<T>(
        IEnumerable<T> entities, List<EricksonLopez.SqlBuilder.ColumnSelection.IColumnSelectionRule<T>> rules, int batchSize)
        => throw new System.NotSupportedException("AOT Bulk Update is not supported natively for SQLite.");

    /// <summary>
    /// Throws <see cref="System.NotSupportedException"/> because AOT bulk merge is not supported for SQLite.
    /// </summary>
    /// <typeparam name="T">The type of the entities.</typeparam>
    /// <param name="entities">The collection of entities to merge.</param>
    /// <param name="rules">The column selection rules applied to the operation.</param>
    /// <param name="batchSize">The maximum number of entities to process per batch.</param>
    /// <returns>Does not return normally; always throws <see cref="System.NotSupportedException"/>.</returns>
    /// <exception cref="System.NotSupportedException">Always thrown because <c>MERGE</c> is not supported by SQLite; use <c>OnConflict</c> instead.</exception>
    public override BulkSqlResult RenderBulkMerge<T>(
        IEnumerable<T> entities, List<EricksonLopez.SqlBuilder.ColumnSelection.IColumnSelectionRule<T>> rules, int batchSize)
        => throw new System.NotSupportedException("AOT Bulk Merge is not supported for SQLite (use OnConflict).");

    /// <summary>
    /// Throws <see cref="System.NotSupportedException"/> because AOT bulk upsert is not yet implemented for SQLite.
    /// </summary>
    /// <typeparam name="T">The type of the entities.</typeparam>
    /// <param name="entities">The collection of entities to upsert.</param>
    /// <param name="rules">The column selection rules applied to the operation.</param>
    /// <param name="batchSize">The maximum number of entities to process per batch.</param>
    /// <returns>Does not return normally; always throws <see cref="System.NotSupportedException"/>.</returns>
    /// <exception cref="System.NotSupportedException">Always thrown because AOT bulk upsert is not implemented for SQLite.</exception>
    public override BulkSqlResult RenderBulkUpsert<T>(
        IEnumerable<T> entities, List<EricksonLopez.SqlBuilder.ColumnSelection.IColumnSelectionRule<T>> rules, int batchSize)
        => throw new System.NotSupportedException("AOT Bulk Upsert is not yet implemented for SQLite.");

    /// <summary>
    /// Throws <see cref="System.NotSupportedException"/> because AOT bulk insert-ignore is not yet implemented for SQLite.
    /// </summary>
    /// <typeparam name="T">The type of the entities.</typeparam>
    /// <param name="entities">The collection of entities to insert.</param>
    /// <param name="rules">The column selection rules applied to the operation.</param>
    /// <param name="batchSize">The maximum number of entities to process per batch.</param>
    /// <returns>Does not return normally; always throws <see cref="System.NotSupportedException"/>.</returns>
    /// <exception cref="System.NotSupportedException">Always thrown because AOT bulk insert-ignore is not implemented for SQLite.</exception>
    public override BulkSqlResult RenderBulkInsertIgnore<T>(
        IEnumerable<T> entities, List<EricksonLopez.SqlBuilder.ColumnSelection.IColumnSelectionRule<T>> rules, int batchSize)
        => throw new System.NotSupportedException("AOT Bulk Insert Ignore is not yet implemented for SQLite.");

    internal override void AppendInsertReturningClause(CompilationContext context)
    {
        context.Sql.Append(" RETURNING *");
    }

    internal override void AppendUpdateReturningClause(CompilationContext context)
    {
        context.Sql.Append(" RETURNING *");
    }
}


