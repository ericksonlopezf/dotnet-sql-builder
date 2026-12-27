# EricksonLopez.SqlBuilder

Immutable, strongly typed SQL Abstract Syntax Tree (AST) query builders, expression visitors, and parameter coordination core for `.NET 10 LTS` (`net10.0`), compiled with `<IsAotCompatible>true</IsAotCompatible>`.

> **Full Ecosystem Documentation:** [Repository README](https://github.com/ericksonlopezf/dotnet-sql-builder#readme) | [Official Docs](https://github.com/ericksonlopezf/dotnet-sql-builder/tree/main/docs) | [Web Portal](https://ericksonlopez.dev/sql-builder)

## Installation

```bash
dotnet add package EricksonLopez.SqlBuilder
```

## Quick Start

```csharp
using System;
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.PostgreSql;

var baseQuery = Sql.From<Order>()
    .Select("Id", "CustomerId", "Total", "CreatedAt")
    .Where(o => o.Total > 500m)
    .OrderByDescending(o => o.CreatedAt);

// Immutable branching produces a new SelectQuery<Order> without mutating baseQuery
var pagedQuery = baseQuery.Limit(20).Offset(0);
SqlResult compiled = pagedQuery.Build(new PostgreSqlCompiler());

Console.WriteLine(compiled.Sql);

public sealed class Order
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public decimal Total { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
```

## Key Types & Capabilities

| Type / Extension | Responsibility | Native AOT |
|---|---|---|
| `Sql` | Static entry points (`From<T>`, `Insert<T>`, `Update<T>`, `Delete<T>`, `Bulk<T>`, `Raw`) | ✅ (`Raw` / `Bulk` trim-safe; LINQ AST uses `[RequiresDynamicCode]`) |
| `SelectQuery<T>` | Immutable `SELECT` AST builder (`Where`, `Join`, `GroupBy`, `Window`, `Limit`, `Offset`) | ⚠️ (`Raw` / explicit nodes AOT-safe; `Build` LINQ path requires dynamic code) |
| `InsertQuery<T>` / `UpdateQuery<T>` / `DeleteQuery<T>` | Immutable DML builders with `Returning`, `OnConflict`, and optimistic concurrency checks | ⚠️ (`AotRenderer` paths AOT-safe) |
| `RawQuery` | Parameterized raw SQL wrapper accepting `SqlInterpolatedStringHandler` / `FormattableString` | ✅ |
| `Window` / `WindowBuilder<TEntity>` | Analytical window functions (`RowNumber`, `Rank`, `Lag`, `Lead`, `Sum`, `Avg`) | ✅ |
| `SqlCompilerBase` / `AotSqlRendererBase` | Base dialect compiler infrastructure and zero-reflection AOT DML renderer | ✅ |
