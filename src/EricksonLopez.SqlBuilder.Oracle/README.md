# EricksonLopez.SqlBuilder.Oracle

Oracle Database dialect compiler supporting uppercase double-quote identifier escaping, `OFFSET / FETCH NEXT` (Oracle 12c+) and `ROWNUM` (Oracle 11g) pagination, PL/SQL colon-prefixed parameters (`:p0`), and `OracleBulkCopyStrategy` on `.NET 10 LTS` (`net10.0`). Marked `<IsAotCompatible>false</IsAotCompatible>` due to `Oracle.ManagedDataAccess.Core` driver reflection.

> **Full Ecosystem Documentation:** [Repository README](https://github.com/ericksonlopezf/dotnet-sql-builder#readme) | [Official Docs](https://github.com/ericksonlopezf/dotnet-sql-builder/tree/main/docs) | [Web Portal](https://ericksonlopez.dev/sql-builder)

## Installation

```bash
dotnet add package EricksonLopez.SqlBuilder.Oracle
```

## Quick Start

```csharp
using System;
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.Annotations;
using EricksonLopez.SqlBuilder.Oracle;

var compiler = new OracleCompiler(OracleDialectVersion.Oracle12cPlus);

var query = Sql.From<Invoice>()
    .Where(i => i.Total > 100m)
    .OrderByDescending(i => i.Id)
    .Limit(25)
    .Offset(0);

SqlResult compiled = compiler.Compile(query);
Console.WriteLine(compiled.Sql);

[SqlEntity("INVOICES")]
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
| `OracleCompiler` | Compiles ASTs for Oracle 12c+ (`OFFSET/FETCH`) and 11g (`ROWNUM`) | ❌ (LINQ expression compilation & driver use reflection) |
| `OracleDialectVersion` | Enum selecting `Oracle12cPlus` or `Oracle11g` pagination mode | ✅ |
| `OracleParameterManager` | Manages colon-prefixed PL/SQL parameters (`:p0`) up to 65,535 bindings | ✅ |
| `OracleBulkCopyStrategy` | Bulk array binding ingestion over `OracleConnection` | ❌ (`Oracle.ManagedDataAccess.Core` uses reflection) |
| `OracleRenderer` | Renders Oracle `INSERT ALL` and `MERGE` bulk SQL statements | ✅ |
