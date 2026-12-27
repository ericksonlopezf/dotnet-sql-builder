# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [3.0.0] - 2026-12-27
### Breaking Changes
- **BC-011: Strict Identifier Validation Across All 14 `PostgreSqlExtensions` Methods**
  - **Component**: `EricksonLopez.SqlBuilder.PostgreSql.PostgreSqlExtensions` (`src/EricksonLopez.SqlBuilder.PostgreSql/PostgreSqlExtensions.cs:21-254`)
  - **Previous State**: PostgreSQL extension methods accepted unvalidated column, alias, composite type, and enum type strings without identifier checks (`SQL-SEC-003`).
  - **Current State**: Added `SqlNamingHelper.ValidateIdentifier` guards across all 14 methods and empty-array checks on `DistinctOn`, throwing `System.ArgumentException` if any column, alias, composite type, or enum type identifier contains invalid characters or is empty.
  - **Impact**: Runtime breaking change (`System.ArgumentException`) for callers passing raw SQL expressions, whitespace, or unvalidated identifiers to `PostgreSqlExtensions` methods.
  - **Migration**: Pass valid SQL identifiers to `PostgreSqlExtensions` methods and use `.Where(FormattableString)` for arbitrary SQL fragments.
    ```csharp
    using EricksonLopez.SqlBuilder;
    using EricksonLopez.SqlBuilder.PostgreSql;

    // Before (Unvalidated raw expression accepted)
    var qBefore = Sql.From<User>().WhereILike("user-name; DROP TABLE users;", "pattern%");

    // After (Valid SQL identifier required)
    var qAfter = Sql.From<User>().WhereILike("user_name", "pattern%");
    ```

- **BC-012: `Window` and `WindowBuilder` Precondition and Identifier Guards**
  - **Component**: `EricksonLopez.SqlBuilder.Window`, `EricksonLopez.SqlBuilder.WindowBuilder<TEntity>` (`src/EricksonLopez.SqlBuilder/Window.cs:41-170`)
  - **Previous State**: Non-positive bucket/offset integers and unvalidated window column/alias strings were accepted at build time (`SQL-ROB-001`, `SQL-ROB-002`).
  - **Current State**: `Window.Ntile(buckets)` and `Window.NthValue(column, n)` throw `System.ArgumentOutOfRangeException` when `<= 0`, and `WindowBuilder<TEntity>` throws `System.ArgumentException` via `SqlNamingHelper.ValidateIdentifier` on invalid column or alias identifiers.
  - **Impact**: Runtime breaking change (`System.ArgumentOutOfRangeException` / `System.ArgumentException`) for callers passing non-positive integers or invalid identifiers to window builders.
  - **Migration**: Pass positive integers (`>= 1`) to `Window.Ntile` / `Window.NthValue` and valid ASCII SQL identifiers to `WindowBuilder<TEntity>`.
    ```csharp
    using EricksonLopez.SqlBuilder;

    // Before (Non-positive bucket count allowed)
    var wBefore = Window.Ntile<Employee>(0).As("quartile");

    // After (Positive bucket count and valid identifier required)
    var wAfter = Window.Ntile<Employee>(4).As("quartile");
    ```

- **BC-013: Outer Parentheses Wrapping Around Compound `OR` Predicates in `WHERE`**
  - **Component**: `EricksonLopez.SqlBuilder.SqlCompilerBase` and dialect compilers (`src/EricksonLopez.SqlBuilder/SqlCompilerBase.cs:717-765`)
  - **Previous State**: Emitted `WHERE A OR B AND Version = @p0`, allowing SQL `AND`-over-`OR` operator precedence to bypass optimistic concurrency checks or keyset cursor filters, and emitted unparenthesized top-level `OR` fragments inside `RawWhereNode`.
  - **Current State**: Wraps compound user `WHERE` predicates in outer parentheses (`WHERE ((A) OR (B)) AND ...`) before appending concurrency token or composite cursor predicates, and wraps top-level `OR` expressions in `RawWhereNode`/`RawHavingNode` with parentheses.
  - **Impact**: Behavioral SQL output change. Snapshot tests asserting exact unparenthesized `WHERE` strings with `OrWhere` or raw `OR` conditions will observe outer parentheses.
  - **Migration**: Update SQL string assertions in unit and snapshot tests to expect parenthesized compound `WHERE` clauses.
    ```csharp
    using EricksonLopez.SqlBuilder;
    using EricksonLopez.SqlBuilder.SqlServer;

    // Before (Unparenthesized OR precedence hazard)
    // Emitted: WHERE Status = @p0 OR Priority = @p1 AND Version = @p2

    // After (Protected grouping around compound OR predicates)
    // Emitted: WHERE ((Status = @p0) OR (Priority = @p1)) AND Version = @p2
    var query = Sql.From<Order>().Where(o => o.Status == "Open").OrWhere(o => o.Priority == 1);
    ```

- **BC-014: `PostgreSqlCompiler` Validation of `CopyNode.Format` Identifier**
  - **Component**: `EricksonLopez.SqlBuilder.PostgreSql.PostgreSqlCompiler` (`src/EricksonLopez.SqlBuilder.PostgreSql/PostgreSqlCompiler.cs:61-65`)
  - **Previous State**: `CopyNode.Format` was interpolated directly into the PostgreSQL `COPY` statement without validation (`REDTEAM-01`).
  - **Current State**: Validates `CopyNode.Format` with `SqlNamingHelper.ValidateIdentifier`, throwing `System.ArgumentException` if `CopyNode.Format` is not a single valid identifier (`text`, `csv`, `binary`).
  - **Impact**: Runtime breaking change (`System.ArgumentException`) for callers passing multi-token options or unvalidated strings in `CopyNode.Format`.
  - **Migration**: Pass only a single valid format identifier (`"text"`, `"csv"`, or `"binary"`) to `CopyNode`.
    ```csharp
    using EricksonLopez.SqlBuilder.PostgreSql;

    // Before (Multi-token format string interpolated directly)
    var nodeBefore = new CopyNode("users", ["id", "email"], "STDIN", "CSV HEADER DELIMITER ';'");

    // After (Single valid format identifier required)
    var nodeAfter = new CopyNode("users", ["id", "email"], "STDIN", "csv");
    ```

- **BC-015: `BulkInsertOperation<T>` Visibility Changed from `public` to `internal`**
  - **Component**: `EricksonLopez.SqlBuilder.Builders.Bulk.Operations.BulkInsertOperation<T>` (`src/EricksonLopez.SqlBuilder/Builders/Bulk/Operations/BulkInsertOperation.cs:12-20`)
  - **Previous State**: `BulkInsertOperation<T>` was exposed as a `public sealed class` in `EricksonLopez.SqlBuilder.Builders.Bulk.Operations`.
  - **Current State**: Changed visibility to `internal sealed class BulkInsertOperation<T> : IBulkOperation<T> where T : IStaticEntityMetadata<T>`.
  - **Impact**: Compile-time (`CS0122`) and binary breaking change for external code directly referencing, instantiating, or casting to `BulkInsertOperation<T>`.
  - **Migration**: Program against the public `IBulkOperation<T>` contract returned by `Sql.Bulk<T>(entities).Insert()`.
    ```csharp
    using System.Collections.Generic;
    using EricksonLopez.SqlBuilder;
    using EricksonLopez.SqlBuilder.Builders.Bulk.Operations;

    // Before (Direct cast to concrete BulkInsertOperation<T>)
    BulkInsertOperation<Order> opBefore = (BulkInsertOperation<Order>)Sql.Bulk<Order>(orders).Insert();

    // After (Program against public IBulkOperation<T> contract)
    IBulkOperation<Order> opAfter = Sql.Bulk<Order>(orders).Insert();
    ```

