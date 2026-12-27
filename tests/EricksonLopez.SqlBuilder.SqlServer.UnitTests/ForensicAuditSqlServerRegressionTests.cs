// Copyright © Erickson Lopez. MIT License.
using System;
using System.Data;
using AwesomeAssertions;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.Abstractions.Metadata;
using EricksonLopez.SqlBuilder.SqlServer;
using Xunit;

namespace EricksonLopez.SqlBuilder.SqlServer.UnitTests;

public class ForensicAuditSqlServerRegressionTests
{
    private sealed class KeylessMergeEntity : IStaticEntityMetadata<KeylessMergeEntity>
    {
        public static string TableName => "items";
        public static int ColumnCount => 1;
        public static ReadOnlySpan<ColumnMetadata> GetColumns() => new[] { new ColumnMetadata(0, "Name", ColumnFlags.None) };
        public static bool IsNull(KeylessMergeEntity entity, int columnIndex) => false;
        public static bool IsDefault(KeylessMergeEntity entity, int columnIndex) => false;
        public static bool AreEqual(KeylessMergeEntity entity, KeylessMergeEntity snapshot, int columnIndex) => false;
        public static string GetColumnName(int columnIndex) => "Name";
        public static string BindParameter(KeylessMergeEntity entity, int columnIndex, IParameterManager parameters) => "@p0";
        public static void ExtractColumnArrays(ReadOnlySpan<KeylessMergeEntity> entities, ReadOnlySpan<bool> activeColumns, IParameterManager parameters) { }
        public static Func<IDataReader, KeylessMergeEntity> GetReaderParser() => _ => new KeylessMergeEntity();
        public static KeylessMergeEntity FromReader(IDataReader reader) => new KeylessMergeEntity();
    }

    [Fact]
    public void DIALA001_SqlBulkMergeStrategy_EscapesClosingBrackets_And_RejectsKeylessEntity()
    {
        var createSql = SqlBulkMergeStrategy.BuildCreateStagingTableSql("customers]; DROP TABLE users;--", "#staging_safe");
        createSql.Should().Contain("[customers]]; DROP TABLE users;--]");

        var keylessCols = new[] { new ColumnMetadata(0, "Name", ColumnFlags.None) };
        Action actNoPk = () => SqlBulkMergeStrategy.BuildMergeSql<KeylessMergeEntity>("items", "#staging_items", keylessCols);
        actNoPk.Should().Throw<InvalidOperationException>();
    }
}
