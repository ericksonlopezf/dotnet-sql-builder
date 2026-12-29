# Troubleshooting & Diagnostics — EricksonLopez.SqlBuilder

Diagnostic rules, Roslyn analyzer errors, compilation warnings, and solutions for `EricksonLopez.SqlBuilder`.

---

## 1. Roslyn Analyzer Rules Reference

The Roslyn diagnostic analyzer `EricksonLopez.SqlBuilder.Analyzers` guards against critical SQL development errors at compile time:

| Rule ID | Severity | Cause | Recommended Resolution |
| :--- | :---: | :--- | :--- |
| **`ESQL001`** | `Error` | `DELETE` query without a `WHERE` clause | Add `.Where(x => ...)` or explicitly invoke `.WhereAll()` if full table truncation is intended. |
| **`ESQL002`** | `Error` | Raw string concatenation or interpolation in SQL | Convert to `FormattableString` (`Sql.Raw($"...")`) or strongly-typed `.Where(...)` predicates. |
| **`ESQL003`** | `Error` | `UPDATE` query without a `WHERE` clause | Add `.Where(x => ...)` or explicitly invoke `.WhereAll()`. |
| **`ESQL011`** | `Warning` | Dynamic `string` passed to `Sql.Raw(string)` | Prefer `Sql.Raw(FormattableString)` or strongly-typed AST builders so parameters are bound safely. |
| **`ESQL012`** | `Warning` | Retry policy detected inside active transaction | Apply resilience policies outside the transaction boundary to avoid dirty state. |

---

## 2. Common Runtime & Native AOT Scenarios

### Why do I get a runtime error in Native AOT when using `Where(x => ...)`?
- **Cause**: Arbitrary LINQ expression tree compilation requires runtime JIT if entities are not registered with the `[SqlEntity]` Source Generator.
- **Resolution**:
  1. Decorate entity classes with `[SqlEntity]` and emit static metadata via `EricksonLopez.SqlBuilder.SourceGenerators`.
  2. Alternatively, use `Sql.Raw()` or `Where($"Column = {value}")`, which are 100% JIT-free and Native AOT safe.

### PostgreSQL Syntax Error: Unterminated Quoted Identifier
- **Cause**: Compiling a query using `SqlServerCompiler` (which emits square brackets `[column]`) against a PostgreSQL database.
- **Resolution**: Ensure `PostgreSqlCompiler` is passed to `.Build()`, which uses standard double quotes (`"column"`) or lowercase unquoted identifiers.

---

## 3. Parameter Boundary Best Practices

- When binding lists in `IN (...)` clauses, prefer PostgreSQL `UNNEST(@p0)` over dynamic `IN (@p0, @p1, @p2)` to allow PostgreSQL query plan caching.
- Ensure all datetime values passed to query parameters use UTC (`DateTimeKind.Utc` or `DateTimeOffset`).
