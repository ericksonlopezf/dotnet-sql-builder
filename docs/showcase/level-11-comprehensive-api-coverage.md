# Level 11: Comprehensive Public API Coverage Gate

## 1. Purpose
Executable gate exercising every remaining public overload, constructor, AST node record, enum member, dialect bulk strategy, AOT executor overload, multi-mapping arity, and `EricksonLopez.SqlBuilder.Testing` helper across all 16 `src/` projects so `ShowcaseCoverageScanner` verifies **100.00% AST coverage (343/343 public methods, 0 uncovered)**.

---

## 2. Verification Scope

- **Enums & Attributes**: All members of `ColumnFlags` (Core & Abstractions), `RulePhase`, `SqlOperation`, `GroupByType`, `JoinType`, `MaterializationHint`, `NullsPosition`, `ProviderCapability`, `OracleDialectVersion`, plus all mapping attributes.
- **AST Nodes & Visitor**: All 39 `ISqlNode` records traversed via `SqlVisitorBase` and fingerprinted via `IQueryFingerprinter`.
- **AOT & Dapper Overloads**: `AotConnectionExtensions`, `AotDapperExtensions`, `DapperConcurrencyExtensions`, `DapperMultiMappingExtensions` (2..7 entities), and `BulkSqlResult`.
- **Dialect Renderers & Strategies**: All 6 dialect renderers (`PostgreSqlRenderer`, `SqlServerRenderer`, `MySqlRenderer`, `MariaDbRenderer`, `OracleRenderer`, `SqliteRenderer`) and copy/merge strategy signatures.
- **Testing Package**: `TestDataSeeder`, `ObjectMother`, `CustomerBuilder`/`ProductBuilder`/`OrderBuilder`/`UserBuilder`, `QueryAssert` across all dialects, `SnapshotAssert`, `GoldenFileAssert`, `QueryTestingExtensions`, `MockSqlCompiler`, and `CrudTestsBase`.

---

## Reference

**Source:** [`Levels/Level11_ComprehensiveApiCoverage.cs`](../../samples/EricksonLopez.SqlBuilder.Showcase/Levels/Level11_ComprehensiveApiCoverage.cs)
**Verified:** `dotnet run --project samples/EricksonLopez.SqlBuilder.Showcase/EricksonLopez.SqlBuilder.Showcase.csproj -c Release -- --all` exits `0` and `ShowcaseCoverageScanner --min-coverage 100` reports `343/343 (100.00%)`.
