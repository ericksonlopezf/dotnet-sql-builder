// Copyright © Erickson Lopez. MIT License.
using System.Collections.Generic;
using EricksonLopez.SqlBuilder.Abstractions.Metadata;
using EricksonLopez.SqlBuilder.ColumnSelection;

namespace EricksonLopez.SqlBuilder.Builders.Bulk.Operations;

/// <summary>
/// Represents a bulk insert operation.
/// </summary>
/// <typeparam name="T">The entity type implementing static metadata.</typeparam>
internal sealed class BulkInsertOperation<T> : IBulkOperation<T> where T : IStaticEntityMetadata<T>
{
    private readonly IEnumerable<T> _entities;
    private readonly List<IColumnSelectionRule<T>> _rules;
    private readonly int _batchSize;

    public BulkInsertOperation(IEnumerable<T> entities, List<IColumnSelectionRule<T>> rules, int batchSize)
    {
        _entities = entities;
        _rules = rules;
        _batchSize = batchSize;
    }

    internal IEnumerable<T> Entities => _entities;

    internal List<IColumnSelectionRule<T>> Rules => _rules;

    internal int BatchSize => _batchSize;

    public BulkSqlResult Build(ISqlRenderer dialect)
    {
        return dialect.RenderBulkInsert(_entities, _rules, _batchSize);
    }
}
