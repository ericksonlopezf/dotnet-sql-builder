// Copyright © Erickson Lopez. MIT License.
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace EricksonLopez.SqlBuilder.Showcase.Support;

public sealed class ProductMetadata
{
    public string CreatedBy { get; set; } = string.Empty;
    public string Environment { get; set; } = "production";
}

public sealed class TagSet
{
    public List<string> Tags { get; set; } = new();
    public override string ToString() => string.Join(",", Tags);
}

public sealed class QuerySummarySnapshot
{
    public string Dialect { get; set; } = string.Empty;
    public string Sql { get; set; } = string.Empty;
    public int ParameterCount { get; set; }
}

[JsonSourceGenerationOptions(WriteIndented = false, PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(ProductMetadata))]
[JsonSerializable(typeof(TagSet))]
[JsonSerializable(typeof(QuerySummarySnapshot))]
internal sealed partial class ShowcaseJsonContext : JsonSerializerContext
{
}
