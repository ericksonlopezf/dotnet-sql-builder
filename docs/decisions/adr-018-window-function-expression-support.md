# ADR-018: Window Function Expression Support

## Status
Accepted (implemented in v1.0; extended in ADR-035)

## Date
2026-08-12 (Revised 2026-09-14)

## Context
Window functions (`ROW_NUMBER()`, `RANK()`, `DENSE_RANK()`, `LAG()`, `LEAD()`, `SUM() OVER`, etc.) are essential for analytics queries, pagination (WindowPage), and ranking.

## Decision
Typed window functions are **fully implemented in v1.0** via the static `Window` factory class, `WindowBuilder<T>`, and `SelectQuery<T>.Select(params WindowFunctionNode[])`. Filter clause support was subsequently added in [ADR-035](./adr-035-window-function-filter-clause.md).

**Raw SQL escape hatch (alternative):**
```csharp
query.Select(Sql.Raw($"RANK() OVER (PARTITION BY {deptId} ORDER BY salary DESC) AS salary_rank"))
```

**Implemented Typed API:**
```csharp
query.Select(
    Window.Rank()
        .PartitionBy(e => e.DepartmentId)
        .OrderByDescending(e => e.Salary)
        .As("salary_rank"),
    Window.Lag(e => e.Salary)
        .OrderBy(e => e.HireDate)
        .As("prev_salary")
);
```

**Delivered Scope:**
- `ROW_NUMBER()`, `RANK()`, `DENSE_RANK()`, `NTILE(n)` — ranking functions
- `LAG(col, offset)`, `LEAD(col, offset)` — value access functions
- `SUM()`, `AVG()`, `COUNT()`, `MIN()`, `MAX()` — aggregate window functions
- `PARTITION BY` + `ORDER BY` + `ROWS/RANGE BETWEEN` frame specification

**Dialect support:** All dialects support ANSI window functions (PostgreSQL, SQL Server, MySQL 8+, MariaDB 10.2+, Oracle, and SQLite 3.25.0+).

## Architectural Complexity Notes
1. The `WindowNode` AST representation cleanly decouples window specifications from dialect rendering
2. Expression tree parsing validates partition and ordering column selectors at compile time
3. `WindowPage()` builds upon the same underlying window AST mechanics

## Consequences

### Positive
- ✅ Type-safe window function expressions
- ✅ IDE completion for partition/order columns
- ✅ Compile-time detection of invalid column references

### Trade-Offs
- ❌ Complex custom vendor-specific analytic extensions outside standard ANSI frames still use `Sql.Raw()`
- ❌ Increases AST visitor surface area across dialect compilers

## References
- [FEATURE_MATRIX.md §4 — Complete Feature Discovery](../master-feature-matrix.md)
- `src/EricksonLopez.SqlBuilder.Abstractions/Nodes/WindowNode.cs`
- [ADR-012: Pagination Strategy](./adr-012-pagination-strategy.md)
