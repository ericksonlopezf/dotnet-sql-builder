// Copyright © Erickson Lopez. MIT License.
using System;
using System.Data;
using AwesomeAssertions;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.Abstractions.Metadata;
using EricksonLopez.SqlBuilder.PostgreSql;
using Xunit;

namespace EricksonLopez.SqlBuilder.PostgreSql.UnitTests;

public class ForensicAuditPostgreSqlRegressionTests
{
    private sealed class KeylessPgEntity : IStaticEntityMetadata<KeylessPgEntity>
    {
        public static string TableName => "items";
        public static int ColumnCount => 1;
        public static ReadOnlySpan<ColumnMetadata> GetColumns() => new[] { new ColumnMetadata(0, "val", ColumnFlags.None) };
        public static bool IsNull(KeylessPgEntity entity, int columnIndex) => false;
        public static bool IsDefault(KeylessPgEntity entity, int columnIndex) => false;
        public static bool AreEqual(KeylessPgEntity entity, KeylessPgEntity snapshot, int columnIndex) => false;
        public static string GetColumnName(int columnIndex) => "val";
        public static string BindParameter(KeylessPgEntity entity, int columnIndex, IParameterManager parameters) => "@p0";
        public static void ExtractColumnArrays(ReadOnlySpan<KeylessPgEntity> entities, ReadOnlySpan<bool> activeColumns, IParameterManager parameters) { }
        public static Func<IDataReader, KeylessPgEntity> GetReaderParser() => _ => new KeylessPgEntity();
        public static KeylessPgEntity FromReader(IDataReader reader) => new KeylessPgEntity();
    }

    [Fact]
    public void DIALA003_NpgsqlBulkMergeStrategy_EscapesQuotes_And_RejectsKeylessColumns()
    {
        var cols = new[]
        {
            new ColumnMetadata(0, "id\"inj", ColumnFlags.PrimaryKey),
            new ColumnMetadata(1, "val\"col", ColumnFlags.None)
        };

        var sql = NpgsqlBulkMergeStrategy.BuildUpsertSql<KeylessPgEntity>("tbl\"x", "_stg\"x", cols);
        sql.Should().Contain("\"tbl\"\"x\"");
        sql.Should().Contain("\"_stg\"\"x\"");
        sql.Should().Contain("\"id\"\"inj\"");
        sql.Should().Contain("\"val\"\"col\"");

        var keyless = new[] { new ColumnMetadata(0, "val", ColumnFlags.None) };
        Action act = () => NpgsqlBulkMergeStrategy.BuildUpsertSql<KeylessPgEntity>("tbl", "_stg", keyless);
        act.Should().Throw<InvalidOperationException>();
    }
}
