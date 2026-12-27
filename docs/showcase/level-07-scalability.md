# Level 07: High-Throughput, Zero-Allocation & Scalability

## 1. Purpose
Demonstrates performance-critical query branching, pooled/stack-allocated rendering, and constant-time keyset pagination:
- **Thread-Safe Query Branching**: Parallel `Task.WhenAll` derivations sharing an immutable base `SelectQuery<T>` without locking.
- **Low-Allocation Primitives**: `ISqlCompiler.EscapeIdentifier(StringBuilder, ReadOnlySpan<char>)`, `stackalloc bool[]` masks with `ColumnSelectionEngine<T>.SelectColumns`, and `AotSqlRendererBase` (`RenderInsert`, `RenderUpdate`).
- **All 6 Dialect Bulk Renderers**: `PostgreSqlRenderer`, `SqlServerRenderer`, `MySqlRenderer`, `MariaDbRenderer`, `OracleRenderer`, and `SqliteRenderer` (honoring per-dialect `NotSupportedException` scope boundaries).
- **Deep-Page Scalability**: `Seek<T>`, composite `SeekAfter` / `SeekBefore` with `CursorKey`, `WindowPage`, and `EricksonLopez.SqlBuilder.Pagination` (`Paginate`, `ApplyCursor`, `ToPagedList`, `ToCursorPagedList`).

---

## Reference

**Source:** [`Levels/Level07_HighThroughputAndScalability.cs`](../../samples/EricksonLopez.SqlBuilder.Showcase/Levels/Level07_HighThroughputAndScalability.cs)
