# Package Architecture Reference — EricksonLopez.SqlBuilder

> **Purpose:** Documents the NuGet package graph, dependency rules, and composition strategies.
> Aligned with [ADR-009](decisions/adr-009-dialect-isolation-separate-packages.md),
> [ADR-003](decisions/adr-003-polly-not-core-dependency.md), and the `16` packable `v3.0.0` NuGet packages.

---

## Package Graph

```
EricksonLopez.SqlBuilder.Abstractions          (runtime deps: EricksonLopez.Result)
        │
        ▼
EricksonLopez.SqlBuilder                       (core AST + compilers + Pagination.Abstractions + Logging.Abstractions + ObjectPool)
        │
        ├──► EricksonLopez.SqlBuilder.SqlServer
        ├──► EricksonLopez.SqlBuilder.PostgreSql
        ├──► EricksonLopez.SqlBuilder.MySql
        ├──► EricksonLopez.SqlBuilder.MariaDb
        ├──► EricksonLopez.SqlBuilder.Sqlite
        ├──► EricksonLopez.SqlBuilder.Oracle
        ├──► EricksonLopez.SqlBuilder.Aot          (zero-reflection ADO.NET execution)
        ├──► EricksonLopez.SqlBuilder.Pagination   (EricksonLopez.Pagination integration)
        ├──► EricksonLopez.SqlBuilder.OpenTelemetry (requires OpenTelemetry.Api)
        ├──► EricksonLopez.SqlBuilder.Testing      (xUnit, Verify.Xunit, Testcontainers, Bogus)
        │
        ├──► EricksonLopez.SqlBuilder.Dapper       (requires Dapper, Microsoft.Extensions.Resilience)
        │
        └──► EricksonLopez.SqlBuilder.Dapper.Aot   (NativeAOT Dapper.AOT integration)

EricksonLopez.SqlBuilder.SourceGenerators      (build-time only; netstandard2.0; no runtime dep)
EricksonLopez.SqlBuilder.Analyzers             (build-time only; netstandard2.0; Roslyn)
EricksonLopez.SqlBuilder.Benchmarks            (internal; not shipped to NuGet)
```

---

## Package Descriptions

### `EricksonLopez.SqlBuilder.Abstractions`

- **Role:** Common interfaces, node types, and compiler contracts
- **Runtime deps:** `EricksonLopez.Result`
- **Key types:** `ISqlQuery`, `IAstQuery`, `ISqlNode`, `ISqlCompiler`, `ISqlVisitor`, `ISqlRenderer`, `IParameterManager`, `ITypeHandler`, `ProviderCapability`
- **AOT:** ✅ Fully AOT compatible

---

### `EricksonLopez.SqlBuilder` (Core)

- **Role:** AST query builders, expression visitor, base compiler, parameter management
- **Runtime deps:** `EricksonLopez.SqlBuilder.Abstractions`, `EricksonLopez.Pagination.Abstractions`, `System.Collections.Immutable`, `Microsoft.Extensions.Logging.Abstractions`, `Microsoft.Extensions.ObjectPool`
- **Key types:** `SelectQuery<T>`, `InsertQuery<T>`, `UpdateQuery<T>`, `DeleteQuery<T>`, `RawQuery`, `SqlCompilerBase`, `SqlCompilerVisitor`, `SqlExpressionVisitor`, `AotSqlRendererBase`, `BulkBuilder<T>`, `WindowBuilder<T>`, `Sql` (entry point)
- **AOT:** ✅ Core + SrcGen path (`SqlExpressionVisitor` evaluates expressions directly via AST without `Expression.Compile()`)

---

### `EricksonLopez.SqlBuilder.SqlServer`

- **Role:** T-SQL dialect compiler
- **Runtime deps:** `EricksonLopez.SqlBuilder`, `Microsoft.Data.SqlClient`
- **Key types:** `SqlServerCompiler`, `SqlServerVisitor`, `SqlServerRenderer`, `SqlBulkCopyStrategy<T>`
- **Special:** `OUTPUT INSERTED.*` / `OUTPUT DELETED.*`, `CROSS APPLY`, `OUTER APPLY`, `OFFSET … FETCH NEXT … ROWS ONLY`
- **AOT:** ✅ Fully AOT compatible

---

### `EricksonLopez.SqlBuilder.PostgreSql`

