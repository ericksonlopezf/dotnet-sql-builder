# EricksonLopez.SqlBuilder.SqlServer

Microsoft SQL Server and Azure SQL T-SQL dialect compiler featuring bracket identifier escaping (`[column]`), `OFFSET ... FETCH NEXT` pagination, `OUTPUT` identity return, `SqlBulkCopyStrategy` streaming bulk ingestion, and `SqlBulkMergeStrategy` on `.NET 10 LTS` (`net10.0`), compiled with `<IsAotCompatible>true</IsAotCompatible>`.

> **Full Ecosystem Documentation:** [Repository README](https://github.com/ericksonlopezf/dotnet-sql-builder#readme) | [Official Docs](https://github.com/ericksonlopezf/dotnet-sql-builder/tree/main/docs) | [Web Portal](https://ericksonlopez.dev/sql-builder)

## Installation

```bash
dotnet add package EricksonLopez.SqlBuilder.SqlServer
```

## Quick Start

```csharp
using System;
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.Annotations;
using EricksonLopez.SqlBuilder.SqlServer;

var compiler = new SqlServerCompiler();

var query = Sql.From<Invoice>()
    .Select("Id", "TotalAmount", "CreatedAt")
    .Where(i => i.Status == "Pending")
    .OrderBy(i => i.CreatedAt)
    .Limit(20)
    .Offset(20);

SqlResult compiled = compiler.Compile(query);
Console.WriteLine(compiled.Sql);

[SqlEntity("invoices")]
public sealed partial class Invoice
{
    [DatabaseGenerated]
    public long Id { get; set; }
    public string Status { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
```

## Key Types & Capabilities

| Type / Extension | Responsibility | Native AOT |
|---|---|---|
| `SqlServerCompiler` | T-SQL dialect compiler with `[...]` escaping, `OUTPUT`, `APPLY`, and `OFFSET/FETCH` | ✅ (`Raw` / `AotRenderer` trim-safe; LINQ AST uses `[RequiresDynamicCode]`) |
| `SqlBulkCopyStrategy` | Streaming `SqlBulkCopy` bulk insert engine over `SqlConnection` | ✅ |
| `SqlBulkMergeStrategy` | High-throughput T-SQL bulk merge strategy | ✅ |
| `SqlServerRenderer` | Zero-reflection bulk `INSERT`, `UPDATE`, `MERGE`, `UPSERT`, and `INSERT IGNORE` renderer | ✅ |