- **BC-016: `AotConnectionExtensions` `ISqlQuery` Overloads Annotated with `[RequiresDynamicCode]` and `[RequiresUnreferencedCode]`**
  - **Component**: `EricksonLopez.SqlBuilder.Aot.AotConnectionExtensions` (`src/EricksonLopez.SqlBuilder.Aot/AotConnectionExtensions.cs:54-265`)
  - **Previous State**: All 8 `ISqlQuery`-accepting overloads on `AotConnectionExtensions` lacked trimming and Native AOT annotations despite compiling LINQ expression trees dynamically at runtime.
  - **Current State**: Annotated all 8 `ISqlQuery` overloads on `AotConnectionExtensions` with `[RequiresDynamicCode]` and `[RequiresUnreferencedCode]`, emitting `IL2026` and `IL3050` diagnostics in trimmed/AOT builds.
  - **Impact**: Compile-time breaking change (`IL2026` / `IL3050` under `<EnableTrimAnalyzer>true</EnableTrimAnalyzer>`, `<PublishAot>true</PublishAot>`, and `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`) when invoking `AotConnectionExtensions` with `ISqlQuery` instead of pre-compiled `SqlResult`.
  - **Migration**: Pre-compile queries into `SqlResult` via `compiler.Compile(query)` (or construct `RawQuery` directly) and pass the source-generated parser `T.GetReaderParser()` to `SqlResult` overloads.
    ```csharp
    using System.Data;
    using System.Threading;
    using EricksonLopez.SqlBuilder;
    using EricksonLopez.SqlBuilder.Abstractions;
    using EricksonLopez.SqlBuilder.Aot;
    using EricksonLopez.SqlBuilder.SqlServer;

    // Before (Emits IL2026 and IL3050 under Native AOT / trim analysis)
    var selectQuery = Sql.From<User>().Where(u => u.IsActive);
    var usersBefore = await connection.AotQueryAsync<User>(selectQuery, new SqlServerCompiler());

    // After (Pre-compiled SqlResult + source-generated parser: zero IL2026/IL3050 warnings)
    var raw = new RawQuery($"SELECT [id], [name] FROM [users] WHERE [is_active] = {true}");
    var compiled = new SqlResult(raw.RawSql, raw.Parameters!);
    var usersAfter = await connection.AotQueryAsync(compiled, User.GetReaderParser(), cancellationToken: CancellationToken.None);
    ```

- **BC-017: `ExcludeGeneratedRule<TEntity>` Excludes `ColumnFlags.Identity` Alongside `GeneratedAlways` and `Computed`**
  - **Component**: `EricksonLopez.SqlBuilder.ColumnSelection.Rules.ExcludeGeneratedRule<TEntity>` (`src/EricksonLopez.SqlBuilder/ColumnSelection/Rules/ExcludeGeneratedRule.cs:22-26`)
  - **Previous State**: Only filtered out `ColumnFlags.GeneratedAlways` and `ColumnFlags.Computed`, leaving `ColumnFlags.Identity` columns included when `ExcludeGenerated()` was applied.
  - **Current State**: Updated to exclude `ColumnFlags.Identity` alongside `ColumnFlags.GeneratedAlways` and `ColumnFlags.Computed`.
  - **Impact**: Behavioral SQL generation change for entities with `ColumnFlags.Identity` properties using `Sql.Bulk<T>(entities).ExcludeGenerated()`.
  - **Migration**: Remove manual `.Except(...)` workarounds for identity columns, or use `Only(...)` / custom `IColumnSelectionRule<TEntity>` rules when explicit identity insertion is required.
    ```csharp
    using EricksonLopez.SqlBuilder;

    // Before (Required manual exclusion of identity column when using ExcludeGenerated)
    var opBefore = Sql.Bulk(users).ExcludeGenerated().Except(0).Insert();

    // After (ColumnFlags.Identity automatically excluded by ExcludeGenerated)
    var opAfter = Sql.Bulk(users).ExcludeGenerated().Insert();
    ```

- **BC-018: `CrudTestsBase<TFixture>` Encapsulated `Fixture` Field as Protected Property (`CA1051`)**
  - **Component**: `EricksonLopez.SqlBuilder.Testing.Abstractions.CrudTestsBase<TFixture>` and `EricksonLopez.SqlBuilder.Testing.Infrastructure.CrudTestsBase<TFixture>` (`src/EricksonLopez.SqlBuilder.Testing/Abstractions/CrudTestsBase.cs:29`)
  - **Previous State**: Exposed `protected readonly TFixture Fixture;` as a visible instance field.
  - **Current State**: Replaced with `protected TFixture Fixture { get; }` to satisfy `CA1051` and enforce encapsulation.
  - **Impact**: Binary breaking change for derived integration test classes compiled against `2.0.0` (`System.MissingFieldException` until recompiled), and compile-time error if passed by `ref`/`in`.
  - **Migration**: Recompile derived test classes against `3.0.0` and copy `Fixture` to a local variable if a `ref`/`in` parameter is required.
    ```csharp
    using EricksonLopez.SqlBuilder.Testing.Infrastructure;

    // Before (2.0.0 exposed protected readonly field)
    public sealed class MyTests(PostgreSqlFixture fixture) : CrudTestsBase<PostgreSqlFixture>(fixture)
    {
        public DatabaseFixture GetFixture() => Fixture;
    }

    // After (3.0.0 exposes protected get-only property; recompile derived classes)
    public sealed class MyUpdatedTests(PostgreSqlFixture fixture) : CrudTestsBase<PostgreSqlFixture>(fixture)
    {
        public DatabaseFixture GetFixture() => Fixture;
    }
    ```

- **BC-019: `QueryTestingExtensions.ShouldGenerate` Throws `Xunit.Sdk.XunitException` Instead of `System.Exception` (`CA2201`)**
  - **Component**: `EricksonLopez.SqlBuilder.Testing.QueryTestingExtensions.ShouldGenerate` (`src/EricksonLopez.SqlBuilder.Testing/QueryTestingExtensions.cs:34-50`)
  - **Previous State**: Threw bare `System.Exception` on generated SQL or parameter mismatches.
  - **Current State**: Throws `Xunit.Sdk.XunitException` for clear xUnit failure attribution and `CA2201` compliance.
  - **Impact**: Behavioral breaking change for test suites or wrappers asserting `Assert.Throws<Exception>(...)` on `ShouldGenerate` failures.
  - **Migration**: Assert `Xunit.Sdk.XunitException` (or `Assert.ThrowsAny<Exception>`) when testing `ShouldGenerate` mismatch behavior.
    ```csharp
    using System;
    using EricksonLopez.SqlBuilder;
    using EricksonLopez.SqlBuilder.Testing;
    using Xunit;
    using Xunit.Sdk;

    // Before (2.0.0 threw bare System.Exception)
    Assert.Throws<Exception>(() => query.ShouldGenerate(compiler, "INVALID SQL"));

    // After (3.0.0 throws Xunit.Sdk.XunitException)
    Assert.Throws<XunitException>(() => query.ShouldGenerate(compiler, "INVALID SQL"));
    ```