- **Role:** PostgreSQL dialect compiler
- **Runtime deps:** `EricksonLopez.SqlBuilder`, `Npgsql`
- **Key types:** `PostgreSqlCompiler`, `PostgreSqlVisitor`, `PostgreSqlRenderer`, `CopyNode`
- **Special:** `DISTINCT ON`, `RETURNING`, `ON CONFLICT … DO UPDATE`, `LATERAL`, `UNNEST`, `COPY FROM`
- **AOT:** ✅ Fully AOT compatible

---

### `EricksonLopez.SqlBuilder.MySql`

- **Role:** MySQL dialect compiler
- **Runtime deps:** `EricksonLopez.SqlBuilder`, `MySqlConnector`
- **Key types:** `MySqlCompiler`, `MySqlVisitor`, `MySqlRenderer`
- **Special:** `ON DUPLICATE KEY UPDATE`, backtick quoting
- **AOT:** ✅ Fully AOT compatible

---

### `EricksonLopez.SqlBuilder.MariaDb`

- **Role:** MariaDB dialect compiler (`SEQUENCE`, `RETURNING`, MariaDB-specific bulk batching)
- **Runtime deps:** `EricksonLopez.SqlBuilder`, `MySqlConnector`
- **Key types:** `MariaDbCompiler`, `MariaDbVisitor`, `MariaDbRenderer`
- **Special:** Native `RETURNING` on `INSERT`/`DELETE`, backtick quoting
- **AOT:** ✅ Fully AOT compatible

---

### `EricksonLopez.SqlBuilder.Sqlite`

- **Role:** SQLite dialect compiler
- **Runtime deps:** `EricksonLopez.SqlBuilder`, `Microsoft.Data.Sqlite`
- **Key types:** `SqliteCompiler`, `SqliteVisitor`, `SqliteRenderer`
- **Special:** `ON CONFLICT … DO UPDATE`, `RETURNING`, `32,766` bind-parameter ceiling enforcement
- **AOT:** ✅ Fully AOT compatible

---

### `EricksonLopez.SqlBuilder.Oracle`

- **Role:** Oracle Database dialect compiler
- **Runtime deps:** `EricksonLopez.SqlBuilder`, `Oracle.ManagedDataAccess.Core`
- **Key types:** `OracleCompiler`, `OracleVisitor`, `OracleRenderer`, `OracleParameterManager`
- **Special:** UPPERCASE identifiers, `:named` params, `RETURNING … INTO :out_col`, `MERGE INTO` via raw escape hatch
- **AOT:** ⚠️ `EX-AOT-PARTIAL` — AST compilation is AOT-safe; `Oracle.ManagedDataAccess.Core` invokes internal reflection

---

### `EricksonLopez.SqlBuilder.Aot`

- **Role:** Zero-reflection ADO.NET query execution and `IDataReader` mapping helpers
- **Runtime deps:** `EricksonLopez.SqlBuilder`
- **Key types:** `AotQueryExecutor`, `AotConnectionExtensions`
- **AOT:** ✅ Fully AOT compatible (`IsAotCompatible = true`)

---

### `EricksonLopez.SqlBuilder.Dapper`

- **Role:** Dapper integration — execution extensions, compiler registry, diagnostics, and pagination helpers
- **Runtime deps:** `EricksonLopez.SqlBuilder`, `Dapper`, `EricksonLopez.Pagination`, `EricksonLopez.Pagination.Abstractions`, `Microsoft.Extensions.Logging.Abstractions`
- **Key types:** `DapperExtensions`, `ConnectionSqlExtensions`, `DapperPaginationExtensions`, `DapperMultiMappingExtensions`, `DapperConcurrencyExtensions`, `SqlBuilderDapperBulkExtensions`, `SqlBuilderDiagnostics`
- **AOT:** ⚠️ `EX-AOT-PARTIAL` — `QueryAsync<T>` uses Dapper reflection; `QueryAotAsync<T>` is AOT-safe

---

### `EricksonLopez.SqlBuilder.Dapper.Aot`

- **Role:** Reflection-free NativeAOT execution extensions for `IDbConnection` built over `SqlBuilder.Aot`
- **Runtime deps:** `EricksonLopez.SqlBuilder.Aot`, `EricksonLopez.SqlBuilder`, `EricksonLopez.SqlBuilder.Abstractions`
- **Key types:** `AotDapperExtensions`
- **AOT:** ✅ Fully AOT compatible (`IsAotCompatible = true`)

---

### `EricksonLopez.SqlBuilder.Pagination`

- **Role:** Keyset/cursor and offset pagination integration with `EricksonLopez.Pagination`
- **Runtime deps:** `EricksonLopez.SqlBuilder`, `EricksonLopez.Pagination`, `EricksonLopez.Pagination.Abstractions`
- **Key types:** `SqlBuilderPaginationExtensions`
- **AOT:** ✅ Fully AOT compatible

