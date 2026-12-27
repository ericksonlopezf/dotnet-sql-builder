# EricksonLopez.SqlBuilder — Executable Showcase

> **Official executable documentation of the library.**
> Each level is a complete, compilable `ILevel` module in [`Levels/`](Levels/) demonstrating real library APIs with zero mocked adapters.

[![CI](https://github.com/ericksonlopezf/dotnet-sql-builder/actions/workflows/ci.yml/badge.svg)](https://github.com/ericksonlopezf/dotnet-sql-builder/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](../../LICENSE)
[![.NET 10](https://img.shields.io/badge/.NET-10.0-blue.svg)](https://dotnet.microsoft.com)

---

## Level Index

| Level | Source File | Mirror Doc | Description |
|---:|---|---|---|
| 00 | [`Levels/Level00_ConceptualFoundation.cs`](Levels/Level00_ConceptualFoundation.cs) | [`level-00-introduction.md`](../../docs/showcase/level-00-introduction.md) | Immutable AST invariants, lambda type safety, 6 SQL dialects, CRUD entry points, expression markers |
| 01 | [`Levels/Level01_QuickStart.cs`](Levels/Level01_QuickStart.cs) | [`level-01-basic-query-building.md`](../../docs/showcase/level-01-basic-query-building.md) | Minimal SQLite in-memory setup, Dapper registration, CRUD round-trip, connection-bound context |
| 02 | [`Levels/Level02_ConfigurationAndAotSerialization.cs`](Levels/Level02_ConfigurationAndAotSerialization.cs) | [`level-02-window-functions-and-ctes.md`](../../docs/showcase/level-02-window-functions-and-ctes.md) | `SqlBuilderDiagnostics`, `BulkOptions`, `OracleDialectVersion`, `SqlInterpolatedStringHandler`, AOT `JsonSerializerContext`, `ColumnSelectionRules` |
| 03 | [`Levels/Level03_RealWorldDomainScenarios.cs`](Levels/Level03_RealWorldDomainScenarios.cs) | [`level-03-zero-allocation-aot.md`](../../docs/showcase/level-03-zero-allocation-aot.md) | CTEs, Recursive CTEs, `MaterializationHint`, Window Functions, OLAP groupings, `NullsPosition`, `ApplyDiff` |
| 04 | [`Levels/Level04_PipelinesAndCompileTimeTooling.cs`](Levels/Level04_PipelinesAndCompileTimeTooling.cs) | [`level-04-advanced-integration.md`](../../docs/showcase/level-04-advanced-integration.md) | Roslyn Source Generators (`[SqlEntity]`, `FilterGenerator`, `MultiMapDescriptorGenerator`), Analyzers, Joins, `CaseExpressionBuilder`, `Result<T>` |
| 05 | [`Levels/Level05_ExecutionMechanicsAndBatching.cs`](Levels/Level05_ExecutionMechanicsAndBatching.cs) | [`level-05-processing.md`](../../docs/showcase/level-05-processing.md) | `BulkBuilder<T>`, `BulkInsertAsync`, `AotQueryExecutor`, `AotConnectionExtensions`, `AotDapperExtensions`, streaming, multi-mapping |
| 06 | [`Levels/Level06_FaultModelsAndErrorHandling.cs`](Levels/Level06_FaultModelsAndErrorHandling.cs) | [`level-06-error-handling.md`](../../docs/showcase/level-06-error-handling.md) | Exception hierarchy, safety guards (`WhereAll`), optimistic concurrency (`DbConcurrencyException`), jittered exponential retry |
| 07 | [`Levels/Level07_HighThroughputAndScalability.cs`](Levels/Level07_HighThroughputAndScalability.cs) | [`level-07-scalability.md`](../../docs/showcase/level-07-scalability.md) | Concurrent branching, `Span<char>` escaping, `stackalloc` masks, 6 AOT bulk renderers, keyset/window/cursor pagination |
| 08 | [`Levels/Level08_ExtensibilityAndSeams.cs`](Levels/Level08_ExtensibilityAndSeams.cs) | [`level-08-customization.md`](../../docs/showcase/level-08-customization.md) | Custom `ITypeHandler`, `IParameterManager`, `ISqlFilter<T>`, `SqlVisitorBase`, `IQueryFingerprinter`, `IColumnSelectionRule<T>`, `IBulkStrategy` |
| 09 | [`Levels/Level09_SatellitePackagesAndAdapters.cs`](Levels/Level09_SatellitePackagesAndAdapters.cs) | [`level-09-extensions.md`](../../docs/showcase/level-09-extensions.md) | PostgreSQL, MySQL, MariaDB, SQL Server, Oracle, SQLite, OpenTelemetry, `QueryAssert`, `TestDataSeeder` |
| 10 | [`Levels/Level10_EnterpriseArchitecture.cs`](Levels/Level10_EnterpriseArchitecture.cs) | [`level-10-enterprise-architecture.md`](../../docs/showcase/level-10-enterprise-architecture.md) | Clean Architecture (Domain, Application, Infrastructure, DI), `QueryContract`, `GetFingerprint`, AOT JSON telemetry snapshot |
| 11 | [`Levels/Level11_ComprehensiveApiCoverage.cs`](Levels/Level11_ComprehensiveApiCoverage.cs) | [`level-11-comprehensive-api-coverage.md`](../../docs/showcase/level-11-comprehensive-api-coverage.md) | Exhaustive public API, overload, enum, AST node, and testing-harness verification gate (100.00% AST coverage) |

---

## High-Level Architecture

```mermaid
flowchart TD
    subgraph Core["Public API - Core"]
        SQL["Sql.From&lt;T&gt;() / Insert / Update / Delete"]
        SQ["SelectQuery&lt;T&gt;"]
        IQ["InsertQuery&lt;T&gt;"]
        UQ["UpdateQuery&lt;T&gt;"]
        DQ["DeleteQuery&lt;T&gt;"]
        SQL --> SQ & IQ & UQ & DQ
    end

    subgraph Compilation["Dialect Compilation"]
        COMP["ISqlCompiler"]
        SQLITE["SqliteCompiler"]
        PG["PostgreSqlCompiler"]
        SS["SqlServerCompiler"]
        MY["MySqlCompiler / MariaDbCompiler"]
        ORA["OracleCompiler"]
        COMP --> SQLITE & PG & SS & MY & ORA
    end

    subgraph Execution["Execution & Materialization"]
        AOT["AotQueryExecutor / AotDapperExtensions"]
        DAP["DapperExtensions"]
        PAG["SqlBuilderPaginationExtensions"]
        OTEL["SqlBuilderInstrumentation"]
    end

    subgraph Roslyn["Compile-Time Roslyn Tooling"]
        SG["SqlEntityGenerator / FilterGenerator / MultiMapDescriptorGenerator"]
        AN["SqlBuilder.Analyzers (ESQL001-026, ELSB004, ELSB006, SQL0003-0009)"]
    end

    SQ & IQ & UQ & DQ --> COMP
    COMP --> AOT & DAP & PAG & OTEL
    SG -.->|"Generates AOT metadata"| SQ
    AN -.->|"Compile-time safety checks"| SQ & UQ & DQ
```

---

## Running the Showcase

```powershell
# Automated non-interactive run (CI / verification)
dotnet run --project samples/EricksonLopez.SqlBuilder.Showcase/EricksonLopez.SqlBuilder.Showcase.csproj -c Release -- --all

# Interactive console menu
dotnet run --project samples/EricksonLopez.SqlBuilder.Showcase/EricksonLopez.SqlBuilder.Showcase.csproj -c Release
```

The showcase executes all 12 levels autonomously using in-memory SQLite and deterministic AST compilation. No external database containers are required.

---

## Relationship with Official Documentation

| Showcase Area | Documentation in `docs/` |
|---|---|
| `Level00` - `Level01` | [`docs/getting-started.md`](../../docs/getting-started.md) |
| `Level02` - `Level04` | [`docs/cookbook.md`](../../docs/cookbook.md) |
| `Level05` - `Level07` | [`docs/performance.md`](../../docs/performance.md) |
| `Level08` - `Level10` | [`docs/architecture.md`](../../docs/architecture.md) and [`docs/showcase/functional-map.md`](../../docs/showcase/functional-map.md) |
| `Level11` | [`docs/showcase/api-inventory.md`](../../docs/showcase/api-inventory.md) and [`docs/api-reference.md`](../../docs/api-reference.md) |
