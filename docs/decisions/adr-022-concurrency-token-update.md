# ADR-022: Concurrency Token in UPDATE (Optimistic Locking)

## Status
Accepted (Implemented in v1.0 via `UpdateQuery<T>.WithConcurrencyToken`, `ConcurrencyTokenNode`, `DbConcurrencyException`, and `DapperConcurrencyExtensions.ExecuteWithConcurrencyCheckAsync`)

## Date
2026-08-12

## Context
Optimistic concurrency control prevents lost updates in concurrent write scenarios. The standard pattern is a "concurrency token" — a column whose value changes on every write (e.g., `version INT`, `row_version ROWVERSION`, `updated_at TIMESTAMP`).

```sql
-- Safe optimistic update:
UPDATE users
SET name = @name, version = version + 1
WHERE id = @id AND version = @expectedVersion
-- If 0 rows affected → someone else updated it → throw DbConcurrencyException
```

## Problem
- Without built-in support, users must manually add the `AND version = @v` condition
- No consistent handling of "0 rows affected = concurrency conflict" across the library
- EF Core handles this automatically via `[ConcurrencyCheck]` / `IsRowVersion()`; our users expect an explicit, predictable fluent contract

## Options Considered

### Option A: No support — document the pattern manually
- Rejected: too common in DDD; manual implementation is error-prone

### Option B: Implicit magic attribute mutation only
- Rejected as sole mechanism: explicit fluent query semantics remain clearer and work with or without Source Generators

### Option C: `.WithConcurrencyToken(...)` fluent method on `UpdateQuery<T>` + `ExecuteWithConcurrencyCheckAsync`
- **Chosen**: Explicit, type-safe, zero reflection, works across all SQL compilers

### Option D: Database-native row versioning (`ROWVERSION`, `OID`, `xmin`)
- Supported via explicit expected/new value overload `.WithConcurrencyToken(u => u.RowVersion, expected, next)`

## Decision

Implement typed optimistic concurrency directly on `UpdateQuery<T>` (`IUpdateSetBuilder<T>` and `IUpdateWhereBuilder<T>`) backed by `ConcurrencyTokenNode` and `DapperConcurrencyExtensions.ExecuteWithConcurrencyCheckAsync<T>`:

**1. Auto-incrementing numeric concurrency token:**
```csharp
var query = Sql.Update<User>()
    .Set(u => u.Name, "Bob")
    .Where(u => u.Id == 42)
    .WithConcurrencyToken(u => u.Version, expectedValue: 3);
// → UPDATE "users" SET "name" = @p0, "version" = "version" + 1 WHERE "id" = @p1 AND "version" = @p2
```

**2. Explicit replacement token (GUID, timestamp, ETag):**
```csharp
var query = Sql.Update<User>()
    .Set(u => u.Name, "Bob")
    .Where(u => u.Id == 42)
    .WithConcurrencyToken(u => u.ConcurrencyStamp, currentStamp, Guid.NewGuid());
```

**3. Atomic conflict detection in Dapper:**
```csharp
await connection.ExecuteWithConcurrencyCheckAsync(query, compiler, transaction);
// Throws DbConcurrencyException when 0 rows are affected
```

## Consequences

### Positive
- ✅ Lost-update prevention with minimal boilerplate
- ✅ Consistent with DDD aggregate optimistic locking invariants
- ✅ Works identically across PostgreSQL, SQL Server, MySQL, MariaDB, SQLite, and Oracle

### Trade-Offs
- ❌ Callers using raw `connection.ExecuteAsync` instead of `ExecuteWithConcurrencyCheckAsync` must check `rowsAffected == 0` themselves

## Dialect Notes
- SQL Server `ROWVERSION` / `TIMESTAMP` — binary, auto-updated by server; read-back via `OUTPUT INSERTED.ts`
- PostgreSQL `xmin` — system column; free but not portable
- Standard approach: `INT version` + increment on every UPDATE (portable, explicit)

## Reconsideration Criteria
If multiple users report concurrency-related data corruption bugs caused by lack of support, reprioritize to v0.7.

## References
- [FEATURE_MATRIX.md §25 — Master Backlog P2](../master-feature-matrix.md)
- [ADR-007: No Change Tracking](./adr-007-no-change-tracking.md) — `ApplyDiff()` context
- [ADR-006: Source Generator Strategy](./adr-006-source-generator-strategy.md)
