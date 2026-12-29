# Dependency Management

This document describes the Central Package Management (CPM) configuration used in this repository and provides a reference table of all pinned NuGet dependency versions.

---

## Central Package Management (CPM)

This repository uses **Central Package Management** via [`Directory.Packages.props`](../Directory.Packages.props), enabled by:

```xml
<ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
```

**What CPM means for contributors:**

- All `<PackageReference>` entries in individual `.csproj` files **must not** include a `Version` attribute — the version is defined once, centrally, in `Directory.Packages.props`
- To add a new NuGet dependency: add a `<PackageVersion>` entry to `Directory.Packages.props` first, then reference it in the `.csproj`
- Per-project overrides are permitted using `VersionOverride="x.y.z"` on the `<PackageReference>` element (used sparingly — see PostgreSQL note below)

---

## Pinned Dependency Versions

All versions are sourced directly from [`Directory.Packages.props`](../Directory.Packages.props).

### Core Runtime Dependencies

| Package | Version | Used By |
|---------|---------|---------|
| `Dapper` | 2.1.100 | `SqlBuilder.Dapper` |
| `Dapper.AOT` | 1.0.51 | `SqlBuilder.Dapper.Aot` |
| `System.Collections.Immutable` | 10.0.16 | Core AST (`SelectQuery<T>`, `WhereNode`, etc.) |
| `System.Text.Json` | 10.0.16 | Pagination cursor encoding |
| `System.Diagnostics.DiagnosticSource` | 10.0.16 | OpenTelemetry ActivitySource |
| `OpenTelemetry` | 1.22.0 | `SqlBuilder.OpenTelemetry` |
| `OpenTelemetry.Api` | 1.22.0 | `SqlBuilder.OpenTelemetry` |
| `OpenTelemetry.Extensions.Hosting` | 1.22.0 | Sample projects |
| `OpenTelemetry.Exporter.Console` | 1.22.0 | Sample projects |
| `Microsoft.Extensions.Resilience` | 10.10.0 | Resilience helper classes in `SqlBuilder.Dapper` (wraps Polly v8) |
| `Microsoft.Extensions.Logging.Abstractions` | 10.0.16 | Core & resilience error detectors |
| `Microsoft.Extensions.Hosting` | 10.0.16 | Sample projects |

### Database Drivers

| Package | Version | Used By |
|---------|---------|---------|
| `Npgsql` | 10.0.4 | `SqlBuilder.PostgreSql`, `SqlBuilder.Testing` |
| `Microsoft.Data.SqlClient` | 7.1.2 | `SqlBuilder.SqlServer`, `SqlBuilder.Testing` |
| `Microsoft.Data.Sqlite` | 10.0.16 | `SqlBuilder.Sqlite`, `SqlBuilder.Testing` |
| `MySqlConnector` | 3.1.0 | `SqlBuilder.MySql`, `SqlBuilder.MariaDb`, `SqlBuilder.Testing` |
| `Oracle.ManagedDataAccess.Core` | 23.26.401 | `SqlBuilder.Oracle`, `SqlBuilder.Testing` |

### Roslyn / Source Generator Tools

| Package | Version | Used By |
|---------|---------|---------|
| `Microsoft.CodeAnalysis.CSharp` | 5.9.0 | `SqlBuilder.Analyzers`, `SqlBuilder.SourceGenerators` |
| `Microsoft.CodeAnalysis.CSharp.Workspaces` | 5.9.0 | `SqlBuilder.Analyzers` |
| `Microsoft.CodeAnalysis.Analyzers` | 5.9.0 | `SqlBuilder.Analyzers`, `SqlBuilder.SourceGenerators` |
| `Microsoft.CodeAnalysis.PublicApiAnalyzers` | 5.6.0 | All non-test, non-generator source projects |
| `Microsoft.CodeAnalysis.Common` | 5.9.0 | Analyzer testing |
| `Microsoft.SourceLink.GitHub` | 10.0.405 | All projects (global in `Directory.Build.props`) |
| `PolySharp` | 1.17.1 | `SqlBuilder.Analyzers`, `SqlBuilder.SourceGenerators` (polyfills for `netstandard2.0` Roslyn targets) |

### Testing Infrastructure