- **BC-020: Upstream Major Dependency Upgrades (`Result 4.0.0`, `SharedKernel 5.0.0`, `Pagination 3.0.0`)**
  - **Component**: Transitive dependency contracts across `EricksonLopez.SqlBuilder.*` (`Directory.Packages.props:69-72`)
  - **Previous State**: Referenced `EricksonLopez.Result` `3.0.0`, `EricksonLopez.SharedKernel` `4.1.0`, and `EricksonLopez.Pagination` / `EricksonLopez.Pagination.Abstractions` `2.0.0` (and `0.0.0-alpha.0` in `2.0.0` NuGet metadata).
  - **Current State**: Upgraded to `EricksonLopez.Result` `4.0.0` (22 breaking changes, exposed in `BoundSelectQuery<T>.ToResultAsync`/`ToPagedListAsync` and `ConnectionSqlExtensions`), `EricksonLopez.SharedKernel` `5.0.0`, and `EricksonLopez.Pagination` / `EricksonLopez.Pagination.Abstractions` `3.0.0` (17 breaking changes, exposed in `SqlBuilderPaginationExtensions` and `DapperPaginationExtensions`).
  - **Impact**: Transitive major-version binary and source breaking change requiring all consumers to align with `Result 4.0.0`, `SharedKernel 5.0.0`, and `Pagination 3.0.0`.
  - **Migration**: Upgrade consumer `Directory.Packages.props` and project references to `EricksonLopez.Result 4.0.0`, `EricksonLopez.SharedKernel 5.0.0`, and `EricksonLopez.Pagination 3.0.0`.
    ```xml
    <!-- Before (2.0.0 upstream pins) -->
    <PackageVersion Include="EricksonLopez.Result" Version="3.0.0" />
    <PackageVersion Include="EricksonLopez.Pagination" Version="2.0.0" />

    <!-- After (3.0.0 lockstep upstream pins) -->
    <PackageVersion Include="EricksonLopez.Result" Version="4.0.0" />
    <PackageVersion Include="EricksonLopez.Pagination" Version="3.0.0" />
    ```

- **BC-021: `EricksonLopez.SqlBuilder.Dapper` Deduplicated Pagination Types and Updated `DapperPaginationExtensions` (`CP0001`, `CP0002`)**
  - **Component**: `EricksonLopez.SqlBuilder.Dapper.DapperPaginationExtensions` (`src/EricksonLopez.SqlBuilder.Dapper/DapperPaginationExtensions.cs:35-41`)
  - **Previous State**: In `2.0.0`, `EricksonLopez.SqlBuilder.Dapper` embedded duplicate `EricksonLopez.Pagination.PagedList<T>` and `CountedPagedList<T>` types and exposed `QueryPagedRawAsync<T>`, `QueryPagedMultipleAsync<T>`, and `QueryPagedAsync<T>` without `CancellationToken`.
  - **Current State**: Removes the embedded pagination types in favor of canonical `EricksonLopez.Pagination` `3.0.0` types, deletes `QueryPagedRawAsync<T>` and `QueryPagedMultipleAsync<T>`, and adds `CancellationToken cancellationToken = default` to `QueryPagedAsync<T>`.
  - **Impact**: Binary and source breaking change (`CP0001`, `CP0002`, `CS0117`, `TypeLoadException`) for consumers using removed pagination helpers or pre-compiled `QueryPagedAsync<T>` call sites.
  - **Migration**: Reference `EricksonLopez.Pagination` `3.0.0`, replace `QueryPagedRawAsync`/`QueryPagedMultipleAsync` with `SelectQuery<T>` + `QueryPagedAsync<T>` (or Dapper `QueryMultipleAsync`), and recompile callers of `QueryPagedAsync<T>`.
    ```csharp
    using System.Data;
    using System.Threading;
    using EricksonLopez.Pagination.Abstractions;
    using EricksonLopez.SqlBuilder;
    using EricksonLopez.SqlBuilder.Dapper;

    // Before (2.0.0 removed raw helper and 4-arg QueryPagedAsync)
    var pageBefore = await connection.QueryPagedRawAsync<User>("SELECT * FROM users", "SELECT COUNT(*) FROM users", parameters);

    // After (3.0.0 uses typed SelectQuery<T> and CancellationToken-enabled QueryPagedAsync)
    var query = Sql.From<User>().Where(u => u.IsActive);
    var pageAfter = await connection.QueryPagedAsync(query, parameters, countTotal: true, cancellationToken: CancellationToken.None);
    ```

- **BC-022: `EricksonLopez.SqlBuilder.Pagination` `ICursorEncoder` Relocated to `EricksonLopez.Pagination.Abstractions` (`CP0002`)**
  - **Component**: `EricksonLopez.SqlBuilder.Pagination.SqlBuilderPaginationExtensions` (`src/EricksonLopez.SqlBuilder.Pagination/SqlBuilderPaginationExtensions.cs:73-144`)
  - **Previous State**: `ApplyCursor<T, TKey>` and `ToCursorPagedList<T, TKey>` accepted `EricksonLopez.Pagination.ICursorEncoder?` from `EricksonLopez.Pagination` `2.0.0`.
  - **Current State**: Both methods accept `EricksonLopez.Pagination.Abstractions.ICursorEncoder?` matching `EricksonLopez.Pagination` `3.0.0`.
  - **Impact**: Binary breaking change (`CP0002` / `MissingMethodException`) and compile-time error (`CS0246`) if importing `ICursorEncoder` solely from `EricksonLopez.Pagination`.
  - **Migration**: Add `using EricksonLopez.Pagination.Abstractions;` where referencing `ICursorEncoder` and recompile against `3.0.0`.
    ```csharp
    using EricksonLopez.Pagination;
    using EricksonLopez.Pagination.Abstractions;
    using EricksonLopez.SqlBuilder;
    using EricksonLopez.SqlBuilder.Pagination;

    // Before (2.0.0 resolved ICursorEncoder from EricksonLopez.Pagination)
    // After (3.0.0 resolves ICursorEncoder from EricksonLopez.Pagination.Abstractions)
    ICursorEncoder encoder = new Base64CursorEncoder();
    var pagedQuery = Sql.From<Order>().ApplyCursor(parameters, o => o.Id, encoder);
    ```

- **BC-023: `EricksonLopez.SqlBuilder.PostgreSql` Removed Legacy `BulkParameters`, `TransactionExtensions`, and Raw `NpgsqlParameter[]` Overloads (`CP0001`, `CP0002`)**
  - **Component**: `EricksonLopez.SqlBuilder.PostgreSql` (`src/EricksonLopez.SqlBuilder.PostgreSql/PostgreSqlDapperExtensions.cs:34-114`)
  - **Previous State**: In `2.0.0`, exposed `BulkParameters`, `BulkParameters<T>`, `TransactionExtensions`, and raw `NpgsqlParameter[]` overloads on `PostgreSqlDapperExtensions.BulkInsertAsync` and `BulkUpsertAsync`.
  - **Current State**: Removed those legacy classes and raw `NpgsqlParameter[]` overloads in favor of `NpgsqlCopyStrategy`, `NpgsqlBulkMergeStrategy`, `PostgreSqlDapperExtensions.BulkCopyAsync<T>`, and `BulkInsertUnnestAsync<T>`.
  - **Impact**: Binary and source breaking change (`CP0001`, `CP0002`, `CS0246`, `CS0117`) for consumers referencing `BulkParameters`, `TransactionExtensions`, or raw `NpgsqlParameter[]` bulk methods.
  - **Migration**: Migrate bulk ingestion to `NpgsqlCopyStrategy.BulkInsertAsync<T>`, `NpgsqlBulkMergeStrategy.BulkMergeAsync<T>`, or `PostgreSqlDapperExtensions.BulkCopyAsync<T>`, and manage transactions via `NpgsqlConnection.BeginTransactionAsync`.
    ```csharp
    using System.Threading;
    using EricksonLopez.SqlBuilder.PostgreSql;

    // Before (2.0.0 legacy BulkParameters & raw BulkInsertAsync)
    var parameters = BulkParameters.From(users).Add("name", u => u.Name, NpgsqlTypes.NpgsqlDbType.Text).Build();
    await connection.BulkInsertAsync("INSERT INTO users (name) SELECT * FROM UNNEST(@name)", parameters);

    // After (3.0.0 AOT-safe typed NpgsqlCopyStrategy)
    await NpgsqlCopyStrategy.BulkInsertAsync(connection, users, cancellationToken: CancellationToken.None);
    ```

