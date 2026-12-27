# EricksonLopez.SqlBuilder.MySql

MySQL dialect compiler with backtick identifier escaping, `LIMIT/OFFSET` pagination, `ON DUPLICATE KEY UPDATE`, JSON/full-text helpers, and high-throughput `MySqlBatchStrategy` bulk ingestion on `.NET 10 LTS` (`net10.0`), compiled with `<IsAotCompatible>true</IsAotCompatible>`.

> **Full Ecosystem Documentation:** [Repository README](https://github.com/ericksonlopezf/dotnet-sql-builder#readme) | [Official Docs](https://github.com/ericksonlopezf/dotnet-sql-builder/tree/main/docs) | [Web Portal](https://ericksonlopez.dev/sql-builder)

## Installation

```bash
dotnet add package EricksonLopez.SqlBuilder.MySql
```

## Quick Start

```csharp
using System;
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.Annotations;
using EricksonLopez.SqlBuilder.MySql;

var compiler = new MySqlCompiler();

var query = Sql.From<Product>()
    .Where(p => p.IsAvailable)
    .WhereJsonExtract("attributes", "$.category", "hardware")
    .Page(pageNumber: 1, pageSize: 20);

SqlResult compiled = compiler.Compile(query);
Console.WriteLine(compiled.Sql);

[SqlEntity("products")]
public sealed partial class Product
{
    [DatabaseGenerated]
    public int Id { get; set; }
    public string Sku { get; set; } = string.Empty;
    public bool IsAvailable { get; set; }
}
```

## Key Types & Capabilities

| Type / Extension | Responsibility | Native AOT |
|---|---|---|
| `MySqlCompiler` | MySQL dialect compiler with backtick escaping and `CASE WHEN` `NULLS` emulation | ✅ (`Raw` / `AotRenderer` trim-safe; LINQ AST uses `[RequiresDynamicCode]`) |
| `MySqlExtensions` | `WhereJsonExtract`, `SelectJsonArrayAgg`, `SelectJsonObjectAgg`, `WhereFullText`, `Page` | ✅ |
| `MySqlBatchStrategy` | Multi-row `MySqlBatch` bulk insert engine over `MySqlConnection` | ✅ |
| `MySqlBulkMergeStrategy` | High-throughput batch upsert/merge execution strategy | ✅ |
| `MySqlRenderer` | Zero-reflection bulk `INSERT`, `UPDATE`, `MERGE`, `UPSERT`, and `INSERT IGNORE` renderer | ✅ |
