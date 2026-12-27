# Frequently Asked Questions (FAQ) — EricksonLopez.SqlBuilder

Comprehensive reference guide to architectural questions, dialect selection, and best practices for `EricksonLopez.SqlBuilder`.

---

## 1. Architectural Differences

### How does `EricksonLopez.SqlBuilder` differ from SqlKata?
- **Immutable AST**: `SelectQuery<T>`, `InsertQuery<T>`, etc. are immutable C# `record` types. Sharing query instances across threads is 100% thread-safe without requiring `.Clone()`.
- **Static Typing & Compile-Time Safety**: Strongly-typed lambda expressions (`Where(x => x.Active)`) instead of fragile magic strings.
- **First-Class Native AOT**: Zero-reflection support through incremental Roslyn Source Generators and `IDataReaderMapper<T>`.
- **Built-in Roslyn Analyzers**: Compile-time guards (e.g. `ESQL001` for `DELETE` without `WHERE` and `ESQL003` for `UPDATE` without `WHERE`).

### Why does my query not mutate when calling builder methods?
All queries are **immutable**. Every method call returns a **new instance**.
```csharp
// ❌ Incorrect (base query remains unchanged):
var query = Sql.From<User>();
query.Where(u => u.IsActive); // Returns a new instance that is discarded

// ✅ Correct:
var query = Sql.From<User>()
    .Where(u => u.IsActive);
```

---

## 2. Dialect Selection & Compilation

### How do I choose the correct compiler for my database engine?
Instantiate or register the compiler matching your target database provider:
- **SQL Server**: `new SqlServerCompiler()` from `EricksonLopez.SqlBuilder.SqlServer`
- **PostgreSQL**: `new PostgreSqlCompiler()` from `EricksonLopez.SqlBuilder.PostgreSql`
- **MySQL / MariaDB**: `new MySqlCompiler()` / `new MariaDbCompiler()`
- **SQLite**: `new SqliteCompiler()`
- **Oracle**: `new OracleCompiler()`

```csharp
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.PostgreSql;

var compiler = new PostgreSqlCompiler();
SqlResult result = query.Build(compiler);

string sql = result.Sql;
IReadOnlyDictionary<string, object?> parameters = result.Parameters;
```

---

## 3. Safe Dynamic SQL & Escape Hatches

### How do I handle complex vendor-specific SQL functions safely?
If you require database-specific SQL features not modeled by the typed expression builders, use parameterized raw SQL via `FormattableString`:
```csharp
// Parameterized SQL injection safe via FormattableString extraction:
var query = Sql.From<Product>()
    .Where($"price * tax_rate > {maxAllowed}")
    .OrderBy($"created_at DESC");
```
Interpolated values are automatically extracted into parameterized SQL parameters (`@p0`, `@p1`, etc.), guaranteeing compile-time immunity against SQL injection vulnerabilities.