- **BC-024: `EricksonLopez.SqlBuilder.Analyzers` and `SourceGenerators` Relocated Assets to `analyzers/dotnet/cs` (`PKV006`) and Raised Roslyn Floor**
  - **Component**: NuGet packaging layout and Roslyn host version for `EricksonLopez.SqlBuilder.Analyzers` and `EricksonLopez.SqlBuilder.SourceGenerators` (`src/EricksonLopez.SqlBuilder.Analyzers/EricksonLopez.SqlBuilder.Analyzers.csproj:29-34`)
  - **Previous State**: In `2.0.0`, assemblies were packed under `lib/netstandard2.0/` against Roslyn `4.8.0` / `4.10.0`, exposing analyzer/generator DLLs as compile-time runtime references.
  - **Current State**: Packed exclusively under `analyzers/dotnet/cs/` (`IncludeBuildOutput=false`) and compiled against `Microsoft.CodeAnalysis.CSharp` `5.9.0`.
  - **Impact**: Package validation layout change (`PKV006`) and compiler host requirement: projects referencing these packages no longer receive `lib/netstandard2.0` runtime assemblies and require a Roslyn `5.9.0`-compatible .NET 10 SDK/MSBuild host.
  - **Migration**: Reference both packages as build-time analyzers (`PrivateAssets="all"`) on .NET 10 SDK toolchains rather than runtime libraries.
    ```xml
    <!-- Before (2.0.0 exposed lib/netstandard2.0 runtime assets) -->
    <PackageReference Include="EricksonLopez.SqlBuilder.Analyzers" Version="2.0.0" />

    <!-- After (3.0.0 analyzers/dotnet/cs build-time tooling) -->
    <PackageReference Include="EricksonLopez.SqlBuilder.Analyzers" Version="3.0.0" PrivateAssets="all" />
    ```

- **BC-025: Target Framework Modernization to Pure `.NET 10 LTS` (`net10.0`) Runtime Floor**
  - **Component**: Target framework monikers across all 14 runtime, dialect, execution adapter, and testing packages (`src/EricksonLopez.SqlBuilder/EricksonLopez.SqlBuilder.csproj:4`)
  - **Previous State**: Multi-targeted `net8.0`, `net9.0`, and `net10.0`.
  - **Current State**: Targets pure `net10.0` Modern LTS across all 14 runtime/dialect/adapter/testing packages while preserving `netstandard2.0` exclusively on `EricksonLopez.SqlBuilder.Analyzers` and `EricksonLopez.SqlBuilder.SourceGenerators`.
  - **Impact**: Consumers targeting `.NET 8` (`net8.0`) or `.NET 9` (`net9.0`) fail NuGet restore (`NU1202`) when upgrading to `3.0.0`.
  - **Migration**: Retarget consuming projects to `<TargetFramework>net10.0</TargetFramework>`, or stay on `2.0.0` until upgrading to .NET 10 LTS.
    ```xml
    <!-- Before (2.0.0 supported net8.0 / net9.0 / net10.0) -->
    <TargetFramework>net8.0</TargetFramework>

    <!-- After (3.0.0 requires net10.0 LTS) -->
    <TargetFramework>net10.0</TargetFramework>
    ```

- **BC-026: `MySqlExtensions` and `MariaDbExtensions` Strict Identifier, JSON Path, Empty-Column, and Offset Validation**
  - **Component**: `EricksonLopez.SqlBuilder.MySql.MySqlExtensions` and `EricksonLopez.SqlBuilder.MariaDb.MariaDbExtensions` (`src/EricksonLopez.SqlBuilder.MySql/MySqlExtensions.cs:25-185`)
  - **Previous State**: `WhereJsonExtract`, `SelectJsonArrayAgg`, `SelectJsonObjectAgg`, `WhereFullText`, `OrderByFullText`, and `Paginate` interpolated column names, aliases, and JSON paths without identifier or grammar checks and allowed `int` overflow in `Paginate`.
  - **Current State**: Enforces strict ASCII SQL identifier validation (`ValidateIdentifier` / `ValidateSimpleIdentifier`), strict JSON path syntax (`$.member` / `$[index]`), non-empty `columns` arrays (`ArgumentException`), and `int.MaxValue` offset overflow guards (`ArgumentOutOfRangeException`).
  - **Impact**: Runtime breaking change (`System.ArgumentException` / `System.ArgumentOutOfRangeException`) for callers passing qualified aliases, invalid JSON paths, empty column lists, or overflowing pagination offsets.
  - **Migration**: Pass valid ASCII SQL identifiers, unqualified aliases, canonical `$.path` JSON expressions, non-empty column arrays, and valid page bounds.
    ```csharp
    using EricksonLopez.SqlBuilder;
    using EricksonLopez.SqlBuilder.MySql;

    // Before (Unvalidated JSON path and qualified alias accepted)
    var qBefore = Sql.From<User>().SelectJsonArrayAgg("u.name", "u.names");

    // After (Valid column identifier and unqualified alias required)
    var qAfter = Sql.From<User>().SelectJsonArrayAgg("u.name", "names");
    ```

- **BC-027: `PostgreSqlDapperExtensions.BulkInsertUnnestAsync<T>` Annotated with `[RequiresDynamicCode]` and `[RequiresUnreferencedCode]`**
  - **Component**: `EricksonLopez.SqlBuilder.PostgreSql.PostgreSqlDapperExtensions.BulkInsertUnnestAsync<T>` (`src/EricksonLopez.SqlBuilder.PostgreSql/PostgreSqlDapperExtensions.cs:106-113`)
  - **Previous State**: Suppressed `IL3050` internally via `[UnconditionalSuppressMessage("AOT", "IL3050")]` without exposing AOT/trim requirements to callers.
  - **Current State**: Annotated with `[RequiresDynamicCode]` and `[RequiresUnreferencedCode]` because runtime `Array.CreateInstance` and `MakeGenericType` are incompatible with strict Native AOT trimming.
  - **Impact**: Compile-time breaking change (`IL2026` / `IL3050` under `EnableTrimAnalyzer=true` / `PublishAot=true` and `TreatWarningsAsErrors=true`) for Native AOT callers of `BulkInsertUnnestAsync<T>`.
  - **Migration**: Use `NpgsqlCopyStrategy.BulkInsertAsync<T>` (`IStaticEntityMetadata<T>`) for zero-reflection Native AOT PostgreSQL bulk ingestion.
    ```csharp
    using System.Threading;
    using EricksonLopez.SqlBuilder.PostgreSql;

    // Before (Emits IL2026 and IL3050 in Native AOT builds)
    await connection.BulkInsertUnnestAsync(users, cancellationToken: CancellationToken.None);

    // After (100% Native AOT safe via source-generated metadata)
    await NpgsqlCopyStrategy.BulkInsertAsync(connection, users, cancellationToken: CancellationToken.None);
    ```

- **BC-028: `UnsafeStringConcatenationAnalyzer` (`ESQL002`) Expanded to `RawHaving`, `RawJoin`, `RawOrderBy`, and `new RawQuery(...)`**
  - **Component**: `EricksonLopez.SqlBuilder.Analyzers.UnsafeStringConcatenationAnalyzer` (`src/EricksonLopez.SqlBuilder.Analyzers/UnsafeStringConcatenationAnalyzer.cs:26-90`)
  - **Previous State**: `ESQL002` (`DiagnosticSeverity.Error`) only inspected `RawWhere`, `RawSelect`, and `Raw` method invocations for `+` string concatenation.
  - **Current State**: Expanded `ESQL002` (`DiagnosticSeverity.Error`) to also inspect `RawHaving`, `RawJoin`, `RawOrderBy`, and `new RawQuery(...)` object/implicit object creation expressions.
  - **Impact**: Compile-time breaking change (`ESQL002` build error) for any consumer passing `+`-concatenated strings to `RawHaving`, `RawJoin`, `RawOrderBy`, or `new RawQuery(...)`.
  - **Migration**: Replace `+` string concatenation with interpolated `FormattableString` or `SqlInterpolatedStringHandler` expressions.
    ```csharp
    using EricksonLopez.SqlBuilder;

    // Before (Compile-time error ESQL002 in 3.0.0)
    var qBefore = new RawQuery("SELECT * FROM users WHERE name = '" + name + "'");

    // After (Safe compile-time parameterization)
    var qAfter = new RawQuery($"SELECT * FROM users WHERE name = {name}");
    ```