| Package | Version | Used By |
|---------|---------|---------|
| `xunit` | 2.9.3 | All test projects |
| `xunit.runner.visualstudio` | 4.0.2 | All test projects |
| `Microsoft.NET.Test.Sdk` | 18.13.0 | All test projects |
| `coverlet.collector` | 10.1.1 | Unit test coverage |
| `coverlet.msbuild` | 6.0.4 | Coverage MSBuild integration |
| `Testcontainers` | 4.13.0 | Integration test base |
| `Testcontainers.PostgreSql` | 4.17.0 | PostgreSQL integration tests |
| `Testcontainers.MsSql` | 4.17.0 | SQL Server integration tests |
| `Testcontainers.MySql` | 4.17.0 | MySQL integration tests |
| `Testcontainers.Oracle` | 4.17.0 | Oracle integration tests |
| `AwesomeAssertions` | 9.6.0 | Assertion library |
| `NSubstitute` | 6.2.0 | Mocking |
| `Bogus` | 35.6.5 | Fake data generation |
| `AutoFixture` | 4.18.1 | Test fixture auto-generation |
| `FsCheck` | 3.6.0 | Property-based testing |
| `FsCheck.Xunit` | 3.6.0 | FsCheck xUnit integration |
| `Verify.Xunit` | 31.12.5 | Snapshot testing |
| `TngTech.ArchUnitNET.xUnit` | 0.13.5 | Architecture unit tests (paired with zero-dependency BCL `System.Reflection` assertions) |
| `Microsoft.Extensions.ObjectPool` | 10.0.16 | Core & test infrastructure |
| `Microsoft.CodeAnalysis.CSharp.Analyzer.Testing.XUnit` | 1.1.2 | Analyzer unit tests |
| `Microsoft.CodeAnalysis.CSharp.CodeFix.Testing.XUnit` | 1.1.2 | Code-fix unit tests |
| `Microsoft.CodeAnalysis.CSharp.SourceGenerators.Testing.XUnit` | 1.1.2 | Source generator tests |

### Benchmark & Comparison (Internal Only)

| Package | Version | Used By |
|---------|---------|---------|
| `BenchmarkDotNet` | 0.15.8 | `SqlBuilder.Benchmarks` |
| `SqlKata` | 4.0.1 | Benchmarks (competitor comparison) |
| `SqlKata.Execution` | 4.0.1 | Benchmarks |
| `Dapper.SqlBuilder` | 2.0.78 | Benchmarks |
| `RepoDb` | 1.13.1 | Benchmarks |
| `SqlSugarCore` | 5.1.4.198 | Benchmarks |
| `Microsoft.EntityFrameworkCore` | 10.0.16 | Benchmarks |

### Cloud / Integration

| Package | Version | Used By |
|---------|---------|---------|
| `Azure.Identity` | 1.24.0 | Sample projects |
| `EricksonLopez.SharedKernel` | 5.0.0 | Sample and test projects |
| `EricksonLopez.Result` | 4.0.0 | `SqlBuilder.Abstractions` (Result pattern dependency) |
| `EricksonLopez.Pagination` | 3.0.0 | `SqlBuilder.Pagination`, `SqlBuilder.Dapper` |
| `EricksonLopez.Pagination.Abstractions` | 3.0.0 | `SqlBuilder.Pagination` |

---

## Notes

### Npgsql Version

`SqlBuilder.PostgreSql` uses Npgsql `10.0.4` as pinned in `Directory.Packages.props`. Any per-project `VersionOverride` would be documented in the individual `.csproj`.

### Pre-release Packages

Third-party testing and benchmarking dependencies are pinned via `Directory.Packages.props` and scoped exclusively to test/benchmark projects with no impact on production NuGet packages.

### Updating Dependencies

To update a dependency version:

1. Change the `Version` attribute in [`Directory.Packages.props`](../Directory.Packages.props)
2. Run `dotnet restore dotnet-sql-builder.slnx` to update lock files
3. Run unit and integration tests to verify no regressions

Dependabot is configured to propose NuGet updates weekly (grouped by ecosystem). See [`docs/ci-cd.md`](ci-cd.md#4-quality-gates-matrix) for details.

---

## See Also

- [`Directory.Packages.props`](../Directory.Packages.props) — Authoritative version source
- [`Directory.Build.props`](../Directory.Build.props) — Global MSBuild configuration
- [`docs/build.md`](build.md) — Build system documentation
- [`docs/ci-cd.md`](ci-cd.md) — CI pipeline and Dependabot configuration
