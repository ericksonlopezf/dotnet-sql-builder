# Level 04: Advanced Pipelines, Joins & Compile-Time Roslyn Tooling

## 1. Purpose
Demonstrates end-to-end integration of compile-time Roslyn Source Generators and Analyzers alongside advanced relational composition:
- **Source Generators (`OutputItemType="Analyzer"`)**: Consumes `SqlEntityGenerator` (`TableName`, `Columns`, `SelectAllTemplate`, `PropertyMap`, `SqlAlias`, `Parser`, `GetReaderParser()`), `FilterGenerator` (`<Entity>Filter`, `<Entity>Filters`), and `MultiMapDescriptorGenerator` (`GetMultiMapReaderFactory()`, `GetTypedReaderFactory()`).
- **Roslyn Analyzers (`OutputItemType="Analyzer"`)**: Enforces `ESQL001`–`ESQL026`, `ELSB004`, `ELSB006`, and `SQL0003`–`SQL0009` at build time.
- **Join & Set Algebra**: `InnerJoin`, `LeftJoin`, `RightJoin`, `FullJoin`, `CrossJoin`, `Join<TOther>`, `JoinSubquery`, `LeftJoinSubquery`, `LateralJoin`, `LateralLeftJoin`, `CrossApply`, `OuterApply`, `Union`, `UnionAll`, `Intersect`, `IntersectAll`, `Except`, `ExceptAll`.
- **CASE & Result Wrapping**: `CaseExpressionBuilder`, `SelectCase`, `ToResultAsync`, and `ToPagedListAsync`.

---

## Reference

**Source:** [`Levels/Level04_PipelinesAndCompileTimeTooling.cs`](../../samples/EricksonLopez.SqlBuilder.Showcase/Levels/Level04_PipelinesAndCompileTimeTooling.cs)