- **BC-029: Multi-Table `DELETE` (`USING`/`JOIN`) and Oracle `UPDATE` (`FROM`/`JOIN`) Throw `NotSupportedException`**
  - **Component**: `EricksonLopez.SqlBuilder.SqlCompilerBase` and `EricksonLopez.SqlBuilder.Oracle.OracleCompiler` (`src/EricksonLopez.SqlBuilder/SqlCompilerBase.cs:671-682`)
  - **Previous State**: `SqlCompilerBase.CompileDelete` silently ignored `FromNode`/`JoinNodes` (emitting `DELETE FROM t WHERE ...` without the join/using clauses), and `OracleCompiler.CompileUpdate` emitted invalid `UPDATE ... FROM ... JOIN ...` SQL.
  - **Current State**: Both `SqlCompilerBase.CompileDelete` (when `FromNode != null` or `JoinNodes.Count > 0`) and `OracleCompiler.CompileUpdate` (when `FromNode != null` or `JoinNodes.Count > 0`) now fail fast by throwing `System.NotSupportedException`.
  - **Impact**: Runtime breaking change (`System.NotSupportedException`) for queries combining `.Using()` or `.Join()` with `DeleteQuery<T>` or `OracleCompiler` `UpdateQuery<T>`.
  - **Migration**: Express cross-table filters in `DELETE` and Oracle `UPDATE` using `WhereExists` or `WhereIn` subqueries instead of `Using`/`Join`.
    ```csharp
    using EricksonLopez.SqlBuilder;

    // Before (Throws NotSupportedException in 3.0.0)
    var delBefore = Sql.Delete<Order>().Using<User>().Where(o => o.Status == "Cancelled");

    // After (Portable subquery predicate)
    var activeUsers = Sql.From<User>().Where(u => !u.IsActive).Select(u => u.Id);
    var delAfter = Sql.Delete<Order>().WhereIn(o => o.UserId, activeUsers);
    ```

- **BC-030: `UpdateQuery<T>.Set(T)` and `DiffUpdateExtensions.ApplyDiffUpdate<T>` Exclude Primary Key (`Id`) and Reject Whitespace Table Names**
  - **Component**: `EricksonLopez.SqlBuilder.UpdateQuery<T>` and `EricksonLopez.SqlBuilder.DiffUpdateExtensions` (`src/EricksonLopez.SqlBuilder/UpdateQuery.cs:66-115`)
  - **Previous State**: `UpdateQuery<T>.Set(entity)` and `ApplyDiffUpdate(original, current)` emitted the primary key column (`Id`) in the `SET` clause, and `Update(string? tableName)` accepted whitespace strings without throwing.
  - **Current State**: Automatically excludes the resolved primary key column (`Id`/`id`) from `SET` when the entity has multiple columns, and throws `System.ArgumentException` when a non-null whitespace `tableName` is passed to `Update(tableName)`.
  - **Impact**: Behavioral SQL output change for `UpdateQuery<T>.Set(entity)` and `ApplyDiffUpdate` snapshot assertions, plus `System.ArgumentException` on whitespace table overrides.
  - **Migration**: Update SQL snapshot expectations to omit `Id` from generated `SET` clauses (or call `.Set(u => u.Id, newId)` explicitly if updating a primary key intentionally) and pass non-whitespace table names.
    ```csharp
    using EricksonLopez.SqlBuilder;

    // Before (2.0.0 emitted SET id = @p0, name = @p1)
    var updateBefore = Sql.Update<User>().Set(user).Where(u => u.Id == user.Id);

    // After (3.0.0 omits PK from SET automatically; explicit .Set() required to mutate PK)
    var updateAfter = Sql.Update<User>().Set(user).Where(u => u.Id == user.Id);
    ```

- **BC-031: Strict ASCII Identifier Grammar in `SqlNamingHelper` / `ParameterManager.AddNamed` and Dialect Parameter Limits**
  - **Component**: `EricksonLopez.SqlBuilder.SqlNamingHelper`, `ParameterManager`, and dialect compilers (`src/EricksonLopez.SqlBuilder/SqlNamingHelper.cs:91-145`)
  - **Previous State**: `SqlNamingHelper.ValidateIdentifier` only rejected whitespace and a narrow punctuation blocklist, `ParameterManager.AddNamed` did not validate identifier syntax, and PostgreSQL/MySQL/Oracle/SQLite compilers imposed no parameter-count cap.
  - **Current State**: `ValidateIdentifier` enforces strict ASCII identifier grammar (`[A-Za-z_][A-Za-z0-9_]*` segments), `ParameterManager.AddNamed` validates stripped names and rejects prefix-only strings (`@`, `$`, `:`), and dialect compilers enforce hard caps (`65535` on PostgreSQL/MySQL/Oracle, `32766` on SQLite) throwing `System.InvalidOperationException`.
  - **Impact**: Runtime breaking change (`System.ArgumentException` on non-ASCII or digit-prefixed identifiers/parameter names; `System.InvalidOperationException` when exceeding dialect parameter limits).
  - **Migration**: Use valid ASCII `[A-Za-z_][A-Za-z0-9_]*` names for identifiers and named parameters, and split oversized queries or batches below the engine parameter cap.
    ```csharp
    using EricksonLopez.SqlBuilder;

    // Before (Non-ASCII or prefix-only parameter names tolerated)
    var rawBefore = new RawQuery("SELECT * FROM users WHERE id = @1id", new Dictionary<string, object?> { ["1id"] = 42 });

    // After (Strict ASCII identifier starting with letter or underscore required)
    var rawAfter = new RawQuery("SELECT * FROM users WHERE id = @user_id", new Dictionary<string, object?> { ["user_id"] = 42 });
    ```

- **BC-032: `SqlBuilderConnectionContext` Fail-Closed Guard on Uninitialized `default` Struct**
  - **Component**: `EricksonLopez.SqlBuilder.Dapper.SqlBuilderConnectionContext` (`src/EricksonLopez.SqlBuilder.Dapper/SqlBuilderConnectionContext.cs:45-98`)
  - **Previous State**: Invoking `Insert`, `Update`, or `Delete` on `default(SqlBuilderConnectionContext)` returned query builders backed by a `null` connection without failing immediately.
  - **Current State**: Added `EnsureInitialized()` across `Insert`, `Update`, and `Delete`, throwing `System.InvalidOperationException` when `_connection` is `null`.
  - **Impact**: Runtime breaking change (`System.InvalidOperationException`) for code calling `Insert`, `Update`, or `Delete` on an uninitialized `default(SqlBuilderConnectionContext)`.
  - **Migration**: Obtain `SqlBuilderConnectionContext` strictly via `connection.Sql()` (or `new SqlBuilderConnectionContext(connection)`).
    ```csharp
    using System.Data;
    using EricksonLopez.SqlBuilder.Dapper;

    // Before (Uninitialized default struct allowed builder creation)
    SqlBuilderConnectionContext ctxBefore = default;

    // After (Initialize via connection.Sql() extension)
    SqlBuilderConnectionContext ctxAfter = connection.Sql();
    var insertQuery = ctxAfter.Insert(user);
    ```

