# AOT Audit Report — EricksonLopez.SqlBuilder

> **Purpose:** Documents the NativeAOT compatibility scope, verified limitations (`EX-AOT-PARTIAL`),
> and the CI Native AOT gate across the `16` packable `v3.0.0` packages.
> Aligned with [ADR-013](decisions/adr-013-aot-guarantees.md) and `.github/workflows/aot-smoke-test.yml`.

---

## Executive Summary

EricksonLopez.SqlBuilder is **NativeAOT-first** across core query building, dialect compilation (`SqlServer`, `PostgreSql`, `MySql`, `MariaDb`, `Sqlite`), Source-Generator-backed entity metadata, `SqlBuilder.Aot`, `SqlBuilder.Dapper.Aot`, `SqlBuilder.Pagination`, and `SqlBuilder.OpenTelemetry`.

Three packages carry explicit **`EX-AOT-PARTIAL`** boundaries:
1. **`EricksonLopez.SqlBuilder.Dapper`**: standard `QueryAsync<T>` delegates to Dapper reflection; use `QueryAotAsync<T>`, `EricksonLopez.SqlBuilder.Aot`, or `EricksonLopez.SqlBuilder.Dapper.Aot` for Native AOT.
2. **`EricksonLopez.SqlBuilder.Oracle`**: AST generation is AOT-safe, while `Oracle.ManagedDataAccess.Core` uses internal reflection outside library control.
3. **`EricksonLopez.SqlBuilder.Testing`**: test harness dependency stack (`xUnit`, `Bogus`, `Testcontainers`) is not intended for Native AOT production publishing.

---

## Component Compatibility Table

| Component | Package | AOT Status | Mechanism | Notes |
|-----------|---------|-----------|-----------|-------|
| `SelectQuery<T>` / `InsertQuery<T>` / `UpdateQuery<T>` / `DeleteQuery<T>` | Core | ✅ Fully AOT | Immutable `record` AST with `ImmutableArray` | |
| `SqlCompilerBase` / dialect visitors | Core + Dialects | ✅ Fully AOT | Zero reflection in compilation | |
| `SqlExpressionVisitor` | Core | ✅ Fully AOT | Direct AST closure traversal | Eliminates `Expression.Compile()` overhead |
| `SqlEntityCache<T>` (with `[SqlEntity]`) | Core + SrcGen | ✅ Fully AOT | Static generic initialization from SrcGen metadata | |
| `SqlEntityCache<T>` (without `[SqlEntity]`) | Core | ⚠️ `[RequiresDynamicCode]` | Reflection fallback guarded explicitly | Use `[SqlEntity]` for strict AOT |
| `[SqlEntity]` Source Generator output | SrcGen | ✅ Fully AOT | Compile-time `GetReaderParser()`, `IStaticEntityMetadata<T>`, `IBulkSerializer<T>` | |
| `AotSqlRendererBase.RenderInsert<T>()` | Core | ✅ Fully AOT | `IStaticEntityMetadata<T>` from SrcGen | |
| `AotSqlRendererBase.RenderUpdate<T>()` | Core | ✅ Fully AOT | `IStaticEntityMetadata<T>` from SrcGen | |
| `BulkBuilder<T>` (AOT path) | Core + SrcGen | ✅ Fully AOT | `IBulkSerializer<T>` from SrcGen | |
| `AotQueryExecutor` / `QueryAotAsync<T>` | `SqlBuilder.Aot` / `Dapper` | ✅ Fully AOT | Generated `GetReaderParser()` / `Func<IDataReader, T>` | |
| `AotDapperExtensions` | `SqlBuilder.Dapper.Aot` | ✅ Fully AOT | Reflection-free `IDbConnection` extensions | |
| `QueryAsync<T>` (standard Dapper) | `SqlBuilder.Dapper` | ⚠️ `EX-AOT-PARTIAL` | Dapper reflection mapper | Use `SqlBuilder.Aot` or `Dapper.Aot` |
| `OracleCompiler` / `OracleBulkCopyStrategy` | `SqlBuilder.Oracle` | ⚠️ `EX-AOT-PARTIAL` | `Oracle.ManagedDataAccess.Core` internals | AST compilation itself is AOT-safe |
| `ParameterManager` | Core | ✅ Fully AOT | Dictionary / spans; no reflection | |
| `SqlBuilderPaginationExtensions` | `SqlBuilder.Pagination` | ✅ Fully AOT | Typed cursor/keyset pagination | |
| Roslyn Analyzers | Analyzers | ✅ Build-Time Tool | Roslyn analysis; `netstandard2.0` compile-time | |
| `SqlBuilderInstrumentation` | OpenTelemetry | ✅ Fully AOT | `ActivitySource` — zero reflection | |
| `SnapshotAssert` / `QueryAssert` | `SqlBuilder.Testing` | ⚠️ `EX-AOT-PARTIAL` | xUnit / Verify / Testcontainers harness | Test-only package |

---

## NativeAOT CI Verification (`aot-smoke-test.yml`)

Native AOT compilation and execution are enforced continuously in CI via `.github/workflows/aot-smoke-test.yml` using `tests/EricksonLopez.SqlBuilder.AotSmokeTest`:

```bash
# Publish and execute the Native AOT smoke test binary
dotnet publish tests/EricksonLopez.SqlBuilder.AotSmokeTest/EricksonLopez.SqlBuilder.AotSmokeTest.csproj \
  -c Release -r linux-x64 --self-contained \
  -p:TreatWarningsAsErrors=true

./aot-output/EricksonLopez.SqlBuilder.AotSmokeTest
```

`DOTNET_EnableAotCompilationWarningsAsErrors=true` ensures zero `IL2026` / `IL3050` warnings reach `main`.

---

## AOT Compatibility Path per Scenario

### Scenario 1: Pure Query Building (No Execution)

```csharp
// ✅ Fully NativeAOT safe — zero reflection
var query = Sql.From<Order>()
    .Where(o => o.Total > 100m)
    .OrderBy(o => o.CreatedAt)
    .Limit(20);

var result = query.Build(new SqlServerCompiler());
```

### Scenario 2: AOT Execution with Source Generators

```csharp
// ✅ Fully NativeAOT safe using generated GetReaderParser()
var rows = await connection.QueryAotAsync(
    Sql.From<Order>().Where(o => o.Active),
    Order.GetReaderParser(),
    compiler);

[SqlEntity("orders")]
public partial class Order
{
    public int Id { get; set; }
    public bool Active { get; set; }
}
```

### Scenario 3: Standard Dapper (Reflection Fallback)

```csharp
// ⚠️ Not NativeAOT — uses standard Dapper reflection mapper (EX-AOT-PARTIAL)
var orders = await connection.QueryAsync<Order>(
    Sql.From<Order>().Where(o => o.Active),
    compiler);
```

### Scenario 4: AOT Bulk Insert

```csharp
// ✅ Fully NativeAOT safe (with [SqlEntity] and SourceGenerators)
var result = new BulkBuilder<Order>()
    .WithStrategy(new SqlBulkCopyStrategy<Order>())
    .Insert(orders)
    .Build(compiler);
```

---

*This document must be updated after each change to Source Generator output, compiler visitor logic, or `EX-AOT-PARTIAL` package boundaries.*
