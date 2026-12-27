// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.Abstractions.Metadata;
using EricksonLopez.SqlBuilder.Builders.Bulk;
using EricksonLopez.SqlBuilder.Builders.Bulk.Operations;
using EricksonLopez.SqlBuilder.ColumnSelection;
using EricksonLopez.SqlBuilder.ColumnSelection.Rules;
using EricksonLopez.SqlBuilder.Oracle;
using NSubstitute;
using Oracle.ManagedDataAccess.Client;
using Xunit;

namespace EricksonLopez.SqlBuilder.Oracle.Tests;

public class OracleBulkCopyStrategyTests
{
    private sealed class BulkTestEntity : IStaticEntityMetadata<BulkTestEntity>
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        public decimal Amount { get; set; }
        public string? ComputedFullName { get; set; }

        public static string TableName => "BULK_TEST_ENTITIES";
        public static int ColumnCount => 4;

        public static ReadOnlySpan<ColumnMetadata> GetColumns() => new[]
        {
            new ColumnMetadata(0, "ID", ColumnFlags.PrimaryKey | ColumnFlags.Identity),
            new ColumnMetadata(1, "NAME", ColumnFlags.Nullable),
            new ColumnMetadata(2, "AMOUNT", ColumnFlags.None),
            new ColumnMetadata(3, "COMPUTED_FULL_NAME", ColumnFlags.Computed)
        };

        public static bool IsNull(BulkTestEntity entity, int columnIndex) => columnIndex switch
        {
            1 => entity.Name is null,
            3 => entity.ComputedFullName is null,
            _ => false
        };

        public static bool IsDefault(BulkTestEntity entity, int columnIndex) => columnIndex switch
        {
            0 => entity.Id == 0,
            1 => entity.Name is null,
            2 => entity.Amount == 0m,
            3 => entity.ComputedFullName is null,
            _ => false
        };

        public static bool AreEqual(BulkTestEntity entity, BulkTestEntity snapshot, int columnIndex) => false;