- **BC-033: `CursorPaginationExtensions.Seek` Fail-Fast Null and Positive-Limit Precondition Guards**
  - **Component**: `EricksonLopez.SqlBuilder.CursorPaginationExtensions.Seek<T>` (`src/EricksonLopez.SqlBuilder/CursorPaginationExtensions.cs:34-37`)
  - **Previous State**: `Seek` did not validate `query`, `column`, or `lastValue` for `null` and deferred negative `limit` checks to `Limit`, while allowing `limit == 0`.
  - **Current State**: Enforces `ArgumentNullException.ThrowIfNull` on `query`, `column`, and `lastValue`, and `ArgumentOutOfRangeException.ThrowIfLessThan(limit, 1)` on `limit`.
  - **Impact**: Runtime breaking change (`System.ArgumentNullException` on `null` `lastValue`; `System.ArgumentOutOfRangeException` on `limit <= 0`).
  - **Migration**: Pass a non-null cursor key value and a positive `limit >= 1` to `Seek<T>`.
    ```csharp
    using EricksonLopez.SqlBuilder;

    // Before (limit: 0 accepted; null lastValue emitted unguarded parameter)
    var qBefore = Sql.From<Order>().Seek(o => o.Id, lastValue: 0, limit: 0);

    // After (Non-null lastValue and limit >= 1 required)
    var qAfter = Sql.From<Order>().Seek(o => o.Id, lastValue: 0, limit: 25);
    ```

- **BC-034: `NpgsqlBulkMergeStrategy` and `SqlBulkMergeStrategy` Fail Fast When No Primary Key Is Defined**
  - **Component**: `EricksonLopez.SqlBuilder.PostgreSql.NpgsqlBulkMergeStrategy` and `EricksonLopez.SqlBuilder.SqlServer.SqlBulkMergeStrategy` (`src/EricksonLopez.SqlBuilder.PostgreSql/NpgsqlBulkMergeStrategy.cs:169-172`)
  - **Previous State**: Entities without a `ColumnFlags.PrimaryKey` column produced malformed SQL (`ON CONFLICT ()` / `ON ()`) and failed at the database driver (`PostgresException` / `SqlException`).
  - **Current State**: Throws `System.InvalidOperationException` prior to SQL execution when no `PrimaryKey` column is defined on `T`.
  - **Impact**: Runtime exception-type breaking change (`System.InvalidOperationException` instead of database driver exceptions) when calling `BulkMergeAsync<T>` on keyless entities.
  - **Migration**: Annotate the entity's key property with `[Key]` (or `[DatabaseGenerated]`) so `IStaticEntityMetadata<T>` exposes `ColumnFlags.PrimaryKey`.
    ```csharp
    using EricksonLopez.SqlBuilder.Annotations;

    // Before (Keyless entity threw PostgresException/SqlException at DB execution)
    // After (Annotate key property with [Key] to satisfy BulkMergeAsync precondition)
    [SqlEntity("audit_items")]
    public partial class AuditItem
    {
        [Key]
        public long Id { get; set; }
    }
    ```

### Added
- **Oracle Native Bulk Copy:**
  - Implemented `OracleBulkCopyStrategy` (`src/EricksonLopez.SqlBuilder.Oracle/OracleBulkCopyStrategy.cs:32-120`) and `OracleEntityDataReader<T>` providing zero-reflection `IDataReader` streaming for bulk data loading via `Oracle.ManagedDataAccess.Client.OracleBulkCopy` and transactional array binding.
- **Compile-Time Interpolated SQL Handler:**
  - Added `SqlInterpolatedStringHandler` (`src/EricksonLopez.SqlBuilder/SqlInterpolatedStringHandler.cs`), `Sql.Raw(SqlInterpolatedStringHandler)`, and `RawQuery(SqlInterpolatedStringHandler)` for allocation-lean parameterized raw SQL construction.
- **Provider Capability Querying & PostgreSQL `OUTER APPLY`:**
  - Implemented `SupportsCapability(ProviderCapability)` across dialect compilers and `OuterApply` subquery join rendering in `PostgreSqlVisitor`.
- **Deep Structural Query Fingerprinting:**
  - Expanded `SqlQueryFingerprintExtensions` to hash `RawQuery` SQL/parameter counts and nested subqueries, CTEs, `CASE`, window, cursor, and set-operation nodes recursively.

### Changed
- **MSBuild Compiler Pinning & Zero-Suppression Governance**: Pinned `LangVersion=14.0`, `AnalysisLevel=10.0-recommended`, and `global.json` SDK `10.0.100`; removed `NU1901;NU1902` warning exclusions and all prohibited `src/` `<NoWarn>` suppressions (`RS0016`, `IL2026`, `IL3050`, `CA1822`); aligned `SqlBuilderDiagnostics.ActivitySource` and `Meter` versions to `3.0.0`.
- **Async Continuation Hygiene**: Added missing `.ConfigureAwait(false)` continuations in `DapperExtensions.QueryStreamAsync`, `RunBulkAsync`, and `PostgreSqlDapperExtensions.BulkCopyAsync`, and enforced `DbTransaction` validation on `QueryStreamAsync`.
- **RS0026 Overload Splits & Source Generator Diagnostics**: Split optional `= null` / `= false` / `= 0` parameters into explicit 1-arg and 2-arg overloads on `DbConcurrencyException`, `SelectQuery<T>`, `DeleteQuery<T>`, `UpdateQuery<T>`, and `QueryAssert.VerifySql`, and emitted XML documentation comments and global-namespace support in `SqlEntityGenerator`, `FilterGenerator`, and `MultiMapDescriptorGenerator`.
- **Workflow, Architecture Test & Runtime Modernization**: Hardened GitHub Actions (`permissions: contents: read`, pure `.NET 10.0.x` LTS pipeline, `EricksonLopez.snk` cleanup, `/warnaserror`), replaced abandoned `NetArchTest.Rules` with deterministic BCL `System.Reflection` assertions, exploited `.NET 10` `GetAlternateLookup<ReadOnlySpan<char>>()` span lookups in `ParameterManager`, `SqlNamingHelper`, and MySQL bulk strategies, and standardized test method names to Roy Osherove `Method_Scenario_Result`.

### Removed
- **Zero-Type Tombstone Files**: Deleted orphaned tombstone files `src/EricksonLopez.SqlBuilder/PagedList.cs` and `src/EricksonLopez.SqlBuilder.Abstractions/Error.cs` to enforce the `Count == 1` top-level type per `.cs` file invariant.
- **Exhausted Roadmaps**: Removed obsolete planning roadmaps (`docs/roadmap.md`, `docs/aot-roadmap.md`, `docs/performance-roadmap.md`, `docs/testing-roadmap.md`).

### Fixed
- **Compound `OR` Precedence in Concurrency & Keyset Queries (`REM-01`):**
  - Enclosed user `WHERE` clauses in outer parentheses when combined with `ConcurrencyTokenNodes` or `CompositeCursorNodes` across all SQL compilers.
- **Backward Keyset Cursor Pagination & Enum Keys:**
  - Inverted `ORDER BY` direction for backward cursor seeks and reversed materialized pages in `SqlBuilderPaginationExtensions`, while adding `Guid`, `DateOnly`, `TimeOnly`, `TimeSpan`, `DateTimeOffset`, and `Enum` key conversion support.
- **MySQL/SQL Server/PostgreSQL Bulk & Unnest Correctness:**
  - Capped `MySqlBulkMergeStrategy` batch sizes against MySQL's `65535` parameter limit, excluded `Computed`/`GeneratedAlways` columns in `MySqlBulkMergeStrategy`, preserved `KeepIdentity` on SQL Server/PostgreSQL staging copies with `try`/`finally` cleanup, and inferred `Nullable<T>` element types in `PostgreSqlDapperExtensions.BulkInsertUnnestAsync`.
- **Roslyn Analyzer & CodeFix Accuracy:**
  - Fixed brace escaping in `UnsafeStringConcatenationCodeFix` and member-access detection in `MergeQueryAnalyzer`.

### Security
- **Cross-Dialect SQL Identifier & JSON Path Hardening:**
  - Enforced strict ASCII `[A-Za-z_][A-Za-z0-9_]*` validation in `SqlNamingHelper.ValidateIdentifier`, `ParameterManager.AddNamed`, `PostgreSqlExtensions`, `MySqlExtensions`, `MariaDbExtensions`, `PostgreSqlCompiler.CopyNode.Format`, and `WindowBuilder`.
