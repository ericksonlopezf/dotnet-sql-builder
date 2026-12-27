# EricksonLopez.SqlBuilder.MariaDb

MariaDB 10.5+ dialect compiler extending the MySQL AST visitor with backtick identifier escaping, native `RETURNING` clause support, `LIMIT/OFFSET` pagination, JSON extensions, and `ON DUPLICATE KEY UPDATE` on `.NET 10 LTS` (`net10.0`), compiled with `<IsAotCompatible>true</IsAotCompatible>`.

> **Full Ecosystem Documentation:** [Repository README](https://github.com/ericksonlopezf/dotnet-sql-builder#readme) | [Official Docs](https://github.com/ericksonlopezf/dotnet-sql-builder/tree/main/docs) | [Web Portal](https://ericksonlopez.dev/sql-builder)

## Installation

```bash
dotnet add package EricksonLopez.SqlBuilder.MariaDb
```

## Quick Start

```csharp
using System;
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.Annotations;
using EricksonLopez.SqlBuilder.MariaDb;

var compiler = new MariaDbCompiler();

var query = Sql.From<User>()
    .Where(u => u.IsActive)
    .WhereJsonExtract("preferences", "$.theme", "dark")
    .Page(pageNumber: 1, pageSize: 25);

SqlResult compiled = compiler.Compile(query);
Console.WriteLine(compiled.Sql);

[SqlEntity("users")]
public sealed partial class User
{
    [DatabaseGenerated]
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}
```

## Key Types & Capabilities

| Type / Extension | Responsibility | Native AOT |
|---|---|---|
| `MariaDbCompiler` | Dialect compiler supporting `RETURNING` (10.5+), backticks, and `NULLS` emulation | ✅ (`Raw` / `AotRenderer` trim-safe; LINQ AST uses `[RequiresDynamicCode]`) |
| `MariaDbExtensions` | `WhereJsonExtract`, `SelectJsonArrayAgg`, `SelectJsonObjectAgg`, `WhereFullText`, `Page` | ✅ |
| `MariaDbRenderer` | Zero-reflection bulk `INSERT`, `UPDATE`, `MERGE`, `UPSERT`, and `INSERT IGNORE` renderer | ✅ |
