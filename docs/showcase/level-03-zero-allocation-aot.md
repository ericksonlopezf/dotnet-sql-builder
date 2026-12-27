# Level 03: Real-World Domain Scenarios (Analytics, CTEs & Mutations)

## 1. Purpose
Demonstrates production reporting and domain mutation patterns using immutable ASTs:
- **CTEs & Recursive CTEs**: `CTE(name, query, MaterializationHint)` and `RecursiveCTE`.
- **Window Functions**: All 18 `Window.*` factories (`RowNumber`, `Rank`, `DenseRank`, `Ntile`, `Lag`, `Lead`, `Sum`, `Avg`, `Count`, `Min`, `Max`, `FirstValue`, `LastValue`, `NthValue`, `CumeDist`, `PercentRank`, `StdDev`, `Variance`) plus `Filter(...)` overloads.
- **OLAP Groupings & Aggregates**: `GroupByRollup`, `GroupByCube`, `GroupingSets`, `AsCount`, `AsSum`, `AsAvg`, `AsMin`, `AsMax`, `Having` / `OrHaving`.
- **Temporal & Differential Operations**: `WhereDate`, `WhereYear`, `WhereMonth`, `WhereDay`, `WhereColumns`, `NullsPosition`, `ApplyDiff`, and `DefaultValues`.

---

## 2. Analytical Pipeline

```mermaid
flowchart LR
    Base["Sql.From&lt;DomainEmployee&gt;()"] --> CTE["CTE / RecursiveCTE (MaterializationHint)"]
    CTE --> Win["Window Functions + Filter()"]
    Win --> Group["GroupByRollup / Cube / GroupingSets"]
    Group --> Compile["Build(PostgreSqlCompiler / SqlServerCompiler)"]
```

---

## Reference

**Source:** [`Levels/Level03_RealWorldDomainScenarios.cs`](../../samples/EricksonLopez.SqlBuilder.Showcase/Levels/Level03_RealWorldDomainScenarios.cs)
