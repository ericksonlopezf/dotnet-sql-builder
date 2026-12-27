# ADR-019: CROSS APPLY / LATERAL JOIN Support

## Status
Accepted (Implemented in v1.0; extended with `Sql.Outer<T>` outer-reference resolution in ADR-036)

## Date
2026-08-12 (Revised 2026-09-14)

## Context
`CROSS APPLY` (SQL Server) and `LATERAL JOIN` (PostgreSQL, MySQL 8.0.14+) allow joining a table-valued function or a subquery that references columns from the outer query.

## Decision
This capability is **fully implemented in v1.0** via `SelectQuery<T>.LateralJoin`, `SelectQuery<T>.LateralLeftJoin`, `CrossApply`, and `OuterApply` (incorporating automatic outer reference resolution as formalized in [ADR-036](./adr-036-lateral-join-outer-reference-resolution.md)).

**Raw SQL escape hatch (alternative):**
```csharp
// PostgreSQL LATERAL:
query.JoinRaw("CROSS JOIN LATERAL (SELECT * FROM unnest(@ids) AS id) AS t",
    new { ids = idArray });

// SQL Server CROSS APPLY:
query.JoinRaw("CROSS APPLY GetTopOrdersForCustomer(c.id) AS o");
```

**Implemented Typed API:**
```csharp
// LATERAL (PostgreSQL, MySQL)
query.LateralJoin(
    subquery: Sql.From<Order>().Where(o => o.CustomerId == Sql.Outer<Customer>(c => c.Id)).Limit(3),
    alias: "top_orders"
);

// CROSS APPLY (SQL Server)
query.CrossApply(
    tableFunction: "GetTopOrders",
    args: c => c.Id,
    alias: "top_orders"
);
```

**Dialect mapping:**
| Syntax | SQL Server | PostgreSQL | MySQL 8+ | SQLite | Oracle |
|--------|-----------|-----------|---------|--------|--------|
| CROSS APPLY | ✅ native | → CROSS JOIN LATERAL | → CROSS JOIN LATERAL | ❌ | ✅ (12c+) |
| OUTER APPLY | ✅ native | → LEFT JOIN LATERAL | → LEFT JOIN LATERAL | ❌ | ✅ (12c+) |

## Consequences

### Positive
- ✅ Type-safe lateral/apply joins
- ✅ Dialect translation (CROSS APPLY ↔ LATERAL)

### Trade-Offs
- ❌ SQLite does not support `LATERAL` / `APPLY` subqueries natively (throws `NotSupportedException` on SQLite compilation)

## References
- [FEATURE_MATRIX.md §4 — Complete Feature Discovery](../master-feature-matrix.md)
- `src/EricksonLopez.SqlBuilder/SelectQuery.cs` — `JoinRaw()`
- [ADR-009: Dialect Isolation](./adr-009-dialect-isolation-separate-packages.md)