        public static string GetColumnName(int columnIndex) => columnIndex switch
        {
            0 => "ID",
            1 => "NAME",
            2 => "AMOUNT",
            3 => "COMPUTED_FULL_NAME",
            _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))
        };

        public static string BindParameter(BulkTestEntity entity, int columnIndex, IParameterManager parameters) => columnIndex switch
        {
            0 => parameters.Add(entity.Id),
            1 => parameters.Add(entity.Name),
            2 => parameters.Add(entity.Amount),
            3 => parameters.Add(entity.ComputedFullName),
            _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))
        };

        public static void ExtractColumnArrays(ReadOnlySpan<BulkTestEntity> entities, ReadOnlySpan<bool> activeColumns, IParameterManager parameters)
        {
        }

        public static Func<IDataReader, BulkTestEntity> GetReaderParser() => _ => new BulkTestEntity();

        public static BulkTestEntity FromReader(IDataReader reader) => new BulkTestEntity();
    }

    private sealed class ZeroColumnEntity : IStaticEntityMetadata<ZeroColumnEntity>
    {
        public static string TableName => "EMPTY_TABLE";
        public static int ColumnCount => 0;
        public static ReadOnlySpan<ColumnMetadata> GetColumns() => ReadOnlySpan<ColumnMetadata>.Empty;
        public static bool IsNull(ZeroColumnEntity entity, int columnIndex) => false;
        public static bool IsDefault(ZeroColumnEntity entity, int columnIndex) => false;
        public static bool AreEqual(ZeroColumnEntity entity, ZeroColumnEntity snapshot, int columnIndex) => false;
        public static string GetColumnName(int columnIndex) => string.Empty;
        public static string BindParameter(ZeroColumnEntity entity, int columnIndex, IParameterManager parameters) => string.Empty;
        public static void ExtractColumnArrays(ReadOnlySpan<ZeroColumnEntity> entities, ReadOnlySpan<bool> activeColumns, IParameterManager parameters) { }
        public static Func<IDataReader, ZeroColumnEntity> GetReaderParser() => _ => new ZeroColumnEntity();
        public static ZeroColumnEntity FromReader(IDataReader reader) => new ZeroColumnEntity();
    }

    [Fact]
    public async Task BulkInsertAsync_NullOracleConnection_ThrowsArgumentNullException()
    {
        OracleConnection? connection = null;
        var entities = new[] { new BulkTestEntity { Id = 1, Name = "Alpha", Amount = 10m } };

        var act = () => OracleBulkCopyStrategy.BulkInsertAsync(connection!, entities);

        await act.Should().ThrowAsync<ArgumentNullException>()
            .WithParameterName("connection");
    }

    [Fact]
    public async Task BulkInsertAsync_NullIdbConnection_ThrowsArgumentNullException()
    {
        IDbConnection? connection = null;
        var entities = new[] { new BulkTestEntity { Id = 1, Name = "Alpha", Amount = 10m } };

        var act = () => OracleBulkCopyStrategy.BulkInsertAsync(connection!, entities);

        await act.Should().ThrowAsync<ArgumentNullException>()
            .WithParameterName("connection");
    }

    [Fact]
    public async Task BulkInsertAsync_NullEntities_ThrowsArgumentNullException()
    {
        using var connection = new OracleConnection();
        IEnumerable<BulkTestEntity>? entities = null;

        var act = () => OracleBulkCopyStrategy.BulkInsertAsync(connection, entities!);

        await act.Should().ThrowAsync<ArgumentNullException>()
            .WithParameterName("entities");
    }

    [Fact]
    public async Task BulkInsertAsync_CanceledToken_ThrowsOperationCanceledException()
    {
        using var connection = new OracleConnection();
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var entities = new[] { new BulkTestEntity { Id = 1, Name = "Alpha", Amount = 10m } };

        var act = () => OracleBulkCopyStrategy.BulkInsertAsync(connection, entities, cancellationToken: cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task BulkInsertAsync_NonOracleConnection_ThrowsInvalidOperationException()
    {
        var nonOracleConn = Substitute.For<IDbConnection>();
        var entities = new[] { new BulkTestEntity { Id = 1, Name = "Alpha", Amount = 10m } };

        var act = () => OracleBulkCopyStrategy.BulkInsertAsync(nonOracleConn, entities);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*requires an OracleConnection.*");
    }

    [Fact]
    public async Task BulkInsertAsync_NonOracleTransaction_ThrowsInvalidOperationException()
    {
        using var oracleConn = new OracleConnection();
        var nonOracleTx = Substitute.For<IDbTransaction>();
        var entities = new[] { new BulkTestEntity { Id = 1, Name = "Alpha", Amount = 10m } };

        var act = () => OracleBulkCopyStrategy.BulkInsertAsync((IDbConnection)oracleConn, entities, transaction: nonOracleTx);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*requires an OracleTransaction.*");
    }

    [Fact]
    public async Task BulkInsertAsync_EmptyEntityList_ReturnsZeroRowsWithoutOpeningConnection()
    {
        using var connection = new OracleConnection();
        var emptyList = Array.Empty<BulkTestEntity>();

        var result = await OracleBulkCopyStrategy.BulkInsertAsync(connection, emptyList);

        result.RowsAffected.Should().Be(0);
        result.InsertedEntities.Should().BeEmpty();
        connection.State.Should().Be(ConnectionState.Closed);
    }

    [Fact]
    public async Task BulkInsertAsync_EmptyEnumerableViaIdbConnection_ReturnsZeroRows()
    {
        using var connection = new OracleConnection();
        IEnumerable<BulkTestEntity> emptyEnumerable = Enumerable.Empty<BulkTestEntity>().Where(_ => true);

        var result = await OracleBulkCopyStrategy.BulkInsertAsync((IDbConnection)connection, emptyEnumerable);

        result.RowsAffected.Should().Be(0);
        result.InsertedEntities.Should().BeEmpty();
    }

    [Fact]
    public void BulkInsert_NullOracleConnection_ThrowsArgumentNullException()
    {
        OracleConnection? connection = null;
        var entities = new[] { new BulkTestEntity { Id = 1, Name = "Alpha", Amount = 10m } };

        var act = () => OracleBulkCopyStrategy.BulkInsert(connection!, entities);

        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("connection");
    }

    [Fact]
    public void BulkInsert_NullIdbConnection_ThrowsArgumentNullException()
    {
        IDbConnection? connection = null;
        var entities = new[] { new BulkTestEntity { Id = 1, Name = "Alpha", Amount = 10m } };

        var act = () => OracleBulkCopyStrategy.BulkInsert(connection!, entities);

        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("connection");
    }

    [Fact]
    public void BulkInsert_NullEntities_ThrowsArgumentNullException()
    {
        using var connection = new OracleConnection();
        IEnumerable<BulkTestEntity>? entities = null;

        var act = () => OracleBulkCopyStrategy.BulkInsert(connection, entities!);

        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("entities");
    }

    [Fact]
    public void BulkInsert_NonOracleConnection_ThrowsInvalidOperationException()
    {
        var nonOracleConn = Substitute.For<IDbConnection>();
        var entities = new[] { new BulkTestEntity { Id = 1, Name = "Alpha", Amount = 10m } };

        var act = () => OracleBulkCopyStrategy.BulkInsert(nonOracleConn, entities);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*requires an OracleConnection.*");
    }

    [Fact]
    public void BulkInsert_NonOracleTransaction_ThrowsInvalidOperationException()
    {
        using var oracleConn = new OracleConnection();
        var nonOracleTx = Substitute.For<IDbTransaction>();
        var entities = new[] { new BulkTestEntity { Id = 1, Name = "Alpha", Amount = 10m } };

        var act = () => OracleBulkCopyStrategy.BulkInsert((IDbConnection)oracleConn, entities, transaction: nonOracleTx);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*requires an OracleTransaction.*");
    }

    [Fact]
    public void BulkInsert_EmptyEntityList_ReturnsZeroRowsWithoutOpeningConnection()
    {
        using var connection = new OracleConnection();
        var emptyList = new List<BulkTestEntity>();

        var result = OracleBulkCopyStrategy.BulkInsert(connection, emptyList);

        result.RowsAffected.Should().Be(0);
        result.InsertedEntities.Should().BeEmpty();
        connection.State.Should().Be(ConnectionState.Closed);
    }

    [Fact]
    public void BulkInsert_EmptyEnumerableViaIdbConnection_ReturnsZeroRows()
    {
        using var connection = new OracleConnection();
        IEnumerable<BulkTestEntity> emptyEnumerable = Enumerable.Empty<BulkTestEntity>().Where(_ => true);

        var result = OracleBulkCopyStrategy.BulkInsert((IDbConnection)connection, emptyEnumerable);

        result.RowsAffected.Should().Be(0);
        result.InsertedEntities.Should().BeEmpty();
    }

    [Fact]
    public void ExecuteBulkCopy_NullOperation_ThrowsArgumentNullException()
    {
        IBulkOperation<BulkTestEntity>? operation = null;
        using var connection = new OracleConnection();

        var act = () => operation!.ExecuteBulkCopy(connection, "BULK_TEST_ENTITIES");

        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("operation");
    }

    [Fact]
    public void ExecuteBulkCopy_NullConnection_ThrowsArgumentNullException()
    {
        var operation = Sql.Bulk(new[] { new BulkTestEntity { Id = 1, Name = "Alpha" } }).Insert();
        OracleConnection? connection = null;

        var act = () => operation.ExecuteBulkCopy(connection!, "BULK_TEST_ENTITIES");

        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("connection");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ExecuteBulkCopy_NullOrWhitespaceDestinationTable_ThrowsArgumentException(string? tableName)
    {
        var operation = Sql.Bulk(new[] { new BulkTestEntity { Id = 1, Name = "Alpha" } }).Insert();
        using var connection = new OracleConnection();

        var act = () => operation.ExecuteBulkCopy(connection, tableName!);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void ExecuteBulkCopy_UnsupportedBulkOperationType_ThrowsNotSupportedException()
    {
        var entities = new[] { new BulkTestEntity { Id = 1, Name = "Alpha" } };
        using var connection = new OracleConnection();

        var updateOp = Sql.Bulk(entities).Update();
        var mergeOp = Sql.Bulk(entities).Merge();
        var upsertOp = Sql.Bulk(entities).Upsert();
        var insertIgnoreOp = Sql.Bulk(entities).InsertIgnore();

        Action actUpdate = () => updateOp.ExecuteBulkCopy(connection, "BULK_TEST_ENTITIES");
        Action actMerge = () => mergeOp.ExecuteBulkCopy(connection, "BULK_TEST_ENTITIES");
        Action actUpsert = () => upsertOp.ExecuteBulkCopy(connection, "BULK_TEST_ENTITIES");
        Action actInsertIgnore = () => insertIgnoreOp.ExecuteBulkCopy(connection, "BULK_TEST_ENTITIES");

        actUpdate.Should().Throw<NotSupportedException>().WithMessage("*only supports bulk insert operations*");
        actMerge.Should().Throw<NotSupportedException>().WithMessage("*only supports bulk insert operations*");
        actUpsert.Should().Throw<NotSupportedException>().WithMessage("*only supports bulk insert operations*");
        actInsertIgnore.Should().Throw<NotSupportedException>().WithMessage("*only supports bulk insert operations*");
    }

    [Fact]
    public void ExecuteBulkCopy_EmptyInsertOperation_ReturnsWithoutOpeningConnection()
    {
        var emptyEntities = Array.Empty<BulkTestEntity>();
        var insertOp = Sql.Bulk(emptyEntities).WithBatchSize(500).Insert();
        using var connection = new OracleConnection();

        insertOp.ExecuteBulkCopy(connection, "BULK_TEST_ENTITIES");

        connection.State.Should().Be(ConnectionState.Closed);
    }

    [Fact]
    public void BuildActiveColumnNames_DefaultOptions_ExcludesIdentityAndComputedColumns()
    {
        var columns = BulkTestEntity.GetColumns();

        var active = OracleBulkCopyStrategy.BuildActiveColumnNames(columns, BulkOptions.Default);

        active.Should().Equal("NAME", "AMOUNT");
    }

    [Fact]
    public void BuildActiveColumnNames_ReturnIdentitiesTrue_IncludesIdentityAndExcludesComputedColumns()
    {
        var columns = BulkTestEntity.GetColumns();
        var options = new BulkOptions { ReturnIdentities = true };

        var active = OracleBulkCopyStrategy.BuildActiveColumnNames(columns, options);

        active.Should().Equal("ID", "NAME", "AMOUNT");
    }

    [Fact]
    public void BuildActiveColumnNames_NullOptions_ThrowsArgumentNullException()
    {
        var act = () => OracleBulkCopyStrategy.BuildActiveColumnNames(BulkTestEntity.GetColumns(), null!);

        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("options");
    }

    [Fact]
    public void BuildActiveColumnNamesFromRules_WithExcludeGeneratedAndOnlyRules_FiltersColumnsCorrectly()
    {
        var sample = new BulkTestEntity { Id = 10, Name = "Test", Amount = 99.5m };
        var rules = new List<IColumnSelectionRule<BulkTestEntity>>
        {
            new ExcludeGeneratedRule<BulkTestEntity>(),
            new OnlyColumnsRule<BulkTestEntity>(new[] { 1, 2, 3 })
        };

        var active = OracleBulkCopyStrategy.BuildActiveColumnNamesFromRules(sample, rules);

        active.Should().Equal("NAME", "AMOUNT");
    }

    [Fact]
    public void BuildActiveColumnNamesFromRules_WithIgnoreNullsRule_ExcludesNullColumnsOnSampleEntity()
    {
        var sampleWithNullName = new BulkTestEntity { Id = 10, Name = null, Amount = 99.5m };
        var rules = new List<IColumnSelectionRule<BulkTestEntity>>
        {
            new ExcludeGeneratedRule<BulkTestEntity>(),
            new IgnoreNullsRule<BulkTestEntity>()
        };

        var active = OracleBulkCopyStrategy.BuildActiveColumnNamesFromRules(sampleWithNullName, rules);

        active.Should().Equal("AMOUNT");
    }

    [Fact]
    public void BuildActiveColumnNamesFromRules_ZeroColumnEntity_ReturnsEmptyList()
    {
        var sample = new ZeroColumnEntity();
        var rules = new List<IColumnSelectionRule<ZeroColumnEntity>>();

        var active = OracleBulkCopyStrategy.BuildActiveColumnNamesFromRules(sample, rules);

        active.Should().BeEmpty();
    }

    [Fact]
    public void BuildActiveColumnNames_GeneratedAlwaysOnlyColumn_IsExcludedRegardlessOfReturnIdentities()
    {
        ReadOnlySpan<ColumnMetadata> columns = new[]
        {
            new ColumnMetadata(0, "ID", ColumnFlags.PrimaryKey | ColumnFlags.Identity),
            new ColumnMetadata(1, "GENERATED_TOKEN", ColumnFlags.GeneratedAlways),
            new ColumnMetadata(2, "NAME", ColumnFlags.None),
            new ColumnMetadata(3, "VIRTUAL_COL", ColumnFlags.Computed)
        };

        var defaultActive = OracleBulkCopyStrategy.BuildActiveColumnNames(columns, BulkOptions.Default);
        var returnIdsActive = OracleBulkCopyStrategy.BuildActiveColumnNames(columns, new BulkOptions { ReturnIdentities = true });

        defaultActive.Should().Equal("NAME");
        returnIdsActive.Should().Equal("ID", "NAME");
    }

    [Fact]
    public void BuildActiveColumnNamesFromRules_NullRules_ThrowsArgumentNullException()
    {
        var sample = new BulkTestEntity();

        var act = () => OracleBulkCopyStrategy.BuildActiveColumnNamesFromRules(sample, null!);

        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("rules");
    }

    [Fact]
    public void BuildActiveColumnNamesFromRules_BatchOverload_NullEntitiesOrRules_ThrowsArgumentNullException()
    {
        IList<BulkTestEntity>? nullEntities = null;
        var validEntities = new List<BulkTestEntity> { new BulkTestEntity(), new BulkTestEntity() };
        var rules = new List<IColumnSelectionRule<BulkTestEntity>>();

        Action actNullEntities = () => OracleBulkCopyStrategy.BuildActiveColumnNamesFromRules(nullEntities!, rules);
        Action actNullRules = () => OracleBulkCopyStrategy.BuildActiveColumnNamesFromRules(validEntities, null!);

        actNullEntities.Should().Throw<ArgumentNullException>().WithParameterName("entities");
        actNullRules.Should().Throw<ArgumentNullException>().WithParameterName("rules");
    }

    [Fact]
    public void BuildActiveColumnNamesFromRules_BatchOverload_EmptyOrSingleOrZeroColumnList_ReturnsExpectedColumns()
    {
        var rules = new List<IColumnSelectionRule<BulkTestEntity>> { new ExcludeGeneratedRule<BulkTestEntity>() };

        var emptyResult = OracleBulkCopyStrategy.BuildActiveColumnNamesFromRules(Array.Empty<BulkTestEntity>(), rules);
        var singleResult = OracleBulkCopyStrategy.BuildActiveColumnNamesFromRules(
            new[] { new BulkTestEntity { Id = 1, Name = "Single", Amount = 10m } },
            rules);
        var zeroColResult = OracleBulkCopyStrategy.BuildActiveColumnNamesFromRules(
            new[] { new ZeroColumnEntity(), new ZeroColumnEntity() },
            new List<IColumnSelectionRule<ZeroColumnEntity>>());

        emptyResult.Should().BeEmpty();
        singleResult.Should().Equal("NAME", "AMOUNT");
        zeroColResult.Should().BeEmpty();
    }

    [Fact]
    public void BuildActiveColumnNamesFromRules_HeterogeneousBatchWithIgnoreNulls_PreservesColumnNonNullOnLaterEntity()
    {
        var entities = new List<BulkTestEntity>
        {
            new BulkTestEntity { Id = 1, Name = null, Amount = 10m, ComputedFullName = null },
            new BulkTestEntity { Id = 2, Name = "Beta", Amount = 20m, ComputedFullName = null }
        };
        var rules = new List<IColumnSelectionRule<BulkTestEntity>>
        {
            new ExcludeGeneratedRule<BulkTestEntity>(),
            new IgnoreNullsRule<BulkTestEntity>()
        };

        var active = OracleBulkCopyStrategy.BuildActiveColumnNamesFromRules(entities, rules);

        active.Should().Equal("NAME", "AMOUNT");
    }

    [Fact]
    public void BuildActiveColumnNamesFromRules_BatchWhereColumnIsNullOnAllEntities_ExcludesNullColumn()
    {
        var entities = new List<BulkTestEntity>
        {
            new BulkTestEntity { Id = 1, Name = null, Amount = 10m },
            new BulkTestEntity { Id = 2, Name = null, Amount = 20m }
        };
        var rules = new List<IColumnSelectionRule<BulkTestEntity>>
        {
            new ExcludeGeneratedRule<BulkTestEntity>(),
            new IgnoreNullsRule<BulkTestEntity>()
        };

        var active = OracleBulkCopyStrategy.BuildActiveColumnNamesFromRules(entities, rules);

        active.Should().Equal("AMOUNT");
    }

    [Fact]
    public void BuildTransactionalInsertSql_ValidAndInvalidInputs_EscapesSchemaAndGuardsEmpty()
    {
        Action nullTable = () => OracleBulkCopyStrategy.BuildTransactionalInsertSql(" ", new[] { "id" });
        nullTable.Should().Throw<ArgumentException>();

        Action nullCols = () => OracleBulkCopyStrategy.BuildTransactionalInsertSql("users", null!);
        nullCols.Should().Throw<ArgumentNullException>();

        Action emptyCols = () => OracleBulkCopyStrategy.BuildTransactionalInsertSql("users", Array.Empty<string>());
        emptyCols.Should().Throw<InvalidOperationException>().WithMessage("*At least one active column is required*");

        var simpleSql = OracleBulkCopyStrategy.BuildTransactionalInsertSql("users", new[] { "id", "full\"name" });
        simpleSql.Should().Be("INSERT INTO \"USERS\" (\"ID\", \"FULL\"\"NAME\") VALUES (:p0, :p1)");

        var schemaSql = OracleBulkCopyStrategy.BuildTransactionalInsertSql("hr.user\"s", new[] { ".col\"x", "u.name" });
        schemaSql.Should().Be("INSERT INTO \"HR\".\"USER\"\"S\" (\"\".\"COL\"\"X\", \"U\".\"NAME\") VALUES (:p0, :p1)");
    }

    [Fact]
    public void BuildActiveColumnNamesFromRules_SingleEntityZeroColumns_ReturnsEmpty()
    {
        var rules = new List<IColumnSelectionRule<ZeroColumnEntity>>();
        OracleBulkCopyStrategy.BuildActiveColumnNamesFromRules(new ZeroColumnEntity(), rules).Should().BeEmpty();
        OracleBulkCopyStrategy.BuildActiveColumnNamesFromRules(new[] { new ZeroColumnEntity() }, rules).Should().BeEmpty();
        Action nullRules = () => OracleBulkCopyStrategy.BuildActiveColumnNamesFromRules(new BulkTestEntity(), null!);
        nullRules.Should().Throw<ArgumentNullException>().WithParameterName("rules");
    }

    [Fact]
    public async Task BulkInsert_CancellationNonEnumeratedIListAndMismatchedTransaction_GuardsBranches()
    {
        using var conn = new OracleConnection();
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        Func<Task> canceledAct = async () => await OracleBulkCopyStrategy.BulkInsertAsync(conn, Array.Empty<BulkTestEntity>(), cancellationToken: cts.Token);
        await canceledAct.Should().ThrowAsync<OperationCanceledException>();

        var nonCopyableSingle = new NonEnumeratingSingleItemIList<BulkTestEntity>(new BulkTestEntity { Id = 1, Name = "Single" });
        Action syncNonCopy = () => OracleBulkCopyStrategy.BulkInsert(conn, nonCopyableSingle);
        syncNonCopy.Should().Throw<InvalidOperationException>().Which.Message.Should().NotContain("IList_MustNotCopy");
        Func<Task> asyncNonCopy = async () => await OracleBulkCopyStrategy.BulkInsertAsync(conn, nonCopyableSingle);
        (await asyncNonCopy.Should().ThrowAsync<InvalidOperationException>()).Which.Message.Should().NotContain("IList_MustNotCopy");

        var foreignTx = (OracleTransaction)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(OracleTransaction));
        Action syncTxMismatch = () => OracleBulkCopyStrategy.BulkInsert(conn, new[] { new BulkTestEntity { Id = 1 } }, transaction: foreignTx);
        syncTxMismatch.Should().Throw<InvalidOperationException>().WithMessage("*does not belong to the specified OracleConnection*");

        Func<Task> asyncTxMismatch = async () => await OracleBulkCopyStrategy.BulkInsertAsync(conn, new[] { new BulkTestEntity { Id = 1 } }, transaction: foreignTx);
        await asyncTxMismatch.Should().ThrowAsync<InvalidOperationException>().WithMessage("*does not belong to the specified OracleConnection*");
    }

    private sealed class NonEnumeratingSingleItemIList<T>(T item) : IList<T>
    {
        public T this[int index] { get => index == 0 ? item : throw new ArgumentOutOfRangeException(nameof(index)); set => throw new NotSupportedException(); }
        public int Count => 1;
        public bool IsReadOnly => true;
        public void Add(T value) => throw new NotSupportedException();
        public void Clear() => throw new NotSupportedException();
        public bool Contains(T value) => false;
        public void CopyTo(T[] array, int arrayIndex) => throw new InvalidOperationException("IList_MustNotCopy");
        public IEnumerator<T> GetEnumerator() => throw new InvalidOperationException("IList_MustNotCopy");
        public int IndexOf(T value) => -1;
        public void Insert(int index, T value) => throw new NotSupportedException();
        public bool Remove(T value) => false;
        public void RemoveAt(int index) => throw new NotSupportedException();
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }
}

