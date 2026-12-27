# EricksonLopez.SqlBuilder.Abstractions

Core contracts, immutable AST node definitions (`ISqlNode`), entity annotation attributes (`[SqlEntity]`), and compiler interfaces for the `EricksonLopez.SqlBuilder` ecosystem on `.NET 10 LTS` (`net10.0`), compiled with `<IsAotCompatible>true</IsAotCompatible>`.

> **Full Ecosystem Documentation:** [Repository README](https://github.com/ericksonlopezf/dotnet-sql-builder#readme) | [Official Docs](https://github.com/ericksonlopezf/dotnet-sql-builder/tree/main/docs) | [Web Portal](https://ericksonlopez.dev/sql-builder)

## Installation

```bash
dotnet add package EricksonLopez.SqlBuilder.Abstractions
```

## Quick Start

```csharp
using System;
using System.Collections.Generic;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.Annotations;

// Inspect compiled SQL contract shape using core abstractions
var result = new SqlResult(
    "SELECT \"Id\", \"Total\" FROM \"invoices\" WHERE \"Total\" > @p0",
    new Dictionary<string, object?> { ["@p0"] = 100m });

Console.WriteLine($"{result.Sql} (Params: {result.Parameters.Count})");

[SqlEntity("invoices")]
public sealed partial class Invoice
{
    [DatabaseGenerated]
    public long Id { get; set; }
    public decimal Total { get; set; }
}
```

## Key Types & Capabilities

| Type / Extension | Responsibility | Native AOT |
|---|---|---|
| `ISqlCompiler` | Translates `ISqlQuery` ASTs into dialect-specific `SqlResult` outputs | ✅ |
| `ISqlQuery` / `IAstQuery` | Core query contracts exposing immutable `ISqlNode` sequences | ✅ |
| `ISqlNode` / `SqlVisitorBase` | Extensible AST node contract and visitor base for custom dialects | ✅ |
| `SqlResult` | Immutable compiled SQL string and read-only parameter dictionary | ✅ |
| `SqlEntityAttribute` / `DatabaseGeneratedAttribute` | Compile-time entity table and identity metadata annotations | ✅ |
| `IStaticEntityMetadata<TEntity>` | Zero-reflection static metadata interface implemented by Source Generators | ✅ |