- **Staging Table & Identifier Escaping:**
  - Bounded and sanitized temporary staging table names (`BuildSafeStagingTableName`) and doubled closing delimiters in `SqlBulkMergeStrategy`, `NpgsqlBulkMergeStrategy`, `MySqlBulkMergeStrategy`, and `OracleBulkCopyStrategy`.
- **Compile-Time Raw SQL Concatenation Blocking (`ESQL002`):**
  - Extended `UnsafeStringConcatenationAnalyzer` (`DiagnosticSeverity.Error`) to reject `+` string concatenation inside `new RawQuery(...)`, `RawHaving`, `RawJoin`, and `RawOrderBy`.

## [2.0.0] - 2026-09-24

### Breaking Changes
- **BC-001: PostgreSQL Dapper Bulk Operations `CancellationToken` Parameter**
  - **Component**: `EricksonLopez.SqlBuilder.PostgreSql.PostgreSqlDapperExtensions` (`src/EricksonLopez.SqlBuilder.PostgreSql/PostgreSqlDapperExtensions.cs:34`)
  - **Previous State**: `BulkCopyAsync<T>` methods only accepted connection and entities without cancellation tokens.
  - **Current State**: Added `CancellationToken cancellationToken = default` to public extension methods in `PostgreSqlDapperExtensions` (`BulkCopyAsync<T>`, `BulkInsertUnnestAsync<T>`).
  - **Impact**: Binary breaking change (ABI). Assemblies compiled against `1.0.0` calling these methods fail with `System.MissingMethodException` at runtime until recompiled.
  - **Migration**: Recompile consuming projects against `2.0.0` and pass `CancellationToken` where desired.
    ```csharp
    using System.Threading;
    using EricksonLopez.SqlBuilder.PostgreSql;

    // Before
    await connection.BulkCopyAsync(records);

    // After
    await connection.BulkCopyAsync(records, cancellationToken);
    ```

- **BC-002: `ParameterManager.AddNamed` Collision Detection & Prefix Stripping**
  - **Component**: `EricksonLopez.SqlBuilder.ParameterManager.AddNamed` (`src/EricksonLopez.SqlBuilder/ParameterManager.cs:60`)
  - **Previous State**: Silently overwrote parameter dictionary entries (last-write-wins) and treated `@p1` and `p1` as distinct keys.
  - **Current State**: Strictly validates parameter registrations: throws `System.InvalidOperationException` on duplicate names with different values, strips leading dialect prefixes (`@`, `:`, `$`), and throws `System.ArgumentException` on null/whitespace names.
  - **Impact**: Runtime breaking change for query building flows that relied on overwriting named parameters.
  - **Migration**: Ensure named parameters within a query are uniquely named, or pass identical values when reusing parameter names.
    ```csharp
    using System.Collections.Generic;
    using EricksonLopez.SqlBuilder;

    // Before (Silent overwrite allowed)
    var qBefore = new RawQuery("SELECT * FROM users WHERE id = @id", new Dictionary<string, object?> { ["id"] = 1 });

    // After (Prefix-normalized and collision-guarded)
    var qAfter = new RawQuery("SELECT * FROM users WHERE id = @id AND tenant_id = @tenantId", new Dictionary<string, object?> { ["id"] = 1, ["tenantId"] = 2 });
    ```

- **BC-003: `SqlNamingHelper` Strict Identifier Syntax & Operator Validation**
  - **Component**: `EricksonLopez.SqlBuilder.SqlNamingHelper` (`src/EricksonLopez.SqlBuilder/SqlNamingHelper.cs:91`)
  - **Previous State**: Raw identifier strings were passed unchecked into the AST.
  - **Current State**: Introduced runtime validation via `SqlNamingHelper.ValidateIdentifier` and `SqlNamingHelper.ValidateOperator` across fluent builder entrypoints, throwing `System.ArgumentException` on whitespace or forbidden characters.
  - **Impact**: Runtime breaking change for consumers passing composite SQL fragments or subquery syntax to identifier parameters.
  - **Migration**: Use typed expression overloads or raw fragment methods (e.g., `.Where(FormattableString)`) instead of passing formatted expressions to identifier methods.
    ```csharp
    using EricksonLopez.SqlBuilder;

    // Before (Raw expression passed as identifier)
    var qBefore = Sql.From<User>().Select("COUNT(*) AS total_count");

    // After (Separate typed projection or validated identifier)
    var qAfter = Sql.From<User>().Select("id").AsCount("id", "total_count");
    ```

- **BC-004: `SelectQuery<T>` and `LimitOffsetNode` Negative Limit & Offset Invariant Guards**
  - **Component**: `EricksonLopez.SqlBuilder.SelectQuery<T>.Limit`, `Offset`, `LimitOffsetNode` (`src/EricksonLopez.SqlBuilder.Abstractions/Nodes/LimitOffsetNode.cs:28`)
  - **Previous State**: Negative values were permitted and emitted directly into AST nodes.
  - **Current State**: Enforced non-negative numeric constraints on query pagination: throws `System.ArgumentOutOfRangeException` if argument is negative.
  - **Impact**: Runtime breaking change for code passing negative sentinel values (e.g., `-1` for unlimited).
  - **Migration**: Validate pagination inputs before calling `.Limit()` or `.Offset()`, or omit the clause when no limit or offset is required.
    ```csharp
    using EricksonLopez.SqlBuilder;

    // Before (Negative value allowed)
    var qBefore = Sql.From<User>().Limit(-1).Offset(-1);

    // After (Positive or zero value validated)
    var qAfter = Sql.From<User>().Limit(20).Offset(0);
    ```

- **BC-005: `DynamicSortingExtensions.OrderByDynamic<T>` Qualifier Limit & Alias Invariant**
  - **Component**: `EricksonLopez.SqlBuilder.DynamicSortingExtensions.OrderByDynamic<T>` (`src/EricksonLopez.SqlBuilder/DynamicSortingExtensions.cs:22`)
  - **Previous State**: Allowed arbitrary dot-delimited paths without qualifier count validation or alias format checking.
  - **Current State**: Enforces a maximum of two segments (`[alias.]property`) and validates table aliases, throwing `System.ArgumentException` on violations.
  - **Impact**: Runtime breaking change for queries using multi-part qualified names (e.g., `database.schema.table.column`).
  - **Migration**: Format dynamic sort strings strictly as `propertyName` or `alias.propertyName`.
    ```csharp
    using EricksonLopez.SqlBuilder;

    // Before (Multi-part qualified name)
    var qBefore = Sql.From<User>().OrderByDynamic("db.schema.users.created_at");

    // After (Single qualifier or simple property name)
    var qAfter = Sql.From<User>().OrderByDynamic("u.created_at");
    ```

- **BC-006: `SqlCompilerBase.CompileSelect` Multi-Projection AST Compilation Aggregation**
  - **Component**: `EricksonLopez.SqlBuilder.SqlCompilerBase.CompileSelect` (`src/EricksonLopez.SqlBuilder/SqlCompilerBase.cs:214`)
  - **Previous State**: Only the last `.Select()` node in the query node collection was compiled (`selectNodes[selectNodes.Count - 1]`).
  - **Current State**: All non-wildcard projection nodes are accumulated into the SQL projection list joined by commas (`SELECT a, b, c FROM ...`).
  - **Impact**: Behavioral change in generated SQL. Chained `.Select()` calls previously overwrote earlier selections; now they accumulate columns.
  - **Migration**: If replacing projections is intended, branch from a new `SelectQuery<T>` instance rather than appending `.Select()` to an existing query.
    ```csharp
    using EricksonLopez.SqlBuilder;

    // Before (Second select overwrote first)
    var qBefore = Sql.From<User>().Select("id").Select("email");

    // After (Chained selects accumulate projections; start a fresh SelectQuery<T> to replace)
    var qAfter = Sql.From<User>().Select("email");
    ```

