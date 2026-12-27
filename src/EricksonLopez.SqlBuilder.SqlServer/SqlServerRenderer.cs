// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.Builders.Bulk.Operations;

namespace EricksonLopez.SqlBuilder.SqlServer;

/// <summary>
/// Provides AOT-optimized SQL rendering for SQL Server.
/// </summary>
public class SqlServerRenderer : AotSqlRendererBase
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SqlServerRenderer"/> class.
    /// </summary>
    /// <param name="compiler">The compiler associated with this renderer.</param>
    public SqlServerRenderer(ISqlCompiler compiler) : base(compiler)
    {
    }

    /// <summary>
    /// Throws <see cref="System.NotSupportedException"/> because AOT bulk insert for SQL Server uses <see cref="SqlBulkCopyStrategy"/>.
    /// </summary>
    /// <typeparam name="T">The type of the entities.</typeparam>
    /// <param name="entities">The collection of entities to insert.</param>
    /// <param name="rules">The column selection rules applied to the operation.</param>
    /// <param name="batchSize">The maximum number of entities to process per batch.</param>
    /// <returns>Does not return normally; always throws <see cref="System.NotSupportedException"/>.</returns>
    /// <exception cref="System.NotSupportedException">Always thrown; use <see cref="SqlBulkCopyStrategy"/> instead.</exception>
    public override BulkSqlResult RenderBulkInsert<T>(
        IEnumerable<T> entities, List<EricksonLopez.SqlBuilder.ColumnSelection.IColumnSelectionRule<T>> rules, int batchSize)
        => throw new System.NotSupportedException("AOT Bulk Insert for SQL Server should use SqlBulkCopyStrategy via EricksonLopez.SqlBuilder.SqlServer.Bulk.");

    /// <summary>
    /// Throws <see cref="System.NotSupportedException"/> because AOT bulk update is not natively supported via this renderer for SQL Server.
    /// </summary>
    /// <typeparam name="T">The type of the entities.</typeparam>
    /// <param name="entities">The collection of entities to update.</param>
    /// <param name="rules">The column selection rules applied to the operation.</param>
    /// <param name="batchSize">The maximum number of entities to process per batch.</param>
    /// <returns>Does not return normally; always throws <see cref="System.NotSupportedException"/>.</returns>
    /// <exception cref="System.NotSupportedException">Always thrown because AOT bulk update is not supported via this renderer for SQL Server.</exception>
    public override BulkSqlResult RenderBulkUpdate<T>(
        IEnumerable<T> entities, List<EricksonLopez.SqlBuilder.ColumnSelection.IColumnSelectionRule<T>> rules, int batchSize)
        => throw new System.NotSupportedException("AOT Bulk Update is not natively supported for SQL Server via AotSqlRenderer.");

    /// <summary>
    /// Throws <see cref="System.NotSupportedException"/> because AOT bulk merge is not supported via this renderer for SQL Server.
    /// </summary>
    /// <typeparam name="T">The type of the entities.</typeparam>
    /// <param name="entities">The collection of entities to merge.</param>
    /// <param name="rules">The column selection rules applied to the operation.</param>
    /// <param name="batchSize">The maximum number of entities to process per batch.</param>
    /// <returns>Does not return normally; always throws <see cref="System.NotSupportedException"/>.</returns>
    /// <exception cref="System.NotSupportedException">Always thrown because AOT bulk merge is not supported via this renderer for SQL Server; use <see cref="SqlBulkMergeStrategy"/> instead.</exception>
    public override BulkSqlResult RenderBulkMerge<T>(
        IEnumerable<T> entities, List<EricksonLopez.SqlBuilder.ColumnSelection.IColumnSelectionRule<T>> rules, int batchSize)
        => throw new System.NotSupportedException("AOT Bulk Merge is not supported for SQL Server (see ADR-025).");

    /// <summary>
    /// Throws <see cref="System.NotSupportedException"/> because AOT bulk upsert is not supported for SQL Server.
    /// </summary>
    /// <typeparam name="T">The type of the entities.</typeparam>
    /// <param name="entities">The collection of entities to upsert.</param>
    /// <param name="rules">The column selection rules applied to the operation.</param>
    /// <param name="batchSize">The maximum number of entities to process per batch.</param>
    /// <returns>Does not return normally; always throws <see cref="System.NotSupportedException"/>.</returns>
    /// <exception cref="System.NotSupportedException">Always thrown because AOT bulk upsert is not supported for SQL Server.</exception>
    public override BulkSqlResult RenderBulkUpsert<T>(
        IEnumerable<T> entities, List<EricksonLopez.SqlBuilder.ColumnSelection.IColumnSelectionRule<T>> rules, int batchSize)
        => throw new System.NotSupportedException("AOT Bulk Upsert is not supported for SQL Server.");

    /// <summary>
    /// Throws <see cref="System.NotSupportedException"/> because AOT bulk insert-ignore is not supported for SQL Server.
    /// </summary>
    /// <typeparam name="T">The type of the entities.</typeparam>
    /// <param name="entities">The collection of entities to insert.</param>
    /// <param name="rules">The column selection rules applied to the operation.</param>
    /// <param name="batchSize">The maximum number of entities to process per batch.</param>
    /// <returns>Does not return normally; always throws <see cref="System.NotSupportedException"/>.</returns>
    /// <exception cref="System.NotSupportedException">Always thrown because AOT bulk insert-ignore is not supported for SQL Server.</exception>
    public override BulkSqlResult RenderBulkInsertIgnore<T>(
        IEnumerable<T> entities, List<EricksonLopez.SqlBuilder.ColumnSelection.IColumnSelectionRule<T>> rules, int batchSize)
        => throw new System.NotSupportedException("AOT Bulk Insert Ignore is not supported for SQL Server.");

    internal override void AppendInsertOutputClause(CompilationContext context)
    {
        context.Sql.Append(" OUTPUT INSERTED.*");
    }

    internal override void AppendUpdateOutputClause(CompilationContext context)
    {
        context.Sql.Append(" OUTPUT INSERTED.*");
    }
}


