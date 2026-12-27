# EricksonLopez.SqlBuilder.PostgreSql

PostgreSQL dialect compiler and native extensions (`DISTINCT ON`, `ILIKE`, `JSONB`, `LATERAL`, `UNNEST`, `FILTER`, `RETURNING`, `ON CONFLICT`, and `COPY FROM STDIN` binary bulk ingestion via `NpgsqlCopyStrategy`) on `.NET 10 LTS` (`net10.0`), compiled with `<IsAotCompatible>true</IsAotCompatible>`. Core compilation and `NpgsqlCopyStrategy` are Native AOT compatible; `PostgreSqlDapperExtensions.BulkInsertUnnestAsync<T>` carries `[RequiresDynamicCode]` / `[RequiresUnreferencedCode]`.

> **Full Ecosystem Documentation:** [Repository README](https://github.com/ericksonlopezf/dotnet-sql-builder#readme) | [Official Docs](https://github.com/ericksonlopezf/dotnet-sql-builder/tree/main/docs) | [Web Portal](https://ericksonlopez.dev/sql-builder)

## Installation

```bash
dotnet add package EricksonLopez.SqlBuilder.PostgreSql
```

## Quick Start

```csharp
using System;
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.Annotations;
using EricksonLopez.SqlBuilder.PostgreSql;

var compiler = new PostgreSqlCompiler();

var query = Sql.From<AuditEvent>()
    .WhereILike("category", "auth.%")
    .WhereJsonbContains("metadata", "{\"severity\":\"high\"}")
    .DistinctOn("tenant_id")
    .Limit(50);

SqlResult compiled = compiler.Compile(query);
Console.WriteLine(compiled.Sql);

[SqlEntity("audit_events")]
public sealed partial class AuditEvent
{
    [DatabaseGenerated]
    public long Id { get; set; }
    public string Category { get; set; } = string.Empty;
}
```

## Key Types & Capabilities

| Type / Extension | Responsibility | Native AOT |
|---|---|---|
| `PostgreSqlCompiler` | Double-quote dialect compiler supporting `RETURNING`, `ON CONFLICT`, and CTEs | ✅ (`Raw` / `AotRenderer` trim-safe; LINQ AST uses `[RequiresDynamicCode]`) |
| `PostgreSqlExtensions` | Strict identifier-validated `DistinctOn`, `WhereILike`, `WhereJsonbContains`, `JoinLateral`, `FromUnnest`, `SelectFilter` | ✅ |
| `NpgsqlCopyStrategy` | High-throughput PostgreSQL binary `COPY FROM STDIN` bulk ingestion | ✅ |
| `NpgsqlBulkMergeStrategy` | Bulk upsert/merge orchestration over `NpgsqlConnection` | ✅ |
| `PostgreSqlRenderer` | Zero-reflection bulk `INSERT`, `UPDATE`, `MERGE`, `UPSERT`, and `INSERT IGNORE` renderer | ✅ |
| `PgSql` | Strongly typed LINQ expression markers (`ILike`, `Any`, `All`) | ✅ |
