# EricksonLopez.SqlBuilder.Dapper

High-performance `Dapper` integration extensions for `EricksonLopez.SqlBuilder` on `.NET 10 LTS` (`net10.0`). Marked `<IsAotCompatible>false</IsAotCompatible>` because classic `Dapper` relies on runtime IL emission; use `EricksonLopez.SqlBuilder.Aot` or `EricksonLopez.SqlBuilder.Dapper.Aot` for strict Native AOT deployments.

> **Full Ecosystem Documentation:** [Repository README](https://github.com/ericksonlopezf/dotnet-sql-builder#readme) | [Official Docs](https://github.com/ericksonlopezf/dotnet-sql-builder/tree/main/docs) | [Web Portal](https://ericksonlopez.dev/sql-builder)

## Installation

```bash
dotnet add package EricksonLopez.SqlBuilder.Dapper
```

## Quick Start

```csharp
using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Dapper;
using EricksonLopez.SqlBuilder.SqlServer;

// Register the SQL dialect compiler once at startup
DapperExtensions.RegisterCompiler<SqlConnection>(() => new SqlServerCompiler());

await using var connection = new SqlConnection("Server=tcp:localhost,1433;Database=AppDb;Integrated Security=True;");
var query = Sql.From<User>()
    .Where(u => u.IsActive)
    .OrderBy(u => u.LastName)
    .Paginate(pageNumber: 1, pageSize: 20);

IEnumerable<User> users = await connection.QueryAsync<User>(query);

public sealed class User
{
    public int Id { get; set; }
    public string LastName { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}
```

## Key Types & Capabilities

| Type / Extension | Responsibility | Native AOT |
|---|---|---|
| `DapperExtensions` | `IDbConnection` query/execute overloads, compiler registry, and `ToDynamicParameters()` | ❌ (`Dapper` uses IL Emit) |
| `ConnectionSqlExtensions` | Fluent `connection.Sql()` context, `.Paginate()`, `.ProjectTo<T, TResult>()`, `.ToResultAsync()` | ❌ (`Dapper` uses IL Emit) |
| `DapperMultiMappingExtensions` | Strongly typed 2–7 entity SQL join multi-mapping extensions | ❌ (`Dapper` uses IL Emit) |
| `DapperPaginationExtensions` | Offset and keyset paged Dapper execution returning `IPagedList<T>` | ❌ (`Dapper` uses IL Emit) |
| `SqlBuilderDapperBulkExtensions` | Dapper-integrated bulk insert/update/merge execution helpers | ❌ (`Dapper` uses IL Emit) |
| `JsonbTypeHandler<T>` | Dapper `SqlMapper.TypeHandler<T>` for JSON/JSONB columns | ❌ (`Dapper` uses IL Emit) |
