// Copyright © Erickson Lopez. MIT License.
using Xunit;

namespace EricksonLopez.SqlBuilder.Oracle.IntegrationTests;

[CollectionDefinition("OracleCollection")]
public class OracleFixtureGroup : ICollectionFixture<OracleFixture>
{
}
