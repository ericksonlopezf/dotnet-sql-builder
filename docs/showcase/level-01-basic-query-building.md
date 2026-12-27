# Level 01: Quick Start & Minimal Setup

## 1. Purpose
Demonstrates the minimum viable setup to register a dialect compiler (`SqliteCompiler`) with `DapperExtensions`, perform a full CRUD round-trip (`Insert`, `From`, `Update`, `Delete`) against an in-memory SQLite database, and use the connection-bound `ConnectionSqlExtensions.Sql()` fluent context (`SqlBuilderConnectionContext` and `BoundSelectQuery<T>`).

---

## 2. Minimal Entity & Execution Example

```csharp
using System.Linq;
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Annotations;
using EricksonLopez.SqlBuilder.Dapper;
using EricksonLopez.SqlBuilder.Sqlite;
using Microsoft.Data.Sqlite;

DapperExtensions.RegisterCompiler<SqliteConnection>(() => new SqliteCompiler());

await using var connection = new SqliteConnection("Data Source=:memory:");
await connection.OpenAsync();

var newId = (await connection.QueryAsync<int>(
    Sql.Insert(new QuickStartUser { Name = "John Doe", Email = "john@example.com" })
        .Returning(u => u.Id))).Single();

var bound = connection.Sql()
    .Select<QuickStartUser>()
    .Where(u => u.Id == newId)
    .OrderBy(u => u.Name);
var result = await bound.ToResultAsync();

[SqlEntity("users")]
public partial class QuickStartUser
{
    [DatabaseGenerated]
    public int Id { get; set; }
    [Indexed]
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}
```

---

## Reference

**Source:** [`Levels/Level01_QuickStart.cs`](../../samples/EricksonLopez.SqlBuilder.Showcase/Levels/Level01_QuickStart.cs)
**Verified:** Executes full `Insert -> Select -> BoundSelectQuery -> Update -> Delete` cycle in-memory.
