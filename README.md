# EricksonLopez.SqlBuilder

Immutable, Native AOT-first SQL query builder and high-performance execution ecosystem for .NET 10 LTS. Features type-safe AST compilation, zero-reflection source generators, Roslyn analyzers, and dialect compilers for PostgreSQL, SQL Server, MySQL, MariaDB, SQLite, and Oracle.

[![CI](https://img.shields.io/github/actions/workflow/status/ericksonlopezf/dotnet-sql-builder/ci.yml?branch=main&style=for-the-badge&logo=githubactions&logoColor=white&label=CI)](https://github.com/ericksonlopezf/dotnet-sql-builder/actions)
[![Coverage](https://img.shields.io/codecov/c/github/ericksonlopezf/dotnet-sql-builder?style=for-the-badge&logo=codecov&logoColor=white)](https://codecov.io/gh/ericksonlopezf/dotnet-sql-builder)
[![Quality Gate](https://img.shields.io/sonar/quality_gate/ericksonlopezf_dotnet-sql-builder?server=https%3A%2F%2Fsonarcloud.io&style=for-the-badge&logo=sonarcloud&logoColor=white)](https://sonarcloud.io/summary/new_code?id=ericksonlopezf_dotnet-sql-builder)
[![Mutation Score](https://img.shields.io/badge/Mutation_Score-100%25-brightgreen?style=for-the-badge&logo=stryker&logoColor=white)](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/ci-cd.md)
[![NuGet](https://img.shields.io/nuget/v/EricksonLopez.SqlBuilder?style=for-the-badge&logo=nuget&logoColor=white&color=512BD4)](https://www.nuget.org/packages/EricksonLopez.SqlBuilder)
[![NuGet Downloads](https://img.shields.io/nuget/dt/EricksonLopez.SqlBuilder?style=for-the-badge&logo=nuget&logoColor=white&color=004880)](https://www.nuget.org/packages/EricksonLopez.SqlBuilder)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg?style=for-the-badge)](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/LICENSE)
[![.NET](https://img.shields.io/badge/.NET_10_LTS-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com)
[![NativeAOT](https://img.shields.io/badge/NativeAOT-Compatible-brightgreen?style=for-the-badge)](https://learn.microsoft.com/en-us/dotnet/core/deploying/native-aot)

---

**EricksonLopez.SqlBuilder** is an immutable, Native AOT-first SQL builder and execution library suite for **.NET 10 LTS**. It eliminates the runtime memory overhead, hidden state, and impedance mismatch of heavy ORMs while providing compile-time type safety over fragile, error-prone raw SQL strings. By modeling SQL queries as an immutable Abstract Syntax Tree (AST) compiled through dialect-specific visitors, it enables deterministic query composition, strict Native AOT execution with zero-reflection mappers via C# Source Generators, compile-time SQL safety enforcement via Roslyn Analyzers, and native high-speed bulk data ingestion across 6 database engines: **SQL Server**, **PostgreSQL**, **MySQL**, **MariaDB**, **SQLite**, and **Oracle**.

---

## Table of Contents

- [What Problem It Solves](#-what-problem-it-solves)
- [Key Features](#-key-features)
- [Ecosystem](#-ecosystem)
  - [Published Packages](#published-packages-nugetorg)
  - [Internal & Benchmark Projects](#internal--benchmark-projects)
  - [Recommended Architectural Stacks](#recommended-architectural-stacks)
- [Documentation](#-documentation)
  - [Thematic Technical Guides (Guides 02 to 14)](#-thematic-technical-guides-guides-02-to-14)
  - [Step-by-Step Interactive Showcase (Levels 00 to 11)](#-step-by-step-interactive-showcase-levels-00-to-11)
  - [Technical Reference & Architecture Guides](#-technical-reference--architecture-guides)
- [Installation](#-installation)
- [Quick Start](#-quick-start)
  - [1. Configure Source Generators in `.csproj`](#1-configure-source-generators-in-csproj)
  - [2. Define Strongly-Typed Entity](#2-define-strongly-typed-entity)
  - [3. Option A: Pure Native AOT Execution (Zero Reflection)](#3-option-a-pure-native-aot-execution-zero-reflection)
  - [4. Option B: High-Performance Dapper Execution](#4-option-b-high-performance-dapper-execution)
  - [5. Safe Immutable Query Composition](#5-safe-immutable-query-composition)
- [Core Use Cases](#-core-use-cases)
  - [Use Case 1: Clean Architecture / CQRS Query Handlers](#use-case-1-clean-architecture--cqrs-query-handlers)
  - [Use Case 2: Multi-Step Domain Pipelines with Safe Branching](#use-case-2-multi-step-domain-pipelines-with-safe-branching)
  - [Use Case 3: Keyset / Seek Pagination for High-Throughput APIs](#use-case-3-keyset--seek-pagination-for-high-throughput-apis)
  - [Use Case 4: Native High-Performance Bulk Data Ingestion](#use-case-4-native-high-performance-bulk-data-ingestion)
  - [Use Case 5: Complex Analytical Queries with Window Functions](#use-case-5-complex-analytical-queries-with-window-functions)
  - [Use Case 6: Common Table Expressions (CTEs) & Recursive Hierarchies](#use-case-6-common-table-expressions-ctes--recursive-hierarchies)
  - [Use Case 7: Dialect-Aware Mutations (RETURNING / OUTPUT / Upsert)](#use-case-7-dialect-aware-mutations-returning--output--upsert)
  - [Use Case 8: INSERT INTO ... SELECT (InsertFrom)](#use-case-8-insert-into--select-insertfrom)
- [Configuration & Integrations](#-configuration--integrations)
  - [ASP.NET Core Minimal APIs Integration](#aspnet-core-minimal-apis-integration)
  - [OpenTelemetry Distributed Tracing](#opentelemetry-distributed-tracing)
  - [Native AOT Serialization & Trimming Setup](#native-aot-serialization--trimming-setup)
  - [Dapper Synergy & DynamicParameters Cookbook](#-dapper-synergy--dynamicparameters-cookbook)
  - [Roslyn Diagnostic Analyzers Catalog](#roslyn-diagnostic-analyzers-catalog)
- [Testing & Quality](#-testing--quality)
  - [Fluent Query Assertion API](#fluent-query-assertion-api)
  - [Testcontainers Multi-Engine Integration Fixtures](#testcontainers-multi-engine-integration-fixtures)
  - [Snapshot Testing with Golden Files](#snapshot-testing-with-golden-files)
  - [Mutation Testing & Quality Scorecard](#mutation-testing--quality-scorecard)
- [Performance Benchmarks](#-performance-benchmarks)
  - [Query Compilation & Materialization Benchmarks](#query-compilation--materialization-benchmarks)
  - [Executing Benchmarks Locally](#executing-benchmarks-locally)
- [Compatibility & Technical Matrix](#-compatibility--technical-matrix)
  - [Framework & Native AOT Support Matrix](#framework--native-aot-support-matrix)
  - [Dialect Feature Support Matrix](#dialect-feature-support-matrix)
- [Architecture & Design Principles](#-architecture--design-principles)
  - [AST Compilation & Execution Pipeline](#ast-compilation--execution-pipeline)
  - [Modular Package Dependency Graph](#modular-package-dependency-graph)
  - [Core Architectural Invariants](#core-architectural-invariants)
  - [Concurrency, Thread Safety & Memory Model](#-concurrency-thread-safety--memory-model)
  - [Security Model & Threat Invariants](#-security-model--threat-invariants)
  - [Architectural Boundaries & Non-Goals](#architectural-boundaries--non-goals)
- [Best Practices & Anti-Patterns](#-best-practices--anti-patterns)
- [Troubleshooting & Common Pitfalls](#-troubleshooting--common-pitfalls)
- [Part of the EricksonLopez Ecosystem](#-part-of-the-ericksonlopez-ecosystem)
- [Contributing](#-contributing)
- [License](#-license)

---

## 🎯 What Problem It Solves

Modern .NET data access architectures frequently suffer from five structural challenges:

1. **The Hidden Overhead of Heavy ORMs**: Full ORMs introduce complex change trackers, non-deterministic LINQ-to-SQL translation bugs, unexpected $N+1$ queries, and substantial memory allocations that degrade high-throughput microservices.
2. **Fragile Magic Strings & SQL Injection**: Handcrafted SQL strings lack refactoring safety, column name verification, and type checking, creating severe security vulnerabilities and runtime failures when database schemas evolve.
3. **JIT & Reflection Barriers in Native AOT**: Traditional data access frameworks rely extensively on `System.Reflection.Emit`, `DynamicMethod`, or runtime type scanning, causing fatal trimming warnings (IL2026/IL3050) and runtime crashes in Native AOT and containerized environments.
4. **Cross-Dialect Syntax Fragmentation**: SQL engines differ radically in pagination syntax (`LIMIT/OFFSET` vs `OFFSET...FETCH` vs `ROWNUM`), upsert semantics (`ON CONFLICT` vs `ON DUPLICATE KEY UPDATE` vs `MERGE`), identity return (`OUTPUT` vs `RETURNING`), and identifier quoting (`[...]` vs `"..."` vs `` `...` ``).
5. **Unbounded DML Disasters**: Accidental execution of `DELETE` or `UPDATE` statements without a `WHERE` clause can silently destroy entire production tables in milliseconds.

### How EricksonLopez.SqlBuilder Solves This

- **Deterministic Immutable AST**: Every query builder invocation returns an immutable record instance, guaranteeing thread safety, zero cross-thread mutation bugs, and safe query branching without side effects.
- **Compile-Time C# Expressions**: Queries are written as strongly-typed C# lambda expressions (`u => u.IsActive && u.Age >= 18`), enabling instant compiler feedback and automated IDE refactoring.
- **Zero-Reflection Native AOT Path**: C# Source Generators analyze `[SqlEntity]` models at build time to generate static metadata, zero-allocation column maps, and strongly-typed `IDataReader` parsers.
- **Transpilation across 6 Dialects**: A single portable query AST compiles accurately into native SQL for SQL Server, PostgreSQL, MySQL, MariaDB, SQLite, and Oracle.
- **Roslyn SQL Safety Analyzers**: Built-in compile-time analyzers (`ESQL001`–`ESQL026`, `ELSB004`, `ELSB006`, `SQL0003`–`SQL0009`) block unbounded `DELETE`/`UPDATE` operations, unsafe string concatenations, and invalid transaction retry configurations at build time.
- **Native High-Speed Bulk Operations**: Leverages dedicated database transport protocols (`SqlBulkCopy`, `NpgsqlBinaryImporter COPY`, and `MySqlBatch`) for maximum ingestion throughput.

---

## ⚡ Key Features

- 🚀 **Immutable AST & Thread-Safe Composition**: Query objects (`SelectQuery<T>`, `InsertQuery<T>`, etc.) are immutable records using `with`-expressions. Base queries can be shared across concurrent pipelines safely.
- ⚡ **Native AOT & Trimming Compliant**: Zero reliance on runtime `Emit` or reflection in the core and AOT execution paths (`IsAotCompatible=true`, `EnableTrimAnalyzer=true`).
- 🛡️ **Built-In Roslyn Analyzers**: Real-time IDE diagnostics and CI quality gates catching unsafe SQL concatenations, unindexed queries, and destructive mutations.
- 🌐 **6 First-Class Dialect Compilers**: Independent compiler packages for SQL Server, PostgreSQL, MySQL, MariaDB, SQLite, and Oracle following a strict pay-for-play dependency model.
- 📊 **Advanced SQL DSL**: Native support for Window Functions, Common Table Expressions (CTEs), Recursive CTEs, LATERAL Joins, CROSS/OUTER APPLY, CASE expressions, and Set Operations (`UNION`, `INTERSECT`, `EXCEPT`).
- 📑 **Keyset & Seek Pagination**: Constant-time $O(1)$ performance over multi-million row datasets via composite cursor keys (`SeekAfter` / `SeekBefore`), alongside classic offset and window pagination.
- 📦 **Native High-Speed Bulk Ingestion**: Optimized bulk drivers utilizing TDS streams, PostgreSQL binary `COPY`, and MySQL batch execution.
- 📡 **Enterprise Observability**: Full OpenTelemetry distributed tracing integration with semantic database activity attributes and performance counters.
- 🔌 **Flexible Execution Models**: Companion packages for both standard Dapper workflows and reflection-free ADO.NET execution.

---

## 📦 Ecosystem

### Published Packages (NuGet.org)

| Package | Version | Description | Target Frameworks | AOT Safe |
|---|:---:|---|:---:|:---:|
| [`EricksonLopez.SqlBuilder`](https://www.nuget.org/packages/EricksonLopez.SqlBuilder) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.SqlBuilder?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.SqlBuilder) | Core immutable query AST, builders, expression visitors, and compilation contracts | `net10.0` | ✅ |
| [`EricksonLopez.SqlBuilder.Abstractions`](https://www.nuget.org/packages/EricksonLopez.SqlBuilder.Abstractions) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.SqlBuilder.Abstractions?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.SqlBuilder.Abstractions) | Core interfaces (`ISqlCompiler`, `ISqlNode`), entity annotations, and shared contracts | `net10.0` | ✅ |
| [`EricksonLopez.SqlBuilder.SqlServer`](https://www.nuget.org/packages/EricksonLopez.SqlBuilder.SqlServer) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.SqlBuilder.SqlServer?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.SqlBuilder.SqlServer) | SQL Server / Azure SQL compiler, `OUTPUT` clause, `SqlBulkCopyStrategy`, and bulk merge | `net10.0` | ✅ |
| [`EricksonLopez.SqlBuilder.PostgreSql`](https://www.nuget.org/packages/EricksonLopez.SqlBuilder.PostgreSql) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.SqlBuilder.PostgreSql?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.SqlBuilder.PostgreSql) | PostgreSQL compiler, `RETURNING`, `ON CONFLICT`, `NpgsqlCopyStrategy`, and CTE hints | `net10.0` | ⚠️ Partial (`BulkInsertUnnestAsync<T>` requires dynamic code) |
| [`EricksonLopez.SqlBuilder.MySql`](https://www.nuget.org/packages/EricksonLopez.SqlBuilder.MySql) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.SqlBuilder.MySql?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.SqlBuilder.MySql) | MySQL compiler, `ON DUPLICATE KEY UPDATE`, and `MySqlBatchStrategy` | `net10.0` | ✅ |
| [`EricksonLopez.SqlBuilder.MariaDb`](https://www.nuget.org/packages/EricksonLopez.SqlBuilder.MariaDb) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.SqlBuilder.MariaDb?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.SqlBuilder.MariaDb) | Dedicated MariaDB compiler inheriting optimized MySQL AST visitor | `net10.0` | ✅ |
| [`EricksonLopez.SqlBuilder.Sqlite`](https://www.nuget.org/packages/EricksonLopez.SqlBuilder.Sqlite) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.SqlBuilder.Sqlite?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.SqlBuilder.Sqlite) | Lightweight SQLite compiler with zero external driver dependencies and UPSERT support | `net10.0` | ✅ |
| [`EricksonLopez.SqlBuilder.Oracle`](https://www.nuget.org/packages/EricksonLopez.SqlBuilder.Oracle) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.SqlBuilder.Oracle?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.SqlBuilder.Oracle) | Oracle compiler, `MERGE INTO`, `FETCH FIRST` and `ROWNUM` pagination, and `OracleBulkCopyStrategy` | `net10.0` | ⚠️ Non-AOT driver |
| [`EricksonLopez.SqlBuilder.Aot`](https://www.nuget.org/packages/EricksonLopez.SqlBuilder.Aot) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.SqlBuilder.Aot?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.SqlBuilder.Aot) | Pure reflection-free ADO.NET query execution engine (`AotQueryExecutor`) | `net10.0` | ✅ |
| [`EricksonLopez.SqlBuilder.Dapper`](https://www.nuget.org/packages/EricksonLopez.SqlBuilder.Dapper) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.SqlBuilder.Dapper?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.SqlBuilder.Dapper) | High-level Dapper extension methods, multi-mapping (2–7 entities), and bulk APIs | `net10.0` | ⚠️ Dapper uses Emit |
| [`EricksonLopez.SqlBuilder.Dapper.Aot`](https://www.nuget.org/packages/EricksonLopez.SqlBuilder.Dapper.Aot) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.SqlBuilder.Dapper.Aot?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.SqlBuilder.Dapper.Aot) | Dapper.AOT & NativeAOT reflection-free execution over `DbConnection` | `net10.0` | ✅ |
| [`EricksonLopez.SqlBuilder.Pagination`](https://www.nuget.org/packages/EricksonLopez.SqlBuilder.Pagination) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.SqlBuilder.Pagination?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.SqlBuilder.Pagination) | Offset, Keyset, and Cursor pagination AST extensions integrated with `EricksonLopez.Pagination` | `net10.0` | ⚠️ Partial (Dynamic filter/key overloads use `Expression.Lambda` / `Convert.ChangeType`) |
| [`EricksonLopez.SqlBuilder.OpenTelemetry`](https://www.nuget.org/packages/EricksonLopez.SqlBuilder.OpenTelemetry) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.SqlBuilder.OpenTelemetry?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.SqlBuilder.OpenTelemetry) | OpenTelemetry distributed tracing `ActivitySource` instrumentation with database semantic tags | `net10.0` | ✅ |
| [`EricksonLopez.SqlBuilder.SourceGenerators`](https://www.nuget.org/packages/EricksonLopez.SqlBuilder.SourceGenerators) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.SqlBuilder.SourceGenerators?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.SqlBuilder.SourceGenerators) | Compile-time entity metadata, `IDataReaderMapper<T>`, and diff-update code generation | `netstandard2.0` | ✅ (Build Tool) |
| [`EricksonLopez.SqlBuilder.Analyzers`](https://www.nuget.org/packages/EricksonLopez.SqlBuilder.Analyzers) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.SqlBuilder.Analyzers?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.SqlBuilder.Analyzers) | Roslyn SQL safety and correctness analyzers (`ESQL001`–`ESQL026`, `ELSB004`, `ELSB006`, `SQL0003`–`SQL0009`) | `netstandard2.0` | ✅ (Build Tool) |
| [`EricksonLopez.SqlBuilder.Testing`](https://www.nuget.org/packages/EricksonLopez.SqlBuilder.Testing) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.SqlBuilder.Testing?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.SqlBuilder.Testing) | Shared test framework: `MockSqlCompiler`, `QueryAssert`, Testcontainers fixtures, and SQL assertion helpers | `net10.0` | ⚠️ Test harness |

### Internal & Benchmark Projects

| Project | Description | Target Frameworks |
|---|---|:---:|
| `EricksonLopez.SqlBuilder.Benchmarks` | BenchmarkDotNet performance suite validating memory allocation and compiler throughput (`IsPackable=false`) | `net10.0` |

### Recommended Architectural Stacks

```
1. Pure Native AOT Stack (Zero Reflection, Maximum Performance)
   EricksonLopez.SqlBuilder + <DialectPackage> + SqlBuilder.Aot + SourceGenerators + Analyzers

2. Production Dapper Stack (Rapid Development, ORM Flexibility)
   EricksonLopez.SqlBuilder + <DialectPackage> + SqlBuilder.Dapper + SourceGenerators + Analyzers

3. Enterprise Observable Stack (Microservices, Distributed Tracing, High Scale)
   EricksonLopez.SqlBuilder + <DialectPackage> + SqlBuilder.Aot + Pagination + OpenTelemetry + SourceGenerators + Analyzers
```

---

## 📚 Documentation

> 🌐 **Official Portal & Landing:** [ericksonlopez.dev/libraries/sql-builder/](https://ericksonlopez.dev/libraries/sql-builder/) · [Conceptual Docs](https://ericksonlopez.dev/docs/sql-builder/) · [API Reference](https://ericksonlopez.dev/api-reference/sql-builder/)  
> 📚 **Repository Documentation Hub:** [https://github.com/ericksonlopezf/dotnet-sql-builder/tree/main/docs](https://github.com/ericksonlopezf/dotnet-sql-builder/tree/main/docs)

### 🎓 Thematic Technical Guides (Guides 02 to 14)

| Guide | Topic | Description |
|---|---|---|
| [**Guide 02**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/02-basic-concepts.md) | **Basic Concepts & Primitives** | Entities, compilers, query builders, and fundamental AST anatomy |
| [**Guide 03**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/03-crud-operations.md) | **CRUD Operations & Expressions** | Type-safe INSERT, SELECT, UPDATE, DELETE, and parameterized expressions |
| [**Guide 04**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/04-advanced-select-queries.md) | **Advanced SELECT & Aggregates** | Subqueries, GROUP BY, HAVING, Scalar projections, and CASE expressions |
| [**Guide 05**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/05-joins-and-relationships.md) | **Joins & Lateral References** | Standard joins, LATERAL joins, CROSS/OUTER APPLY, and multi-table navigation |
| [**Guide 06**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/06-transactions-and-bulk.md) | **Transactions & Bulk Ingestion** | Transactions, savepoints, and high-throughput bulk insertion strategies |
| [**Guide 07**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/07-pagination-and-sorting.md) | **Pagination & Keyset Sorting** | Offset paging, $O(1)$ Keyset Seek cursors, and Window-based pagination |
| [**Guide 08**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/08-aot-code-generators.md) | **Native AOT & Source Generators** | Zero-reflection entity metadata, AOT mappers, and diff update generation |
| [**Guide 09**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/09-dapper-extensions-and-materialization.md) | **Dapper Integration & Multi-Mapping** | Extension methods, multi-mapping (2–7 entities), and stream iteration |
| [**Guide 10**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/10-ecosystem-and-extensions.md) | **Ecosystem & Observability** | OpenTelemetry activity tracing, metrics counters, and pagination integration |
| [**Guide 11**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/11-real-world-use-cases.md) | **Real-World Architecture** | CQRS repository implementations, multi-tenant filters, and audit logs |
| [**Guide 12**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/12-playgrounds-and-examples.md) | **Playgrounds & DDL Setup** | Multi-engine sample apps, containerized database scripts, and live demos |
| [**Guide 13**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/13-performance-and-benchmarks.md) | **Performance Optimization** | Zero-allocation tuning, query sharing, and BenchmarkDotNet validation |
| [**Guide 14**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/14-testing-and-integration.md) | **Testing & Testcontainers** | QueryAssert, snapshot verification, and multi-dialect container suites |

### 🎓 Step-by-Step Interactive Showcase (Levels 00 to 11)

The repository includes a dedicated, runnable multi-engine showcase project in [`samples/EricksonLopez.SqlBuilder.Showcase`](https://github.com/ericksonlopezf/dotnet-sql-builder/tree/main/samples/EricksonLopez.SqlBuilder.Showcase) accompanied by walk-through guides in [`docs/showcase`](https://github.com/ericksonlopezf/dotnet-sql-builder/tree/main/docs/showcase):

| Level | Topic | Executable Sample | Guide |
|---|---|---|---|
| **Level 00** | Conceptual & Invariant Foundation | [`Level00_ConceptualFoundation.cs`](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/samples/EricksonLopez.SqlBuilder.Showcase/Levels/Level00_ConceptualFoundation.cs) | [**level-00-introduction.md**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/showcase/level-00-introduction.md) |
| **Level 01** | Quick Start & Minimal Setup | [`Level01_QuickStart.cs`](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/samples/EricksonLopez.SqlBuilder.Showcase/Levels/Level01_QuickStart.cs) | [**level-01-basic-query-building.md**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/showcase/level-01-basic-query-building.md) |
| **Level 02** | Configuration, Builders & AOT Serialization | [`Level02_ConfigurationAndAotSerialization.cs`](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/samples/EricksonLopez.SqlBuilder.Showcase/Levels/Level02_ConfigurationAndAotSerialization.cs) | [**level-02-window-functions-and-ctes.md**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/showcase/level-02-window-functions-and-ctes.md) |
| **Level 03** | Real-World Domain Scenarios | [`Level03_RealWorldDomainScenarios.cs`](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/samples/EricksonLopez.SqlBuilder.Showcase/Levels/Level03_RealWorldDomainScenarios.cs) | [**level-03-zero-allocation-aot.md**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/showcase/level-03-zero-allocation-aot.md) |
| **Level 04** | Pipelines & Compile-Time Tooling | [`Level04_PipelinesAndCompileTimeTooling.cs`](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/samples/EricksonLopez.SqlBuilder.Showcase/Levels/Level04_PipelinesAndCompileTimeTooling.cs) | [**level-04-advanced-integration.md**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/showcase/level-04-advanced-integration.md) |
| **Level 05** | Execution Mechanics & Batching | [`Level05_ExecutionMechanicsAndBatching.cs`](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/samples/EricksonLopez.SqlBuilder.Showcase/Levels/Level05_ExecutionMechanicsAndBatching.cs) | [**level-05-processing.md**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/showcase/level-05-processing.md) |
| **Level 06** | Fault Models & Error Handling | [`Level06_FaultModelsAndErrorHandling.cs`](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/samples/EricksonLopez.SqlBuilder.Showcase/Levels/Level06_FaultModelsAndErrorHandling.cs) | [**level-06-error-handling.md**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/showcase/level-06-error-handling.md) |
| **Level 07** | High-Throughput & Scalability | [`Level07_HighThroughputAndScalability.cs`](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/samples/EricksonLopez.SqlBuilder.Showcase/Levels/Level07_HighThroughputAndScalability.cs) | [**level-07-scalability.md**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/showcase/level-07-scalability.md) |
| **Level 08** | Custom Extensibility & Seams | [`Level08_ExtensibilityAndSeams.cs`](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/samples/EricksonLopez.SqlBuilder.Showcase/Levels/Level08_ExtensibilityAndSeams.cs) | [**level-08-customization.md**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/showcase/level-08-customization.md) |
| **Level 09** | Satellite Packages & Adapters | [`Level09_SatellitePackagesAndAdapters.cs`](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/samples/EricksonLopez.SqlBuilder.Showcase/Levels/Level09_SatellitePackagesAndAdapters.cs) | [**level-09-extensions.md**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/showcase/level-09-extensions.md) |
| **Level 10** | Enterprise Reference Architecture | [`Level10_EnterpriseArchitecture.cs`](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/samples/EricksonLopez.SqlBuilder.Showcase/Levels/Level10_EnterpriseArchitecture.cs) | [**level-10-enterprise-architecture.md**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/showcase/level-10-enterprise-architecture.md) |
| **Level 11** | Comprehensive API Coverage Gate | [`Level11_ComprehensiveApiCoverage.cs`](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/samples/EricksonLopez.SqlBuilder.Showcase/Levels/Level11_ComprehensiveApiCoverage.cs) | [**level-11-comprehensive-api-coverage.md**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/showcase/level-11-comprehensive-api-coverage.md) |

### 📖 Technical Reference & Architecture Guides

- [**Showcase API Inventory (9-Column AST Contract)**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/showcase/api-inventory.md) — Exhaustive AST-extracted public symbol inventory across all 16 `src/` packages.
- [**Functional Map & Invariant Axes**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/showcase/functional-map.md) — Archetype II end-to-end transitions, formal invariant axes, and Mermaid architecture suite.
- [**Architecture & Invariants**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/architecture.md) — Complete architectural blueprint, memory layouts, AST design, and internal boundaries.
- [**Architectural Decision Records (ADRs)**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/decisions/index.md) — Index of all 50+ ADRs documenting design rationale and rejected alternatives.
- [**Package Catalog & Compatibility**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/packages.md) — Target framework matrix, dependencies, and Central Package Management.
- [**API Reference**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/api-reference.md) — Public API contracts, `Sql` static entry point, and extension methods.
- [**Production Cookbook**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/cookbook.md) — Ready-to-use production recipes for complex queries, joins, mutations, and filters.
- [**Pagination Architecture Guide**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/pagination.md) — Detailed comparison of Offset, Keyset (Seek), and Window-based pagination.
- [**Bulk Operations Guide**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/bulk-operations.md) — Native bulk copy strategies, batch limits, and identity management rules.
- [**Resilience & Fault Tolerance**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/resilience.md) — Polly v8 retry pipelines, transient error detectors, and transaction safety.
- [**Unit of Work & Transactions**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/unit-of-work.md) — Async transaction scopes, auto-rollback on dispose, and savepoint management.
- [**Multi-Mapping Guide**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/multi-mapping.md) — 2–7 entity mapping with Dapper and source-generated multi-map descriptors for Native AOT.
- [**Native AOT Guarantees & Limits**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/aot.md) — Invariants, reflection-free execution paths, and third-party driver constraints.
- [**Roslyn Analyzers Catalog**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/analyzers.md) — Full diagnostic rule catalog (`ESQL001`–`ESQL026`, `ELSB004`, `ELSB006`, `SQL0003`–`SQL0009`), severities, and remediation fixes.
- [**Performance & Benchmarks**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/performance.md) — BenchmarkDotNet specifications, zero-allocation AST proofs, and guidelines.
- [**Build & MSBuild Properties**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/build.md) — Deterministic build settings, strong-name signing (`.snk`), and SourceLink.
- [**Dependency Management**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/dependency-management.md) — Global CPM version pinning in `Directory.Packages.props`.
- [**Safety & Correctness Guarantees**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/guarantees.md) — Architectural invariants, compile-time safety promises, and boundary policies.
- [**CI/CD & Quality Gates**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/ci-cd.md) — GitHub Actions workflows, Stryker mutation testing, Sigstore attestation, and NuGet OIDC publishing.
- [**Troubleshooting & FAQ**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/troubleshooting.md) — Diagnostic resolutions, common gotchas, and performance FAQ.
- [**Best Practices & Anti-Patterns**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/best-practices.md) — Architectural recommendations, parameterized queries, and query reuse.
- [**Window Functions Guide**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/window-functions.md) — Analytical ranking, windowing aggregates, offset functions, and FILTER clauses.
- [**Grouping Sets, ROLLUP & CUBE**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/grouping-sets.md) — Multi-dimensional aggregation syntax across supported dialects.
- [**Case Expressions Guide**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/case-expressions.md) — Type-safe `CASE WHEN...THEN...ELSE` conditional expressions.
- [**Dialect Compatibility Matrix**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/dialect-compatibility.md) — Comprehensive dialect feature parity comparison.
- [**Migration from SqlKata**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/migration-sqlkata.md) — API mapping and migration guide from SqlKata to EricksonLopez.SqlBuilder.
- [**DapperExtensions Boundary (ADR-049)**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/decisions/adr-049-boundary-and-coexistence-with-dapper-extensions.md) — Architectural coexistence boundary between SqlBuilder and DapperExtensions.

---

## 📥 Installation

Install the core package alongside your targeted database dialect and execution companion:

```bash
# 1. Core Package (Required)
dotnet add package EricksonLopez.SqlBuilder

# 2. Choose Your Database Dialect Compiler(s)
dotnet add package EricksonLopez.SqlBuilder.SqlServer    # SQL Server / Azure SQL
dotnet add package EricksonLopez.SqlBuilder.PostgreSql   # PostgreSQL
dotnet add package EricksonLopez.SqlBuilder.MySql        # MySQL
dotnet add package EricksonLopez.SqlBuilder.MariaDb      # MariaDB
dotnet add package EricksonLopez.SqlBuilder.Sqlite       # SQLite
dotnet add package EricksonLopez.SqlBuilder.Oracle       # Oracle

# 3. Choose Your Execution Path
dotnet add package EricksonLopez.SqlBuilder.Aot          # Pure Native AOT execution (Zero Reflection)
# OR
dotnet add package EricksonLopez.SqlBuilder.Dapper       # Classic Dapper execution extensions

# 4. Optional Integrations
dotnet add package EricksonLopez.SqlBuilder.Pagination    # Keyset / Seek & Offset pagination
dotnet add package EricksonLopez.SqlBuilder.OpenTelemetry # Distributed tracing instrumentation

# 5. Developer Tooling & Analyzers (Highly Recommended)
dotnet add package EricksonLopez.SqlBuilder.Analyzers
dotnet add package EricksonLopez.SqlBuilder.SourceGenerators

# 6. Testing & Snapshot Assertions (Test Projects)
dotnet add package EricksonLopez.SqlBuilder.Testing
```

---

## 🚀 Quick Start

### 1. Configure Source Generators in `.csproj`

Configure the `SourceGenerators` package as a build-time analyzer so it emits reflection-free entity metadata and mappers:

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>disable</ImplicitUsings>
  </PropertyGroup>

  <ItemGroup>
    <!-- Configure Source Generator as Analyzer -->
    <PackageReference Include="EricksonLopez.SqlBuilder.SourceGenerators"
                      OutputItemType="Analyzer"
                      ReferenceOutputAssembly="false" />
  </ItemGroup>
</Project>
```

> [!IMPORTANT]
> The `[SqlEntity]` attribute requires the **SourceGenerators** package to be configured with `OutputItemType="Analyzer"`. Without this, the compiler cannot generate the static metadata required for reflection-free execution.

---

### 2. Define Strongly-Typed Entity

Decorate your domain entity with `[SqlEntity]` and mark the class as `partial`:

```csharp
using System;
using EricksonLopez.SqlBuilder.Annotations;

namespace MyProject.Domain;

[SqlEntity("users")]
public partial class User
{
    [DatabaseGenerated]
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public bool IsActive { get; set; }

    public decimal Balance { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
```

---

### 3. Option A: Pure Native AOT Execution (Zero Reflection)

Use `RawQuery` with `SqlResult` and the source-generated `IDataReader` parser (`User.GetReaderParser()`) to execute parameterized queries with **zero runtime reflection** and zero `IL2026`/`IL3050` warnings:

```csharp
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.Aot;
using MyProject.Domain;

bool isActive = true;
decimal minBalance = 100m;

// Build parameterized SQL via interpolated RawQuery and wrap in pre-compiled SqlResult
var rawQuery = new RawQuery(
    $"SELECT [Id], [Name], [Email], [IsActive], [Balance], [CreatedAt] FROM [users] WHERE [IsActive] = {isActive} AND [Balance] > {minBalance} ORDER BY [Name] ASC OFFSET 0 ROWS FETCH NEXT 10 ROWS ONLY");

var compiledSql = new SqlResult(
    rawQuery.RawSql,
    (IReadOnlyDictionary<string, object?>)rawQuery.Parameters!);

await using var connection = new SqlConnection("Server=tcp:localhost,1433;Database=Prod;Integrated Security=True;");
await connection.OpenAsync();

// Execute via AOT executor using source-generated parser (100% Trim & AOT safe — zero IL2026/IL3050 warnings)
var users = await connection.AotQueryAsync<User>(
    compiledSql,
    User.GetReaderParser(),
    cancellationToken: CancellationToken.None);

foreach (var user in users)
{
    Console.WriteLine($"User: {user.Name} ({user.Email}) - Balance: ${user.Balance}");
}
```

---

### 4. Option B: High-Performance Dapper Execution

When operating within standard JIT runtimes, execute directly via Dapper extensions:

```csharp
using System;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Dapper;
using EricksonLopez.SqlBuilder.SqlServer;
using MyProject.Domain;

// Register compiler once at application startup
DapperExtensions.RegisterCompiler<SqlConnection>(() => new SqlServerCompiler());

var query = Sql.From<User>()
               .Where(u => u.IsActive)
               .OrderByDescending(u => u.CreatedAt)
               .Limit(25);

using var connection = new SqlConnection("Server=tcp:localhost,1433;Database=Prod;...");
var users = await connection.QueryAsync<User>(query);
```

---

### 5. Safe Immutable Query Composition

All query builders are immutable records. Base queries can be safely composed, branched, and shared across threads:

```csharp
// Base query is completely immutable
var baseActiveUsers = Sql.From<User>().Where(u => u.IsActive);

// Safely branch into specialized queries without mutating baseActiveUsers
var premiumUsers = baseActiveUsers.Where(u => u.Balance >= 1000m).OrderBy(u => u.Name);
var recentSignups = baseActiveUsers.Where(u => u.CreatedAt >= DateTimeOffset.UtcNow.AddDays(-7));
```

---

## 💡 Core Use Cases

### Use Case 1: Clean Architecture / CQRS Query Handlers

Build explicit, zero-allocation query handlers that return strongly-typed models directly from the database:

```csharp
public sealed class GetActiveUsersHandler
{
    private readonly ISqlCompiler _compiler;
    private readonly Func<DbConnection> _connectionFactory;

    public GetActiveUsersHandler(ISqlCompiler compiler, Func<DbConnection> connectionFactory)
    {
        _compiler = compiler;
        _connectionFactory = connectionFactory;
    }

    public async Task<IReadOnlyList<User>> HandleAsync(decimal minBalance, CancellationToken ct)
    {
        var query = Sql.From<User>()
                       .Where(u => u.IsActive && u.Balance >= minBalance)
                       .OrderBy(u => u.Name);

        await using var connection = _connectionFactory();
        return await connection.AotQueryAsync(query, _compiler, User.GetReaderParser(), cancellationToken: ct);
    }
}
```

---

### Use Case 2: Multi-Step Domain Pipelines with Safe Branching

Compose dynamic filtering safely without string manipulation or race conditions:

```csharp
public SelectQuery<Order> BuildSearchQuery(OrderSearchFilter filter)
{
    var query = Sql.From<Order>();

    if (filter.CustomerId.HasValue)
        query = query.Where(o => o.CustomerId == filter.CustomerId.Value);

    if (!string.IsNullOrEmpty(filter.Status))
        query = query.Where(o => o.Status == filter.Status);

    if (filter.MinAmount.HasValue)
        query = query.Where(o => o.TotalAmount >= filter.MinAmount.Value);

    return query.OrderByDescending(o => o.CreatedAt);
}
```

---

### Use Case 3: Keyset / Seek Pagination for High-Throughput APIs

Offset-based pagination (`OFFSET 1000000`) degrades to $O(N)$ scanning. Keyset pagination achieves constant-time $O(1)$ performance:

```csharp
using EricksonLopez.SqlBuilder.Pagination;

// Seek after composite cursor (OrderDate DESC, Id DESC)
var nextBatch = Sql.From<Order>()
                   .Where(o => o.Status == "Completed")
                   .OrderByDescending(o => o.OrderDate)
                   .ThenByDescending(o => o.Id)
                   .SeekAfter(
                       new CursorKey("OrderDate", lastOrderDate),
                       new CursorKey("Id", lastOrderId))
                   .Limit(50);
```

---

### Use Case 4: Native High-Performance Bulk Data Ingestion

Utilize native database bulk drivers for streaming tens of thousands of rows per second:

```csharp
using EricksonLopez.SqlBuilder.Builders.Bulk;
using EricksonLopez.SqlBuilder.SqlServer;
using Microsoft.Data.SqlClient;

using var connection = new SqlConnection(connectionString);
await connection.OpenAsync();

// Option A: Fluent BulkBuilder<T> API (AOT-compatible, requires [SqlEntity] + SourceGenerators)
var bulk = Sql.Bulk<User>(userEntities)
              .WithBatchSize(5000)
              .IgnoreNulls()
              .Insert();  // configures for INSERT; use .Update(), .Upsert(), or .Merge() for other operations

var bulkResult = bulk.Build(compiler);  // ISqlRenderer / ISqlCompiler

// Option B: Ingest directly via dialect strategy
await SqlBulkCopyStrategy.BulkInsertAsync(connection, userEntities, new BulkOptions
{
    BatchSize = 5000,
    TimeoutSeconds = 60
});
```

---

### Use Case 5: Complex Analytical Queries with Window Functions

Construct analytical and windowed reports with compile-time type safety:

```csharp
var query = Sql.From<Employee>()
    .Select(
        Window.RowNumber<Employee>()
              .PartitionBy(e => e.DepartmentId)
              .OrderByDescending(e => e.Salary)
              .As("department_rank"),
        Window.Lag<Employee, decimal>(e => e.Salary, offset: 1)
              .PartitionBy(e => e.DepartmentId)
              .OrderBy(e => e.HireDate)
              .As("previous_salary"))
    .Where(e => e.IsActive);
```

---

### Use Case 6: Common Table Expressions (CTEs) & Recursive Hierarchies

Define hierarchical and recursive queries without fragile string formatting:

```csharp
// 1. Anchor query: top-level managers
var anchor = Sql.From<Employee>()
                .Where(e => e.ManagerId == null);

// 2. Recursive query: organizational chart traversal
var orgHierarchy = Sql.From<Employee>()
                      .RecursiveCTE("org_chart", anchor);
```

---

### Use Case 7: Dialect-Aware Mutations (RETURNING / OUTPUT / Upsert)

Execute mutations with native identity extraction and conflict resolution:

```csharp
// PostgreSQL / SQLite: INSERT ... RETURNING id
var insertPg = Sql.Insert(newUser)
                  .Returning(u => u.Id);

// PostgreSQL / SQLite: ON CONFLICT DO UPDATE
var upsertPg = Sql.Insert(newUser)
                  .OnConflict(u => u.Email)
                  .DoUpdate(u => new { u.Name, u.Balance });

// MySQL: ON DUPLICATE KEY UPDATE
var upsertMySql = Sql.Insert(newUser)
                     .OnConflict()
                     .DoUpdate(u => new { u.Name, u.Balance });
```

---

### Use Case 8: INSERT INTO ... SELECT (InsertFrom)

Copy data across tables or stages using a strongly-typed `INSERT INTO ... SELECT` query:

```csharp
// Copy active users to an archive table, projecting specific columns
var sourceQuery = Sql.From<User>().Where(u => u.IsActive == false);

var insertSelect = Sql.InsertFrom<ArchivedUser>(sourceQuery, "Name", "Email", "CreatedAt");

var result = insertSelect.Build(new PostgreSqlCompiler());
// Generates: INSERT INTO "archived_users" ("Name", "Email", "CreatedAt")
//            SELECT "Name", "Email", "CreatedAt" FROM "users" WHERE "IsActive" = @p0
```

---

## 🔌 Configuration & Integrations

### ASP.NET Core Minimal APIs Integration

```csharp
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Aot;
using EricksonLopez.SqlBuilder.SqlServer;

var builder = WebApplication.CreateSlimBuilder(args);
var app = builder.Build();

var compiler = new SqlServerCompiler();
var connString = builder.Configuration.GetConnectionString("Default");

app.MapGet("/api/users", async (CancellationToken ct) =>
{
    var query = Sql.From<User>()
                   .Where(u => u.IsActive)
                   .OrderBy(u => u.Name)
                   .Limit(20);

    await using var connection = new SqlConnection(connString);
    var users = await connection.AotQueryAsync(query, compiler, User.GetReaderParser(), cancellationToken: ct);
    return Results.Ok(users);
});

app.Run();
```

---

### OpenTelemetry Distributed Tracing

Integrate query execution spans into your OpenTelemetry pipeline with semantic database tags:

```csharp
using EricksonLopez.SqlBuilder.OpenTelemetry;

// Wrap query execution in an Activity span
using var activity = SqlBuilderInstrumentation.StartQueryActivity(query, databaseName: "CustomersDb");
var result = await connection.AotQueryAsync(query, compiler, User.GetReaderParser(), cancellationToken: ct);
```

---

### Native AOT Serialization & Trimming Setup

When publishing under Native AOT, register your entity types in your `JsonSerializerContext`:

```csharp
using System.Text.Json.Serialization;
using MyProject.Domain;

[JsonSerializable(typeof(User))]
[JsonSerializable(typeof(User[]))]
[JsonSerializable(typeof(IReadOnlyList<User>))]
public partial class AppJsonSerializerContext : JsonSerializerContext
{
}
```

---

### 🛠️ Dapper Synergy & DynamicParameters Cookbook

`EricksonLopez.SqlBuilder.Dapper` maps compiled AST queries directly into Dapper execution pipelines:

```csharp
using Dapper;
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Dapper;
using EricksonLopez.SqlBuilder.PostgreSql;

// 1. Build immutable query
var compiler = new PostgreSqlCompiler();
var result = Sql.From<User>()
    .Where(u => u.IsActive && u.Age >= 18)
    .OrderByDescending(u => u.CreatedAt)
    .Limit(25)
    .Build(compiler);

// 2. Direct Execution with Dapper (Automatic parameter binding)
using var connection = new NpgsqlConnection(connectionString);
var users = await connection.QueryAsync<User>(
    sql: result.Sql,
    param: result.ToDynamicParameters(),
    commandTimeout: 30);

// 3. Structured CommandDefinition with Cancellation Token
var cmd = new CommandDefinition(
    commandText: result.Sql,
    parameters: result.ToDynamicParameters(),
    cancellationToken: cancellationToken);

var activeUser = await connection.QueryFirstOrDefaultAsync<User>(cmd);
```

---

### Roslyn Diagnostic Analyzers Catalog

`EricksonLopez.SqlBuilder.Analyzers` automatically inspects your query construction and warns of common hazards:

| Rule ID | Severity | Category | Description | CodeFix Available |
|---|:---:|---|---|:---:|
| **`ESQL001`** | **Error** | Usage | `DELETE` query without a `WHERE` clause (prevents accidental full-table wipe) | ✅ (`.Where()` stub) |
| **`ESQL002`** | **Error** | Security | Unsafe raw string concatenation detected (SQL injection vector) | ✅ (Parameterized conversion) |
| **`ESQL003`** | **Error** | Usage | `UPDATE` query without a `WHERE` clause (prevents full-table overwrite) | ✅ (`.Where()` stub) |
| **`ESQL004`** | **Warning** | Performance | Query performance hazard (e.g. non-sargable predicate) | ❌ |
| **`ESQL005`** | **Info** / **Error** | Usage | Dapper compiler registration missing or invalid (`Info` analyzer); `[SqlEntity]` class must be `partial` (`Error` generator) | ❌ |
| **`ESQL006`** | **Warning** | Correctness | Missing `ON` condition in `JOIN` clause | ❌ |
| **`ESQL007`** | **Warning** | Performance | Potential missing index on filtered column | ❌ |
| **`ESQL008`** | **Warning** | Performance | Large `OFFSET` detected; Keyset pagination recommended | ❌ |
| **`ESQL009`** | **Warning** | Performance | Use of `LIKE` without wildcards (prefer `=` / `Equals`) | ❌ |
| **`ESQL010`** | **Warning** | Performance | Leading wildcard in `LIKE '%...'` predicate (non-sargable scan) | ❌ |
| **`ESQL011`** | **Warning** | Security | Unsafe overload `Sql.Raw(string)` used instead of `FormattableString` | ❌ |
| **`ESQL012`** | **Warning** | Usage | Retry policy configured inside active `IUnitOfWork` (data corruption risk) | ❌ |
| **`ESQL020`** | **Warning** | Correctness | Dialect-specific API called with incompatible `ISqlCompiler` | ❌ |
| **`ESQL021`** | **Warning** | Usage | `[SqlEntity]` model declared without Source Generator configured | ❌ |
| **`ESQL022`** | **Info** | Usage | Invalid type mapping registration | ❌ |
| **`ESQL023`** | **Warning** | Performance | Synchronous SQL execution detected on UI thread | ❌ |
| **`ESQL024`** | **Warning** | Correctness | Cartesian join detected due to missing join predicates | ❌ |
| **`ESQL025`** | **Info** | Migration | SqlKata API detected — automated migration code fix available | ✅ (SqlBuilder conversion) |
| **`ESQL026`** | **Error** | Design | Deprecated generic `MergeQuery<T>` detected (use dialect-specific UPSERT) | ❌ |
| **`ELSB004`** | **Warning** | Security | Dynamically constructed SQL table or column identifier passed without allowlist check | ❌ |
| **`ELSB006`** | **Warning** | Performance | Batch size exceeds database provider parameter limits (SQLite: `32,766`; SQL Server: `2,100`) | ❌ |
| **`SQL0003`** | **Warning** | Performance | Legacy `SELECT *` projection detected (use explicit column list) | ✅ (Explicit projection) |
| **`SQL0004`** | **Info** | Maintainability | Redundant or contradictory `WHERE` condition detected | ❌ |
| **`SQL0009`** | **Warning** | Usage | Referenced property has no mapped database column | ❌ |

---

## 🧪 Testing & Quality

### Fluent Query Assertion API

`EricksonLopez.SqlBuilder.Testing` provides specialized assertion extensions to validate SQL generation in unit test suites:

```csharp
using Xunit;
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.PostgreSql;
using EricksonLopez.SqlBuilder.Testing;

public class UserQueryTests
{
    [Fact]
    public void Build_ActiveUsers_GeneratesCorrectPostgreSql()
    {
        // Arrange
        var compiler = new PostgreSqlCompiler();
        var query = Sql.From<User>()
                       .Where(u => u.IsActive && u.Balance > 50m)
                       .OrderBy(u => u.Name);

        // Act & Assert
        query.ShouldGenerate(
            compiler,
            @"SELECT ""Id"", ""Name"", ""Email"", ""IsActive"", ""Balance"", ""CreatedAt""
              FROM ""users""
              WHERE ""IsActive"" = @p0 AND ""Balance"" > @p1
              ORDER BY ""Name"" ASC",
            true, 50m);
    }
}
```

---

### Testcontainers Multi-Engine Integration Fixtures

Integration tests execute across real containerized database instances managed by [Testcontainers](https://testcontainers.com/):

```csharp
using System.Threading.Tasks;
using Xunit;
using Testcontainers.PostgreSql;
using Npgsql;
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Aot;
using EricksonLopez.SqlBuilder.PostgreSql;

public class PostgreSqlIntegrationTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .Build();

    public async Task InitializeAsync() => await _container.StartAsync();
    public async Task DisposeAsync() => await _container.DisposeAsync();

    [Fact]
    public async Task InsertAndQuery_SucceedsOnPostgreSQL()
    {
        var compiler = new PostgreSqlCompiler();
        await using var connection = new NpgsqlConnection(_container.GetConnectionString());
        await connection.OpenAsync();

        var query = Sql.From<User>().Where(u => u.IsActive);
        var results = await connection.AotQueryAsync(query, compiler, User.GetReaderParser());

        Assert.NotNull(results);
    }
}
```

---

### Snapshot Testing with Golden Files

Validate generated AST transpilation against verified golden snapshot files:

```csharp
[Fact]
public async Task ComplexAnalyticalQuery_MatchesGoldenSnapshot()
{
    var compiler = new SqlServerCompiler();
    var query = Sql.From<Order>()
                   .Join<User>((o, u) => o.UserId == u.Id)
                   .Where(o => o.Status == "Completed");

    await QueryAssert.VerifySql(query, compiler);
}
```

---

### Mutation Testing & Quality Scorecard

The repository enforces strict mutation quality thresholds via [Stryker.NET](https://stryker-mutator.io/):

```json
{
  "thresholds": {
    "high": 100,
    "low": 98,
    "break": 95
  },
  "coverage-analysis": "perTest"
}
```

| Dimension | Score | Verification Method |
|---|:---:|---|
| **Architecture Isolation** | **10/10** | Layer boundary enforcement via `ArchUnitNET` & BCL `System.Reflection` |
| **Line Coverage** | **≥99%** | Coverlet + Codecov automated PR verification |
| **Branch Coverage** | **≥98%** | Coverlet automated CI branch analysis |
| **Mutation Score** | **≥95%** | Stryker.NET 15-project configuration matrix |
| **Static Analysis** | **Clean** | SonarCloud Clean Code & Roslyn Analyzers (`TreatWarningsAsErrors=true`) |
| **Public API Governance** | **Enforced** | Public API baseline tracking via `Microsoft.CodeAnalysis.PublicApiAnalyzers` (ADR-047) |

---

## ⚡ Performance Benchmarks

> **Measured BenchmarkDotNet Reports:** [`benchmarks/results/results/`](https://github.com/ericksonlopezf/dotnet-sql-builder/tree/main/benchmarks/results/results) (`7` reports under BenchmarkDotNet v0.15.8, .NET 10.0.16, AMD EPYC 7763, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)) and [`benchmarks/results/baseline.json`](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/benchmarks/results/baseline.json) (.NET 10.0 Release regression baseline).  
> *Actual numbers vary by runtime version, CPU model, and OS. In `BulkOperationBenchmarks`, `SqlBuilder_BulkInsert [BatchSize=1000]` is explicitly recorded as `NA` (Benchmarks with issues) due to SQLite/provider parameter-limit failure in the CI run.*

### Query Compilation & Materialization Benchmarks

| Benchmark Method | Mean Latency | Allocated Memory | Notes / Source |
|---|---:|---:|---|
| `ZeroAlloc_ColumnSelection_Stackalloc` | **4.01 ns** | **0 B** | Stack-allocated column mask (`AotExecutionBenchmarks`, .NET 10.0.16) |
| `ZeroAlloc_EscapeIdentifier_Span` | **24.70 ns** | **0 B** | `ReadOnlySpan<char>` identifier escaping (`AotExecutionBenchmarks`, .NET 10.0.16) |
| `SourceGen_GetColumnNames` | **7.28 ns** | 64 B | Compile-time `[SqlEntity]` column metadata (`AotExecutionBenchmarks`, .NET 10.0.16) |
| `SourceGen_GetValues` | **26.56 ns** | 136 B | Compile-time `[SqlEntity]` value extraction (`AotExecutionBenchmarks`, .NET 10.0.16) |
| `RawQuery_FormattableString_Compile` | **396.41 ns** | 1,328 B | `SqlInterpolatedStringHandler` (`AotExecutionBenchmarks`, .NET 10.0.16) |
| `SqlBuilder_SimpleSelect` (`SelectBenchmarks`) | **1,273.00 ns (1.273 μs)** | 1,976 B (1.93 KB) | `SelectBenchmarks` (BDN v0.15.8, .NET 10.0.16) |
| `SqlBuilder_ComplexSelect` (`SelectBenchmarks`) | **2,643.00 ns (2.643 μs)** | 3,635 B (3.55 KB) | `SelectBenchmarks` (BDN v0.15.8, .NET 10.0.16) |
| `SqlBuilder_GroupBy` (`SelectBenchmarks`) | **1,807.00 ns (1.807 μs)** | 2,488 B (2.43 KB) | `SelectBenchmarks` (BDN v0.15.8, .NET 10.0.16) |
| `Expression_AstVisitor_Evaluation` | **12.46 ns** | 32 B | Recursive AST closure evaluation vs `94,933.07 ns` cold `Compile()` (`SqlExpressionVisitorBenchmarks`, .NET 10.0.16) |

*Ultra-low allocations during query compilation are achieved via `StringBuilderPool` object pooling, `ReadOnlySpan<char>` escaping, `stackalloc` masks, and immutable AST node sharing (`ADR-014`, `ADR-048`).*

### Executing Benchmarks Locally

```bash
# Run benchmark suite from repository root
dotnet run --project benchmarks/EricksonLopez.SqlBuilder.Benchmarks/EricksonLopez.SqlBuilder.Benchmarks.csproj -c Release -- --job short --exporters json markdown
```

---

## 🌐 Compatibility & Technical Matrix

### Framework & Native AOT Support Matrix

| Package | `netstandard2.0` | `net10.0` | Native AOT | Trimmable | Driver / Core Dependency |
|---|:---:|:---:|:---:|:---:|---|
| `EricksonLopez.SqlBuilder` | — | ✅ | ✅ | ✅ | `Logging.Abstractions`, `ObjectPool` |
| `EricksonLopez.SqlBuilder.Abstractions` | — | ✅ | ✅ | ✅ | `EricksonLopez.Result` |
| `EricksonLopez.SqlBuilder.SqlServer` | — | ✅ | ✅ | ✅ | `Microsoft.Data.SqlClient` |
| `EricksonLopez.SqlBuilder.PostgreSql` | — | ✅ | ✅ | ✅ | `Npgsql` |
| `EricksonLopez.SqlBuilder.MySql` | — | ✅ | ✅ | ✅ | `MySqlConnector` |
| `EricksonLopez.SqlBuilder.MariaDb` | — | ✅ | ✅ | ✅ | `MySqlConnector` |
| `EricksonLopez.SqlBuilder.Sqlite` | — | ✅ | ✅ | ✅ | `Microsoft.Data.Sqlite` |
| `EricksonLopez.SqlBuilder.Oracle` | — | ✅ | ⚠️ * | ⚠️ * | `Oracle.ManagedDataAccess.Core` |
| `EricksonLopez.SqlBuilder.Aot` | — | ✅ | ✅ | ✅ | Standard `System.Data.Common` |
| `EricksonLopez.SqlBuilder.Dapper` | — | ✅ | ⚠️ (`EX-AOT-PARTIAL`) | ⚠️ | `Dapper`, `Pagination` |
| `EricksonLopez.SqlBuilder.Dapper.Aot` | — | ✅ | ✅ | ✅ | `SqlBuilder.Aot` (`System.Data.Common`) |
| `EricksonLopez.SqlBuilder.Pagination` | — | ✅ | ✅ | ✅ | `EricksonLopez.Pagination` |
| `EricksonLopez.SqlBuilder.OpenTelemetry` | — | ✅ | ✅ | ✅ | `OpenTelemetry.Api` |
| `EricksonLopez.SqlBuilder.Analyzers` | ✅ | — | ✅ | ✅ | Roslyn 5.9.0 SDK |
| `EricksonLopez.SqlBuilder.SourceGenerators` | ✅ | — | ✅ | ✅ | Roslyn 5.9.0 SDK |
| `EricksonLopez.SqlBuilder.Testing` | — | ✅ | ❌ Test Harness | ❌ Test Harness | `xUnit`, `Verify.Xunit`, `Bogus`, `Testcontainers` (`EX-AOT-PARTIAL`) |

*\* Oracle driver relies internally on reflection outside the framework's control (see [ADR-013](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/decisions/adr-013-aot-guarantees.md)).*

---

### Dialect Feature Support Matrix

| Feature | SQL Server | PostgreSQL | MySQL | MariaDB | SQLite | Oracle |
|---|:---:|:---:|:---:|:---:|:---:|:---:|
| **Basic SELECT / WHERE / ORDER** | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ |
| **Identity Return Clashing** | `OUTPUT` | `RETURNING` | LastInsertId | LastInsertId | `RETURNING` | `RETURNING` |
| **Upsert Mechanism** | `Sql.Raw(MERGE)` | `ON CONFLICT` | `ON DUPLICATE` | `ON DUPLICATE` | `ON CONFLICT` | `Sql.Raw(MERGE)` |
| **Common Table Expressions (CTE)** | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ |
| **Recursive CTEs** | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ |
| **Window Functions & Ranking** | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ |
| **LATERAL / APPLY Joins** | `CROSS APPLY` | `LATERAL` | `LATERAL` | `LATERAL` | ❌ | `LATERAL` |
| **Keyset (Seek) Pagination** | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ |
| **Native High-Speed Bulk Strategy** | `SqlBulkCopy` | `COPY STDIN` | `MySqlBatch` | `MySqlBatch` | Batch Loop | Array Binding |

---

> **Target Framework & Lifecycle Policy**: Pure `.NET 10` (`net10.0` Modern LTS) runtime floor with zero legacy polyfills and 100% Native AOT & trimming compliance — alongside `.NET Standard 2.0` (`netstandard2.0`) exclusively for Roslyn analyzers and incremental source generators.

---

## 🏛️ Architecture & Design Principles

### AST Compilation & Execution Pipeline

```mermaid
flowchart TD
    A["C# Lambda & Typed Builders: Sql.From&lt;T&gt;().Where(...)"] --> B["Immutable AST Nodes: SelectQuery&lt;T&gt;, ExpressionWhereNode"]
    B --> C["Dialect Compiler (ISqlCompiler): SqlServerCompiler / PostgreSqlCompiler"]
    C --> D["SqlResult: Parameterized SQL + Param Dictionary"]
    D --> E1["AotQueryExecutor: Zero Reflection + GetReaderParser()"]
    D --> E2["Dapper Execution: connection.QueryAsync&lt;T&gt;()"]
    E1 --> F["Strongly-Typed Domain Entities: IReadOnlyList&lt;T&gt;"]
    E2 --> F
```

---

### Modular Package Dependency Graph

```mermaid
flowchart TD
    subgraph CoreLayer["Core & Contracts Layer"]
        ABS["EricksonLopez.SqlBuilder.Abstractions"]
        CORE["EricksonLopez.SqlBuilder"]
        PAG["EricksonLopez.SqlBuilder.Pagination"]
    end

    subgraph DialectLayer["Dialect Compilers (Pay-for-Play)"]
        MSSQL["SqlBuilder.SqlServer"]
        PGSQL["SqlBuilder.PostgreSql"]
        MYSQL["SqlBuilder.MySql"]
        MARIA["SqlBuilder.MariaDb"]
        SQLITE["SqlBuilder.Sqlite"]
        ORACLE["SqlBuilder.Oracle"]
    end

    subgraph ExecutionLayer["Execution & Integrations"]
        AOT["SqlBuilder.Aot"]
        DAP["SqlBuilder.Dapper"]
        DAPAOT["SqlBuilder.Dapper.Aot"]
        OTEL["SqlBuilder.OpenTelemetry"]
    end

    subgraph ToolsLayer["Build-Time Tooling"]
        SG["SqlBuilder.SourceGenerators"]
        ROSLYN["SqlBuilder.Analyzers"]
    end

    CORE --> ABS
    PAG --> CORE
    MSSQL --> CORE
    PGSQL --> CORE
    MYSQL --> CORE
    MARIA --> MYSQL
    MARIA --> CORE
    SQLITE --> CORE
    ORACLE --> CORE

    AOT --> CORE
    AOT --> ABS
    DAP --> CORE
    DAPAOT --> AOT
    DAPAOT --> CORE
    OTEL --> CORE
```

---

### Core Architectural Invariants

1. **Strict Immutability (ADR-017)**: Query AST nodes are immutable C# records. Calling any builder method produces a new instance; existing references remain unmodified.
2. **Zero Runtime Reflection in AOT Hot Paths (ADR-013)**: The engine avoids `System.Reflection.Emit`, `MakeGenericType`, and runtime scanning. All entity metadata is resolved at compile time via Source Generators.
3. **Pay-for-Play Modularity (ADR-009)**: Dialect drivers, Dapper, pagination, and OpenTelemetry integrations are segregated into discrete packages. The core AST engine has zero third-party runtime dependencies.
4. **No Hidden State or Ambient Tracking (ADR-007, ADR-023, ADR-024)**: No ambient transaction contexts, no automatic query caching, and no change trackers.

---

### 🧵 Concurrency, Thread Safety & Memory Model

- **Thread-Safe Dialect Compilers**: All compiler instances (`new PostgreSqlCompiler()`, `new SqlServerCompiler()`, etc.) are stateless and immutable. They can be safely instantiated once and registered as singletons in DI containers, then shared across hundreds of concurrent threads.
- **Immutable AST Architecture**: Builders (`SelectQuery<T>`, `UpdateQuery<T>`, etc.) are immutable C# records. Chaining methods returns new record instances via non-destructive mutation (`with`), enabling safe concurrent query branching without race conditions.
- **Pooled Compilation Memory**: Query string assembly rents buffers from `StringBuilderPool` within a scoped `CompilationContext`. Resources are reclaimed immediately via `try/finally` blocks, resulting in Gen-0/1/2 collection stability even under 100,000 queries/second.

---

### 🔒 Security Model & Threat Invariants

`EricksonLopez.SqlBuilder` enforces a defense-in-depth security posture designed to neutralize SQL injection and silent data corruption vectors at both compile-time and runtime:

1. **Strict Value Parameterization**: All values supplied through fluent expressions, comparison helpers (`WhereDate`, `WhereYear`), or collections are converted to positional parameter placeholders (`@p0`, `@p1`). Raw user values are never interpolated into SQL text.
2. **Zero-Allocation Delimiter Escaping (SQL-SEC-001)**: All table, schema, and column identifiers undergo dialect-specific closing delimiter doubling (`"` $\to$ `""` in PostgreSQL/SQLite/Oracle, `]` $\to$ `]]` in SQL Server, `` ` `` $\to$ ```` `` ```` in MySQL). Deliberate quote injection attempts cannot escape identifier boundaries.
3. **Whitelist Identifier Validation (SQL-SEC-002)**: Aggregate projections (`AsCount`, `AsSum`, `AsAvg`, `AsMin`, `AsMax`) and raw column expressions validate identifiers against the character whitelist `[a-zA-Z0-9_.*]`. Invalid characters trigger immediate `ArgumentException`.
4. **Collision-Immune Parameter Registry (SQL-PARAM-001)**: `ParameterManager` verifies that duplicate named parameters carry identical values. Conflicting values throw a fail-fast `InvalidOperationException`, preventing silent query corruption. Auto-generated parameters (`@p0`) automatically skip existing named keys.
5. **Fail-Fast Boundary Validation (SQL-SEM-001)**: `Limit` and `Offset` reject negative integers at invocation time via `ArgumentOutOfRangeException.ThrowIfNegative`.
6. **Raw SQL Boundaries**: Unchecked user input must **never** be passed to `.RawSql()`, `.RawWhere()`, or `.Where(FormattableString)`. These APIs are reserved exclusively for trusted, static, or developer-authored fragments.

### Architectural Boundaries & Non-Goals

- **What `EricksonLopez.SqlBuilder` Guarantees**: Immutable AST query construction (`SelectQuery<T>`, `InsertQuery<T>`, `UpdateQuery<T>`, `DeleteQuery<T>`), dialect-accurate SQL compilation across 6 RDBMS providers, compile-time `[SqlEntity]` source generation, Roslyn SQL safety diagnostics, and reflection-free ADO.NET/Dapper.AOT execution.
- **Explicit Non-Goals (Delegated Elsewhere)**: Full ORM change tracking or lazy loading (intentionally excluded), transaction/Unit of Work lifecycle orchestration and Polly savepoint retries (delegated to `EricksonLopez.DapperExtensions` and `EricksonLopez.Transaction` per [ADR-049](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/decisions/adr-049-boundary-and-coexistence-with-dapper-extensions.md)), and domain-layer specification predicates (`Expression<Func<T, bool>>`, delegated to `EricksonLopez.Specification`).

---

## 🛡️ Best Practices & Anti-Patterns

| Scenario | ❌ Anti-Pattern (Avoid) | ✅ Recommended Best Practice |
|---|---|---|
| **Query Parameterization** | Concatenating raw SQL strings (`"WHERE id = " + id`) | Using strongly-typed lambdas (`u => u.Id == id`) or `FormattableString` interpolation |
| **Unbounded Deletions** | Silencing analyzer warnings when issuing full table deletes | Calling `.WhereAll()` explicitly to declare intentional full-table scope |
| **High-Volume Pagination** | Using `Limit(50).Offset(500000)` on deep API datasets | Utilizing Keyset / Seek pagination (`SeekAfter`) with composite indexed cursor keys |
| **Transactional Resilience** | Wrapping `uow.CommitAsync()` inside a retry loop | Applying retry policies strictly outside the transactional `IUnitOfWork` boundary |
| **Bulk Identity Generation** | Relying on database auto-increment identity return in 50k+ bulk copies | Using client-generated sequential keys (`UUIDv7`, sequential GUIDs, Snowflake IDs) |
| **Query Instance Sharing** | Expecting in-place mutation when invoking `.Where(...)` | Capturing the returned immutable query instance (`query = query.Where(...)`) |
| **Native AOT Publishing** | Omitting Source Generator analyzer reference in `.csproj` | Declaring `SourceGenerators` with `OutputItemType="Analyzer"` |

---

## ⚠️ Troubleshooting & Common Pitfalls

> [!CAUTION]
> Carefully review these common diagnostic issues and resolutions:

### 1. `ESQL001` / `ESQL003`: "DELETE/UPDATE query without a WHERE clause"
- **Cause**: Compiling `Sql.Delete<T>()` or `Sql.Update<T>()` without providing a `.Where()` predicate.
- **Remediation**: Add a valid filter condition (`.Where(x => x.Id == id)`). If you intentionally intend to delete or update every record in the table, invoke `.WhereAll()` explicitly to acknowledge the full-table operation.

### 2. `ESQL002` / `ESQL011`: "Unsafe raw string concatenation detected"
- **Cause**: Passing raw concatenated C# strings into `Sql.Raw(string)` or query filters, introducing SQL injection risks.
- **Remediation**: Use `FormattableString` interpolation (`Sql.Raw($"status = {status}")`) or strongly-typed lambda expressions. The engine automatically extracts interpolated parameters into parameterized `@p0` SQL arguments.

### 3. `ESQL012`: "Retry policy detected inside Unit of Work"
- **Cause**: Wrapping individual SQL statements inside a Polly retry policy while participating in an active transaction scope (`IUnitOfWork`). A failed query leaves the transaction in an aborted state, causing subsequent retries to fail.
- **Remediation**: Place the resilience policy around the entire Unit of Work lifecycle, retrying the transaction from the start upon transient failure.

### 4. Query Not Mutating / Missing Filter
- **Cause**: Invoking `.Where(...)` on a query instance without assigning the result, assuming the query mutates in place.
- **Remediation**: Query builders are immutable. Always capture the return value: `query = query.Where(u => u.IsActive);`.

### 5. Native AOT Trimming Warnings (IL2026/IL3050)
- **Cause**: Using entity classes without `[SqlEntity]` or omitting the `SourceGenerators` analyzer reference.
- **Remediation**: Mark entity classes as `partial`, decorate them with `[SqlEntity("table_name")]`, and ensure `EricksonLopez.SqlBuilder.SourceGenerators` is configured with `OutputItemType="Analyzer"` in your `.csproj`.

### 6. Oracle Native AOT Incompatibility
- **Cause**: Attempting to publish Native AOT applications targeting `EricksonLopez.SqlBuilder.Oracle`.
- **Remediation**: The underlying `Oracle.ManagedDataAccess.Core` driver is not Native AOT compatible. Use JIT deployment or containerized Linux runtimes when targeting Oracle databases.

---

## 🌐 Part of the EricksonLopez Ecosystem

- 🧱 [**EricksonLopez.SharedKernel**](https://github.com/ericksonlopezf/dotnet-shared-kernel) — Foundational domain primitives, specifications, and event contracts for modern .NET.
- ⚡ [**EricksonLopez.Result**](https://github.com/ericksonlopezf/dotnet-result) — High-performance, struct-based Result Pattern & Railway-Oriented Programming ecosystem.
- 🔍 [**EricksonLopez.Specification**](https://github.com/ericksonlopezf/dotnet-specification) — Composable, AOT-first Specification Pattern for domain validation and querying.
- 📬 [**EricksonLopez.Mediator**](https://github.com/ericksonlopezf/dotnet-mediator) — Zero-allocation, struct-based mediator and in-process messaging pipeline.
- 🏢 [**EricksonLopez.MultiTenancy**](https://github.com/ericksonlopezf/dotnet-multitenancy) — Multi-tenant resolution, tenant isolation, and PostgreSQL RLS security framework.
- 📑 [**EricksonLopez.Pagination**](https://github.com/ericksonlopezf/dotnet-pagination) — Keyset, Cursor, and Offset pagination primitives for .NET 10 LTS.

---

## 🤝 Contributing

We welcome community contributions! Please follow these steps to build and test locally:

### Prerequisites

- [.NET 10.0 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Docker Desktop](https://www.docker.com/) or [Podman](https://podman.io/) (required for Testcontainers integration test suites)
- [Git](https://git-scm.com/)

### Local Development Workflow

```bash
# 1. Clone the repository
git clone https://github.com/ericksonlopezf/dotnet-sql-builder.git
cd dotnet-sql-builder

# 2. Restore dependencies
dotnet restore

# 3. Build the entire solution (TreatWarningsAsErrors is enabled)
dotnet build dotnet-sql-builder.slnx --configuration Release

# 4. Run unit and architecture tests
dotnet test tests/EricksonLopez.SqlBuilder.UnitTests/EricksonLopez.SqlBuilder.UnitTests.csproj
dotnet test tests/EricksonLopez.SqlBuilder.ArchitectureTests/EricksonLopez.SqlBuilder.ArchitectureTests.csproj

# 5. Run mutation tests with Stryker
dotnet tool restore
dotnet stryker -c stryker-config.json
```

Please review our governance and community standards:
- [**Contributing Guidelines**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/CONTRIBUTING.md)
- [**Code of Conduct**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/CODE_OF_CONDUCT.md)
- [**Security Policy**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/SECURITY.md)
- [**Migration Guide (v3.0.0)**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/migration-v3.md)
- [**Changelog**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/CHANGELOG.md)
- [**Support Guide**](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/SUPPORT.md)

---

## 📄 License

Distributed under the [MIT License](https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/LICENSE). Copyright © 2026 Erickson Lopez.
