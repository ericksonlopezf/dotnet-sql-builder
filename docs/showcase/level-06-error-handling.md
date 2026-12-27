# Level 06: Fault Models, Concurrency Guards & Recovery

## 1. Purpose
Demonstrates deterministic failure modeling, optimistic concurrency checks, safety guards, and bounded retry recovery:
- **Domain Exception Taxonomy**: `SqlBuilderException`, `SqlSafetyException`, `SqlSyntaxException`, `SqlValidationException`, and `DbConcurrencyException` (`EntityTypeName`, `RowsAffected`).
- **Optimistic Concurrency**: `WithConcurrencyToken(selector, expectedValue)` and `WithConcurrencyToken(selector, expectedValue, newValue)` paired with `ExecuteWithConcurrencyCheckAsync<T>`.
- **Transient vs. Permanent Fault Classification**: Bounded retry with jittered exponential backoff (`RandomNumberGenerator.GetInt32`) outside transaction scopes (`ESQL012`).
- **Unbounded DML Guards**: Explicit `.WhereAll()` opt-in required for whole-table `UPDATE`/`DELETE`.

---

## 2. Concurrency & Recovery Flow

```mermaid
flowchart TD
    Q["UpdateQuery&lt;T&gt;.WithConcurrencyToken(...)"] --> EXEC["ExecuteWithConcurrencyCheckAsync&lt;T&gt;(conn)"]
    EXEC --> CHECK{"RowsAffected > 0?"}
    CHECK -- "Yes" --> OK["Committed"]
    CHECK -- "No" --> FAIL["Throw DbConcurrencyException"]
    FAIL --> RETRY["Bounded Exponential Backoff + Jitter"]
```

---

## Reference

**Source:** [`Levels/Level06_FaultModelsAndErrorHandling.cs`](../../samples/EricksonLopez.SqlBuilder.Showcase/Levels/Level06_FaultModelsAndErrorHandling.cs)
