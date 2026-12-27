# Level 02: Configuration, Builders & Native AOT Serialization

## 1. Purpose
Demonstrates complete configuration of `SqlBuilderDiagnostics`, `BulkOptions`, `OracleDialectVersion`, `OracleParameterManager`, `SqlInterpolatedStringHandler` (`AppendLiteral` / `AppendFormatted`), Native AOT `JsonSerializerContext` serialization inside `ITypeHandler`, and `InsertBuilder<T>` / `UpdateBuilder<T>` with `IColumnSelectionRule<T>` (`ExcludeGeneratedRule<T>`, `ExcludePrimaryKeysRule<T>`, `IgnoreNullsRule<T>`, `OnlyColumnsRule<T>`, `ExceptColumnsRule<T>`).

---

## 2. Key Patterns

- **Diagnostics**: Configure `SqlBuilderDiagnostics.LoggerFactory`, `LogParameters`, and `SlowQueryThresholdMs`.
- **AOT JSON Serialization**: Use `System.Text.Json.Serialization.JsonSerializerContext` (`ShowcaseJsonContext`) inside `ITypeHandler` rather than reflection-based `JsonSerializer.Serialize`.
- **Column Selection Rules**: Compose deterministic `RulePhase` rules (`Phase1Baseline` .. `Phase4Overrides`) via `InsertBuilder<T>` and `UpdateBuilder<T>`.
- **Interpolated Handler**: `Sql.Raw($"...")` binds every interpolated hole to `@p0`, `@p1` via `SqlInterpolatedStringHandler`.

---

## Reference

**Source:** [`Levels/Level02_ConfigurationAndAotSerialization.cs`](../../samples/EricksonLopez.SqlBuilder.Showcase/Levels/Level02_ConfigurationAndAotSerialization.cs)
**Support Context:** [`Support/ShowcaseJsonContext.cs`](../../samples/EricksonLopez.SqlBuilder.Showcase/Support/ShowcaseJsonContext.cs)
