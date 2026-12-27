// Copyright © Erickson Lopez. MIT License.
using System;
using AwesomeAssertions;
using EricksonLopez.SqlBuilder.Oracle;
using Xunit;

namespace EricksonLopez.SqlBuilder.Oracle.UnitTests;

public class ForensicAuditOracleRegressionTests
{
    [Fact]
    public void DIALB003_BuildTransactionalInsertSql_EscapesOracleIdentifiersAndBindsArrayParameters()
    {
        var sql = OracleBulkCopyStrategy.BuildTransactionalInsertSql("orders", new[] { "id", "total_amount", "col\"inj" });

        sql.Should().Be("INSERT INTO \"ORDERS\" (\"ID\", \"TOTAL_AMOUNT\", \"COL\"\"INJ\") VALUES (:p0, :p1, :p2)");

        Action actEmpty = () => OracleBulkCopyStrategy.BuildTransactionalInsertSql("orders", Array.Empty<string>());
        actEmpty.Should().Throw<InvalidOperationException>();
    }
}