---

### `EricksonLopez.SqlBuilder.Testing`

- **Role:** Verification harness for AST snapshot, query assertion, and Testcontainers SQL execution tests
- **Runtime deps:** `EricksonLopez.SqlBuilder`, `xUnit`, `Verify.Xunit`, `Bogus`, `Testcontainers`
- **Key types:** `SnapshotAssert`, `QueryAssert`, `QueryComparer`, `GoldenFileAssert`, `SqliteFixture`, `PostgreSqlFixture`, `SqlServerFixture`
- **AOT:** ⚠️ `EX-AOT-PARTIAL` — test harness only (not intended for NativeAOT deployment)

---

### `EricksonLopez.SqlBuilder.SourceGenerators`

- **Role:** Incremental Roslyn source generators for AOT-safe entity metadata, typed filters, and multi-mapping
- **Runtime deps:** None (build-time tool package; `netstandard2.0`)
- **Key types:** `SqlEntityGenerator`, `FilterGenerator`, `MultiMapDescriptorGenerator`
- **Output:** `ISqlEntity`, `IStaticEntityMetadata<T>`, `GetReaderParser()`, `IBulkSerializer<T>`
- **ADR:** ADR-001 (Stryker exclusion), ADR-006 (strategy)

---

### `EricksonLopez.SqlBuilder.Analyzers`

- **Role:** 22 Roslyn diagnostic analyzers emitting 24 rules (`ESQL001–ESQL026`, `ELSB004`/`006`, `SQL0003`/`0004`/`0009`) plus 4 CodeFixProviders (`ESQL001`/`003`, `ESQL002`, `ESQL025`, `SQL0003`)
- **Runtime deps:** None (analyzer package; `netstandard2.0`)
- **Key rules:** `ESQL001–ESQL012`, `ESQL020–ESQL026`, `ELSB004`, `ELSB006`, `SQL0003`/`SQL0004`/`SQL0009`
- **ADR:** Each rule has an entry in `docs/decisions/index.md`

---

### `EricksonLopez.SqlBuilder.OpenTelemetry`

- **Role:** OTel integration for distributed tracing of SQL operations
- **Runtime deps:** `OpenTelemetry.Api`, `EricksonLopez.SqlBuilder`
- **Key types:** `SqlBuilderInstrumentation`
- **AOT:** ✅ Fully AOT compatible

---

## Dependency Rules (Enforced)

| Rule | Description |
|------|-------------|
| Core must not depend on Dapper | ADR-002 |
| Core must not depend on Polly | ADR-003 |
| Core must not depend on DI (`IServiceCollection`) or concrete logging sinks | ADR-023 |
| Each dialect package must only depend on Core, not other dialects | ADR-009 |
| Source Generators must have no runtime dependency | ADR-006 |
| Analyzers must have no runtime dependency | — |
| OpenTelemetry package must not be required by Core | — |

---

## Minimum Composition (Typical App)

```xml
<!-- Application targeting SQL Server + Native AOT (versions managed centrally in Directory.Packages.props): -->
<PackageReference Include="EricksonLopez.SqlBuilder.SqlServer" />
<PackageReference Include="EricksonLopez.SqlBuilder.Aot" />
<PackageReference Include="EricksonLopez.SqlBuilder.SourceGenerators" PrivateAssets="all" />
<PackageReference Include="EricksonLopez.SqlBuilder.Analyzers" PrivateAssets="all" />

<!-- Optional execution, pagination & telemetry integrations: -->
<PackageReference Include="EricksonLopez.SqlBuilder.Dapper.Aot" />
<PackageReference Include="EricksonLopez.SqlBuilder.Pagination" />
<PackageReference Include="EricksonLopez.SqlBuilder.OpenTelemetry" />
```

---

## Package Naming Convention

`EricksonLopez.SqlBuilder[.Subdomain[.Feature]]`

- `EricksonLopez.SqlBuilder` — core namespace root
- `EricksonLopez.SqlBuilder.<Dialect>` — per-database provider (`SqlServer`, `PostgreSql`, `MySql`, `MariaDb`, `Sqlite`, `Oracle`)
- `EricksonLopez.SqlBuilder.Aot` / `.Dapper` / `.Dapper.Aot` — execution adapters
- `EricksonLopez.SqlBuilder.<Capability>` — additive extensions (`Pagination`, `OpenTelemetry`, `Testing`)

---

*Update this document when new packages are added or dependency rules change.*
