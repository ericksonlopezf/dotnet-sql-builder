# Level 05: Execution Mechanics, Batching, AOT & Streaming

## 1. Purpose
Demonstrates high-throughput execution mechanics across both Native AOT and Dapper pipelines:
- **Bulk Operations**: `Sql.Bulk<T>(...)` (`WithBatchSize`, `IgnoreNulls`, `ExcludeGenerated`, `Only`, `Insert`, `Update`, `Upsert`, `Merge`, `InsertIgnore`), `BulkInsertAsync`, `ExecuteBulkAsync`, and PostgreSQL `UNNEST` rendering via `PostgreSqlRenderer.RenderBulkInsert`.
- **Scope Boundary**: `SqliteRenderer.RenderBulkInsert` throws `NotSupportedException` because SQLite lacks a native array/TVP bulk protocol; use `Sql.BulkInsert(entities)` multi-row `INSERT` for SQLite.
- **Zero-Reflection Native AOT**: `AotQueryExecutor`, `AotConnectionExtensions`, and `AotDapperExtensions` executing pre-compiled `SqlResult` queries with `T.GetReaderParser()`.
- **Streaming & Multi-Mapping**: `ToStreamAsync`, `QueryStreamAsync`, `QuerySequentialAsync`, `DapperMultiMappingExtensions`, and `CancellationToken` propagation.

---

## 2. Bulk & Streaming Pipeline

```mermaid
flowchart LR
    DATA["Entity Collection"] --> BULK["Sql.Bulk&lt;T&gt;() / Sql.BulkInsert&lt;T&gt;()"]
    BULK --> COMPILER["ISqlCompiler / PostgreSqlRenderer (UNNEST)"]
    COMPILER --> DB[("IDbConnection")]

    subgraph Streaming["Streaming Read Path"]
        STREAM["SelectQuery&lt;T&gt;.ToStreamAsync(conn)"] --> AE["IAsyncEnumerable&lt;T&gt;"]
        AE --> PROC["Item-by-item processing with CancellationToken"]
    end
```

---

## Reference

**Source:** [`Levels/Level05_ExecutionMechanicsAndBatching.cs`](../../samples/EricksonLopez.SqlBuilder.Showcase/Levels/Level05_ExecutionMechanicsAndBatching.cs)
