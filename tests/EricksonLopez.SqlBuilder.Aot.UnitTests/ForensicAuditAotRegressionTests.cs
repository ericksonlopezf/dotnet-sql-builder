// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.Aot;
using Microsoft.Data.Sqlite;
using Xunit;

namespace EricksonLopez.SqlBuilder.Aot.UnitTests;

public class ForensicAuditAotRegressionTests
{
    [Fact]
    public async Task EXEC028_QuerySingleAsync_OnProviderHonoringSingleRowBehavior_StillThrowsWhenTwoRowsExist()
    {
        // Providers like SqlClient/Npgsql honor CommandBehavior.SingleRow by truncating after 1 row,
        // which caused QuerySingleAsync to silently return row 1 instead of throwing when >1 rows matched!
        using var conn = new SingleRowHonoringFakeConnection(rowCount: 2);
        var sqlResult = new SqlResult("SELECT id FROM users", new Dictionary<string, object?>());

        Func<Task> act = async () => await AotQueryExecutor.QuerySingleAsync(conn, sqlResult, r => r.GetInt32(0));

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*more than one*");
    }

    [Fact]
    public async Task EXEC005_QueryScalarAsync_ConvertsSqliteInt64ToInt32ViaInvariantCulture()
    {
        await using var conn = new SqliteConnection("Data Source=:memory:");
        await conn.OpenAsync();

        // SQLite COUNT(*) returns Int64 (long), whereas callers routinely request QueryScalarAsync<int>!
        var sqlResult = new SqlResult("SELECT COUNT(*) FROM (SELECT 1 UNION ALL SELECT 2)", new Dictionary<string, object?>());

        var count = await AotQueryExecutor.QueryScalarAsync<int>(conn, sqlResult);

        count.Should().Be(2);

        var nullableCount = await AotQueryExecutor.QueryScalarAsync<int?>(conn, sqlResult);
        nullableCount.Should().Be(2);

        var expectedGuid = Guid.Parse("d3b07384-d113-4ec6-a7dd-e35f7a560f0d");
        var guidResult = new SqlResult("SELECT 'd3b07384-d113-4ec6-a7dd-e35f7a560f0d'", new Dictionary<string, object?>());
        var parsedGuid = await AotQueryExecutor.QueryScalarAsync<Guid>(conn, guidResult);
        parsedGuid.Should().Be(expectedGuid);

        var blobResult = new SqlResult("SELECT X'010203'", new Dictionary<string, object?>());
        var bytes = await AotQueryExecutor.QueryScalarAsync<byte[]>(conn, blobResult);
        bytes.Should().Equal(new byte[] { 1, 2, 3 });

        var rowVal = await AotQueryExecutor.QueryFirstOrDefaultUnconstrainedAsync(conn, sqlResult, r => r.GetInt32(0));
        rowVal.Should().Be(2);

        var emptyVal = await AotQueryExecutor.QueryFirstOrDefaultUnconstrainedAsync(
            conn,
            new SqlResult("SELECT 1 WHERE 1 = 0", new Dictionary<string, object?>()),
            r => r.GetInt32(0));
        emptyVal.Should().Be(0);

        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            AotQueryExecutor.QueryFirstOrDefaultUnconstrainedAsync<int>(null!, sqlResult, r => r.GetInt32(0)));
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            AotQueryExecutor.QueryFirstOrDefaultUnconstrainedAsync<int>(conn, null!, r => r.GetInt32(0)));
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            AotQueryExecutor.QueryFirstOrDefaultUnconstrainedAsync<int>(conn, sqlResult, null!));
    }

    private sealed class SingleRowHonoringFakeConnection : DbConnection
    {
        private readonly int _rowCount;
        public SingleRowHonoringFakeConnection(int rowCount) => _rowCount = rowCount;
        [AllowNull]
        public override string ConnectionString { get; set; } = string.Empty;
        public override string Database => "fake";
        public override string DataSource => "fake";
        public override string ServerVersion => "1.0";
        public override ConnectionState State => ConnectionState.Open;
        public override void ChangeDatabase(string databaseName) { }
        public override void Close() { }
        public override void Open() { }
        protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel) => throw new NotSupportedException();
        protected override DbCommand CreateDbCommand() => new SingleRowHonoringFakeCommand(_rowCount);
    }

    private sealed class SingleRowHonoringFakeCommand : DbCommand
    {
        private readonly int _rowCount;
        public SingleRowHonoringFakeCommand(int rowCount) => _rowCount = rowCount;
        [AllowNull]
        public override string CommandText { get; set; } = string.Empty;
        public override int CommandTimeout { get; set; }
        public override CommandType CommandType { get; set; }
        public override bool DesignTimeVisible { get; set; }
        public override UpdateRowSource UpdatedRowSource { get; set; }
        protected override DbConnection? DbConnection { get; set; }
        protected override DbParameterCollection DbParameterCollection { get; } = new FakeDbParameterCollection();
        protected override DbTransaction? DbTransaction { get; set; }
        public override void Cancel() { }
        public override int ExecuteNonQuery() => 0;
        public override object? ExecuteScalar() => null;
        public override void Prepare() { }
        protected override DbParameter CreateDbParameter() => throw new NotSupportedException();
        protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior)
        {
            int effectiveRows = (behavior & CommandBehavior.SingleRow) != 0 ? Math.Min(1, _rowCount) : _rowCount;
            return new FakeRowsReader(effectiveRows);
        }
    }

    private sealed class FakeRowsReader : DbDataReader
    {
        private readonly int _maxRows;
        private int _index = -1;
        public FakeRowsReader(int maxRows) => _maxRows = maxRows;
        public override bool Read() => ++_index < _maxRows;
        public override Task<bool> ReadAsync(CancellationToken cancellationToken) => Task.FromResult(Read());
        public override int GetInt32(int ordinal) => _index + 1;
        public override object GetValue(int ordinal) => _index + 1;
        public override int FieldCount => 1;
        public override object this[int ordinal] => GetValue(ordinal);
        public override object this[string name] => GetValue(0);
        public override int Depth => 0;
        public override bool HasRows => _maxRows > 0;
        public override bool IsClosed => false;
        public override int RecordsAffected => 0;
        public override bool GetBoolean(int ordinal) => false;
        public override byte GetByte(int ordinal) => 0;
        public override long GetBytes(int ordinal, long dataOffset, byte[]? buffer, int bufferOffset, int length) => 0;
        public override char GetChar(int ordinal) => '\0';
        public override long GetChars(int ordinal, long dataOffset, char[]? buffer, int bufferOffset, int length) => 0;
        public override string GetDataTypeName(int ordinal) => "INT";
        public override DateTime GetDateTime(int ordinal) => DateTime.UtcNow;
        public override decimal GetDecimal(int ordinal) => 0;
        public override double GetDouble(int ordinal) => 0;
        public override IEnumerator GetEnumerator() => Array.Empty<object>().GetEnumerator();
        public override Type GetFieldType(int ordinal) => typeof(int);
        public override float GetFloat(int ordinal) => 0;
        public override Guid GetGuid(int ordinal) => Guid.Empty;
        public override short GetInt16(int ordinal) => 0;
        public override long GetInt64(int ordinal) => _index + 1;
        public override string GetName(int ordinal) => "id";
        public override int GetOrdinal(string name) => 0;
        public override string GetString(int ordinal) => string.Empty;
        public override int GetValues(object[] values) => 0;
        public override bool IsDBNull(int ordinal) => false;
        public override bool NextResult() => false;
    }

    private sealed class FakeDbParameterCollection : DbParameterCollection
    {
        private readonly List<object> _items = new();
        public override int Count => _items.Count;
        public override object SyncRoot => _items;
        public override int Add(object value) { _items.Add(value); return _items.Count - 1; }
        public override void AddRange(Array values) { }
        public override void Clear() => _items.Clear();
        public override bool Contains(object value) => _items.Contains(value);
        public override bool Contains(string value) => false;
        public override void CopyTo(Array array, int index) { }
        public override IEnumerator GetEnumerator() => _items.GetEnumerator();
        public override int IndexOf(object value) => _items.IndexOf(value);
        public override int IndexOf(string parameterName) => -1;
        public override void Insert(int index, object value) => _items.Insert(index, value);
        public override void Remove(object value) => _items.Remove(value);
        public override void RemoveAt(int index) => _items.RemoveAt(index);
        public override void RemoveAt(string parameterName) { }
        protected override DbParameter GetParameter(int index) => (DbParameter)_items[index];
        protected override DbParameter GetParameter(string parameterName) => throw new NotSupportedException();
        protected override void SetParameter(int index, DbParameter value) => _items[index] = value;
        protected override void SetParameter(string parameterName, DbParameter value) => throw new NotSupportedException();
    }
}
