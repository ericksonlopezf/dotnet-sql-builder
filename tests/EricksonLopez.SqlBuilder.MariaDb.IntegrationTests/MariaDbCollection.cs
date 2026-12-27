// Copyright © Erickson Lopez. MIT License.
using Xunit;

namespace EricksonLopez.SqlBuilder.MariaDb.IntegrationTests;

[CollectionDefinition("MariaDbCollection")]
public class MariaDbFixtureGroup : ICollectionFixture<MariaDbFixture>
{
}
