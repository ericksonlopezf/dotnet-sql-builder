# Level 08: Custom Extensibility & Seam Replacement

## 1. Purpose
Demonstrates complete, compilable custom implementations of every primary extensibility seam in `EricksonLopez.SqlBuilder`:
- `ITypeHandler` (`TagCollectionTypeHandler` backed by Native AOT `ShowcaseJsonContext`).
- `IParameterManager` (`LoggingParameterManager` intercepting `Add` and `AddNamed`).
- `ISqlFilter<T>` (`PriceAboveFilter`, `ActiveNameFilter`).
- `SqlVisitorBase` (`AuditingSqlVisitor` inspecting AST nodes).
- `IQueryFingerprinter` (`DeterministicQueryFingerprinter`).
- `IColumnSelectionRule<T>` (`SkipColumnZeroRule<TEntity>` using `RulePhase.Phase4Overrides`, `ColumnSelectionContext<T>.Exclude`, and `Include`).
- `IBulkStrategy` (`NoOpCustomBulkStrategy` registered via `DapperExtensions.RegisterBulkStrategy`).

---

## Reference

**Source:** [`Levels/Level08_ExtensibilityAndSeams.cs`](../../samples/EricksonLopez.SqlBuilder.Showcase/Levels/Level08_ExtensibilityAndSeams.cs)
