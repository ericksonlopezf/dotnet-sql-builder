# Level 09: Official Satellite Packages & Dialect Adapters

## 1. Purpose
Exercises all satellite packages distributed in `src/` within one cohesive workflow:
- **`EricksonLopez.SqlBuilder.PostgreSql`**: All 14 `PostgreSqlExtensions` (`DistinctOn`, `WhereILike`, `WhereJsonbContains`, `WhereJsonbExists`, `WhereJsonPath`, `WhereAny`, `WhereAll`, `WhereArrayContains`, `WhereArrayOverlaps`, `WherePgEnum`, `WhereComposite`, `FromUnnest`, `JoinLateral`, `SelectFilter`), `CopyQuery<T>`, and `PostgreSqlTypeHandlerRegistrar`.
- **`EricksonLopez.SqlBuilder.MySql` & `EricksonLopez.SqlBuilder.MariaDb`**: `WhereJsonExtract`, `SelectJsonArrayAgg`, `SelectJsonObjectAgg`, `WhereFullText`, `Page`, and `BuildOnDuplicateKeyUpdate`.
- **`EricksonLopez.SqlBuilder.Oracle` / `SqlServer` / `Sqlite`**: `SupportsCapability(ProviderCapability.*)` matrix across all 6 compilers.
- **`EricksonLopez.SqlBuilder.OpenTelemetry`**: `SqlBuilderInstrumentation.StartQueryActivity` and `ResolveDbSystem`.
- **`EricksonLopez.SqlBuilder.Testing`**: `QueryAssert.SqlMatchesSqlite`, `QueryComparer.Compare`, `TestDataSeeder.Generate`, `CustomerBuilder`, and `DiagnosticActivityScope`.

---

## Reference

**Source:** [`Levels/Level09_SatellitePackagesAndAdapters.cs`](../../samples/EricksonLopez.SqlBuilder.Showcase/Levels/Level09_SatellitePackagesAndAdapters.cs)
