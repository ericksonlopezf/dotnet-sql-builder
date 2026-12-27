# Quickstart — EricksonLopez.SqlBuilder

Get started with **EricksonLopez.SqlBuilder** in under 3 minutes. Construct immutable, type-safe SQL queries with zero allocations and execute directly with Dapper or raw ADO.NET.

---

## 1. Installation

Install the core abstractions and your database-specific dialect compiler:

```bash
dotnet add package EricksonLopez.SqlBuilder
dotnet add package EricksonLopez.SqlBuilder.PostgreSql
```

---

## 2. Define an Entity

Decorate query entities with `[SqlEntity]` for Source Generator compilation:

```csharp
using System;
using EricksonLopez.SqlBuilder;

namespace InventoryApp.Orders;

[SqlEntity(TableName = "orders")]
public sealed record Order
{
    public Guid Id { get; init; }
    public string Status { get; init; } = string.Empty;
    public decimal TotalAmount { get; init; }
    public DateTime CreatedAt { get; init; }
}
```

---

## 3. Build and Compile Type-Safe SQL

Queries are immutable AST records that compile deterministically to parameterized SQL:

```csharp
using System;
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.PostgreSql;
using InventoryApp.Orders;

// Build query
var query = Sql.From<Order>()
    .Where(o => o.Status == "active")
    .Where(o => o.TotalAmount > 100.00m)
    .OrderByDescending(o => o.CreatedAt)
    .Limit(10);

// Compile to dialect
var compiler = new PostgreSqlCompiler();
SqlResult result = query.Build(compiler);

Console.WriteLine(result.Sql);
// Output: SELECT "id", "status", "total_amount", "created_at" FROM "orders" WHERE "status" = @p0 AND "total_amount" > @p1 ORDER BY "created_at" DESC LIMIT 10
```

---

## 4. Execute with Dapper

Execute the generated SQL and parameters directly:

```csharp
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using Dapper;
using InventoryApp.Orders;

public static async Task<IEnumerable<Order>> FetchActiveOrdersAsync(IDbConnection db, SqlResult compiledQuery)
{
    return await db.QueryAsync<Order>(compiledQuery.Sql, compiledQuery.Parameters);
}
```