- **BC-007: `InsertQuery<T>.Values` Exception Type Refinement**
  - **Component**: `EricksonLopez.SqlBuilder.InsertQuery<T>.Values` (`src/EricksonLopez.SqlBuilder/InsertQuery.cs:78`)
  - **Previous State**: Direct cast `(ISqlEntity)entity!` threw `System.InvalidCastException`.
  - **Current State**: Performs a safe cast (`entity as ISqlEntity`) and throws `System.InvalidOperationException` with an explicit diagnostic message if `T` does not implement `ISqlEntity`.
  - **Impact**: Runtime exception type change (`System.InvalidOperationException` instead of `System.InvalidCastException`).
  - **Migration**: Catch `System.InvalidOperationException` instead of `System.InvalidCastException`, and ensure entities are annotated with `[SqlEntity]`.
    ```csharp
    using System;
    using EricksonLopez.SqlBuilder;

    // Before (Threw InvalidCastException)
    try { Sql.Insert(nonEntity); }
    catch (InvalidCastException) { }

    // After (Throws InvalidOperationException)
    try { Sql.Insert(nonEntity); }
    catch (InvalidOperationException) { }
    ```

- **BC-008: Removal of `SelectQuery<T>.Fetch(int rows)`**
  - **Component**: `EricksonLopez.SqlBuilder.SelectQuery<T>.Limit` (`src/EricksonLopez.SqlBuilder/SelectQuery.cs:914`)
  - **Previous State**: `SelectQuery<T>.Fetch(int rows)` existed in `1.0.0` (`03fe90d`) as a synonym for `Limit(int)`.
  - **Current State**: `SelectQuery<T>.Fetch(int rows)` was removed in `2.0.0` (`a74b986`); consumers must use `SelectQuery<T>.Limit(int limit)`.
  - **Impact**: Compile-time (`CS1061`) and binary (`MissingMethodException`) breaking change for callers invoking `.Fetch(rows)`.
  - **Migration**: Replace all calls to `.Fetch(rows)` with `.Limit(rows)`.
    ```csharp
    using EricksonLopez.SqlBuilder;

    // Before (1.0.0)
    var qBefore = Sql.From<User>().Fetch(25);

    // After (2.0.0)
    var qAfter = Sql.From<User>().Limit(25);
    ```

- **BC-009: Unified Ecosystem Versioning Across All Packages**
  - **Component**: Ecosystem Versioning (`Directory.Build.props:6`)
  - **Previous State**: Package version skew existed where `EricksonLopez.SqlBuilder.Aot` and `EricksonLopez.SqlBuilder.Dapper.Aot` were published at `2.0.0` (`03fe90d`, `2026-08-28`) while the other 14 packages were published at `1.0.0`.
  - **Current State**: Removed explicit `<Version>` overrides across individual `.csproj` files so that all packages centrally inherit `<VersionPrefix>2.0.0</VersionPrefix>` (while NuGet.org retained the `2026-08-28` `2.0.0` artifacts for `.Aot` and `.Dapper.Aot`).
  - **Impact**: Eliminates version skew and package downgrade conflicts across the ecosystem.
  - **Migration**: Update all package references across consuming projects to version `2.0.0`.
    ```xml
    <!-- Before -->
    <PackageReference Include="EricksonLopez.SqlBuilder" Version="1.0.0" />
    <PackageReference Include="EricksonLopez.SqlBuilder.Aot" Version="2.0.0" />

    <!-- After -->
    <PackageReference Include="EricksonLopez.SqlBuilder" Version="2.0.0" />
    <PackageReference Include="EricksonLopez.SqlBuilder.Aot" Version="2.0.0" />
    ```

- **BC-010: `SqlValidationException` Base Type Hierarchy Change**
  - **Component**: `EricksonLopez.SqlBuilder.Abstractions.Exceptions.SqlValidationException` (`src/EricksonLopez.SqlBuilder.Abstractions/Exceptions/SqlValidationException.cs:9`)
  - **Previous State**: Inherited directly from `System.Exception`.
  - **Current State**: Inherits from `SqlBuilderException` (which in turn inherits from `System.Exception`).
  - **Impact**: Metadata and reflection type hierarchy modification.
  - **Migration**: Reflection code inspecting base types should accommodate the intermediate `SqlBuilderException` class.
    ```csharp
    using System;
    using EricksonLopez.SqlBuilder.Abstractions.Exceptions;

    // Before
    try { /* ... */ }
    catch (SqlValidationException ex) when (ex.GetType().BaseType == typeof(Exception)) { }

    // After
    try { /* ... */ }
    catch (SqlValidationException ex) when (ex is SqlBuilderException) { }
    ```

### Added
- **Core Domain Exceptions Hierarchy (`EricksonLopez.SqlBuilder.Abstractions.Exceptions`):**
  - Added base domain exception `SqlBuilderException`.
  - Added `SqlSafetyException` thrown for unsafe or destructive query operations (e.g., unconstrained mutations).
  - Added `SqlSyntaxException` thrown for AST construction or dialect compatibility violations.
- **Explicit Table Name SELECT Queries:**
  - Added `Sql.From<T>(string tableName)` overload allowing explicit table name specification without overriding entity metadata.
- **Bulk Operation Entity Source Introspection:**
  - Added `IEntitySource<out T>` interface to `EricksonLopez.SqlBuilder.Abstractions` allowing providers to inspect underlying entity collections.
- **Showcase & Samples:**
  - Added `Level11_ComprehensiveApiCoverage` sample covering full ecosystem API surface, CTE hierarchies, and cross-dialect execution patterns.
- **Adversarial & Concurrency Security Test Suite:**
  - Added stress tests (`ConcurrencyStressTests`) verifying thread safety of query compilation under high thread contention.
  - Added adversarial security tests (`SqlInjectionRedTeamTests`, `QueryBuilderValidationTests`, `AdversarialSecurityAuditTests`) validating parameterization invariants and input boundaries.
  - Added property-based fuzzing tests (`PropertyBasedQueryFuzzingTests`) with FsCheck.
- **CI/CD Quality Gates:**
  - Added benchmark regression assertion script (`scripts/verify-benchmark-gate.ps1`) verifying zero-allocation hot paths and latency variance thresholds.

### Fixed
- **Keyword Escaping in Member Select Projections:**
  - `SqlCompilerVisitor` now automatically escapes reserved SQL and PostgreSQL keywords when resolving member expressions in `ExpressionSelectNode`.
- **Custom Column Mapping in Cursor Pagination:**
  - `CursorPaginationExtensions` now queries `SqlEntityCache<T>.PropertyMap` to honor `[Column("...")]` custom column mapping attributes instead of always using raw snake_case names.

## [1.0.0] - 2026-08-28

### Added
- Core Engine & Abstractions (`EricksonLopez.SqlBuilder` & `EricksonLopez.SqlBuilder.Abstractions`), plus initial `2.0.0` release of `EricksonLopez.SqlBuilder.Aot` and `EricksonLopez.SqlBuilder.Dapper.Aot` (`03fe90d`).
- Dialect Implementations for PostgreSQL, SQL Server, MySQL, MariaDB, SQLite, and Oracle.
- Dapper integration and NativeAOT execution engine.
- Source generators and dedicated pagination ecosystem.
- Roslyn safety analyzers suite (`ESQL001` through `ESQL026`).

[Unreleased]: https://github.com/ericksonlopezf/dotnet-sql-builder/compare/v3.0.0...HEAD
[3.0.0]: https://github.com/ericksonlopezf/dotnet-sql-builder/compare/v2.0.0...v3.0.0
[2.0.0]: https://github.com/ericksonlopezf/dotnet-sql-builder/compare/v1.0.0...v2.0.0
[1.0.0]: https://github.com/ericksonlopezf/dotnet-sql-builder/releases/tag/v1.0.0
