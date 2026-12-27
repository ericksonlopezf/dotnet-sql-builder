# EricksonLopez.SqlBuilder.Sqlite

Lightweight SQLite dialect compiler with double-quote identifier escaping, `LIMIT/OFFSET` pagination, `RETURNING`, `ON CONFLICT` upsert support, and `CASE WHEN` `NULLS FIRST`/`LAST` emulation on `.NET 10 LTS` (`net10.0`), compiled with `<IsAotCompatible>true</IsAotCompatible>`.

> **Full Ecosystem Documentation:** [Repository README](https://github.com/ericksonlopezf/dotnet-sql-builder#readme) | [Official Docs](https://github.com/ericksonlopezf/dotnet-sql-builder/tree/main/docs) | [Web Portal](https://ericksonlopez.dev/sql-builder)

## Installation

```bash
dotnet add package EricksonLopez.SqlBuilder.Sqlite
```

## Quick Start

```csharp
using System;
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.Annotations;
using EricksonLopez.SqlBuilder.Sqlite;

var compiler = new SqliteCompiler();

var query = Sql.From<SessionRecord>()
    .Where(s => !s.IsRevoked)
    .OrderByDescending(s => s.ExpiresAtUtc)
    .Limit(100);

SqlResult compiled = compiler.Compile(query);
Console.WriteLine(compiled.Sql);

[SqlEntity("sessions")]
public sealed partial class SessionRecord
{
    [DatabaseGenerated]
    public long Id { get; set; }
    public bool IsRevoked { get; set; }
    public DateTimeOffset ExpiresAtUtc { get; set; }
}
```

## Key Types & Capabilities

| Type / Extension | Responsibility | Native AOT |
|---|---|---|
| `SqliteCompiler` | SQLite AST compiler supporting `RETURNING`, `ON CONFLICT`, and `NULLS` emulation | ✅ (`Raw` / `AotRenderer` trim-safe; LINQ AST uses `[RequiresDynamicCode]`) |
| `SqliteRenderer` | Zero-reflection bulk `INSERT`, `UPDATE`, `MERGE`, `UPSERT`, and `INSERT IGNORE` renderer | ✅ |
