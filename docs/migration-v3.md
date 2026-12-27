# Migration Guide: `EricksonLopez.SqlBuilder` v2.0.0 to v3.0.0

All 16 packages in the `EricksonLopez.SqlBuilder` family advance in lockstep to **3.0.0**. This major release hardens SQL identifier and JSON path validation across dialects, fixes compound `OR` precedence hazards in concurrency and keyset queries, annotates dynamic AST/UNNEST overloads for Native AOT trimming safety, expands `ESQL002` string concatenation blocking, drops `net8.0`/`net9.0` multi-targeting in favor of `.NET 10 LTS`, and converges upstream dependencies on `EricksonLopez.Result` `4.0.0`, `EricksonLopez.SharedKernel` `5.0.0`, and `EricksonLopez.Pagination` `3.0.0`.

---

## Summary of Breaking Changes

| ID | Package / Symbol | Nature | Required Consumer Action |
|---|---|---|---|
| `BC-011` | `EricksonLopez.SqlBuilder.PostgreSql.PostgreSqlExtensions` | Runtime guard | Pass valid SQL identifiers to all 14 PostgreSQL extension methods |
| `BC-012` | `Window`, `WindowBuilder<TEntity>` | Runtime guard | Pass positive integers (`>= 1`) to `Ntile`/`NthValue` and valid identifiers to `WindowBuilder` |
| `BC-013` | `SqlCompilerBase`, `SqlCompilerVisitor`, dialect compilers | Behavioral SQL change | Update snapshot tests expecting unparenthesized `OR` predicates |
| `BC-014` | `PostgreSqlCompiler` (`CopyNode.Format`) | Runtime guard | Pass only `"text"`, `"csv"`, or `"binary"` in `CopyNode.Format` |
| `BC-015` | `BulkInsertOperation<T>` | Binary & source breaking | Program against `IBulkOperation<T>` returned by `Sql.Bulk<T>(entities).Insert()` |
| `BC-016` | `AotConnectionExtensions` (`ISqlQuery` overloads) | Compile-time (`IL2026`/`IL3050`) | Pre-compile queries into `SqlResult` and pass `T.GetReaderParser()` for Native AOT |
| `BC-017` | `ExcludeGeneratedRule<TEntity>` | Behavioral SQL change | Remove manual `.Except(...)` workarounds for `ColumnFlags.Identity` columns |
| `BC-018` | `CrudTestsBase<TFixture>.Fixture` (`SqlBuilder.Testing`) | Binary breaking | Recompile derived test fixtures against `protected TFixture Fixture { get; }` |
| `BC-019` | `QueryTestingExtensions.ShouldGenerate` (`SqlBuilder.Testing`) | Behavioral exception change | Catch or assert `Xunit.Sdk.XunitException` instead of `System.Exception` |
| `BC-020` | Ecosystem dependencies | Transitive major bump | Align `EricksonLopez.Result` (`4.0.0`), `EricksonLopez.SharedKernel` (`5.0.0`), `EricksonLopez.Pagination` (`3.0.0`) |
| `BC-021` | `EricksonLopez.SqlBuilder.Dapper` (`DapperPaginationExtensions`) | Binary & source (`CP0001`, `CP0002`) | Deduplicate `PagedList<T>`/`CountedPagedList<T>` via `EricksonLopez.Pagination`, remove `QueryPagedRawAsync`/`QueryPagedMultipleAsync`, recompile for `CancellationToken` |
| `BC-022` | `EricksonLopez.SqlBuilder.Pagination` (`SqlBuilderPaginationExtensions`) | Binary (`CP0002`) | Use `EricksonLopez.Pagination.Abstractions.ICursorEncoder?` in `ApplyCursor` / `ToCursorPagedList` |
| `BC-023` | `EricksonLopez.SqlBuilder.PostgreSql` | Binary & source (`CP0001`, `CP0002`) | Migrate `BulkParameters`/`TransactionExtensions`/raw `BulkInsertAsync`/`BulkUpsertAsync` to `NpgsqlCopyStrategy`/`NpgsqlBulkMergeStrategy`/`BulkCopyAsync`/`BulkInsertUnnestAsync` |
| `BC-024` | `Analyzers`, `SourceGenerators` | NuGet layout (`PKV006`) | Roslyn assemblies moved from `lib/netstandard2.0/` to `analyzers/dotnet/cs/` (`Roslyn 5.9.0`) |
| `BC-025` | All 14 runtime/adapter/test packages | Target framework modernization | Pure `net10.0` LTS floor (`net8.0` and `net9.0` removed; `netstandard2.0` kept on `Analyzers` & `SourceGenerators`) |
| `BC-026` | `MySqlExtensions`, `MariaDbExtensions` | Runtime guard | Pass valid identifiers, unqualified aliases, `$.path` JSON paths, non-empty columns, and valid page offsets |
| `BC-027` | `PostgreSqlDapperExtensions.BulkInsertUnnestAsync<T>` | Compile-time (`IL2026`/`IL3050`) | Migrate Native AOT callers to `NpgsqlCopyStrategy.BulkInsertAsync<T>` |
| `BC-028` | `UnsafeStringConcatenationAnalyzer` (`ESQL002`) | Compile-time error (`ESQL002`) | Replace `+` concatenation in `RawHaving`, `RawJoin`, `RawOrderBy`, and `new RawQuery(...)` with interpolation |
| `BC-029` | `SqlCompilerBase.CompileDelete`, `OracleCompiler.CompileUpdate` | Runtime breaking | Replace `Using`/`Join` on `DeleteQuery<T>` and Oracle `UpdateQuery<T>` with `WhereIn`/`WhereExists` subqueries |
| `BC-030` | `UpdateQuery<T>.Set(T)`, `DiffUpdateExtensions.ApplyDiffUpdate<T>` | Behavioral SQL & guard | Update snapshots expecting PK in `SET`; pass non-whitespace table names to `Update(string)` |
| `BC-031` | `SqlNamingHelper`, `ParameterManager`, dialect parameter caps | Runtime & security guard | Use ASCII `[A-Za-z_][A-Za-z0-9_]*` identifiers/parameters and stay below dialect parameter limits (`65535` / `32766`) |
| `BC-032` | `SqlBuilderConnectionContext` (`SqlBuilder.Dapper`) | Runtime guard | Initialize context via `connection.Sql()` rather than `default(SqlBuilderConnectionContext)` |
| `BC-033` | `CursorPaginationExtensions.Seek<T>` | Runtime guard | Pass non-null `lastValue` and `limit >= 1` |
| `BC-034` | `NpgsqlBulkMergeStrategy`, `SqlBulkMergeStrategy` | Runtime exception change | Annotate entities used in `BulkMergeAsync<T>` with `[Key]` (`PrimaryKey`) |

---

## Detailed Upgrade Instructions

### `BC-011`: Strict Identifier Validation in `PostgreSqlExtensions`

All 14 methods in `EricksonLopez.SqlBuilder.PostgreSql.PostgreSqlExtensions` validate column, alias, composite type, and enum type names with `SqlNamingHelper.ValidateIdentifier` and throw `ArgumentException` on invalid SQL identifiers.

```csharp
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.PostgreSql;

// Before (v2.0.0)
var qBefore = Sql.From<User>().WhereILike("user-name; DROP TABLE users;", "pattern%");

// After (v3.0.0)
var qAfter = Sql.From<User>().WhereILike("user_name", "pattern%");
```

### `BC-012`: Precondition and Identifier Guards in `Window` and `WindowBuilder`

`Window.Ntile(buckets)` and `Window.NthValue(column, n)` throw `ArgumentOutOfRangeException` when passed `<= 0`. `WindowBuilder<TEntity>` throws `ArgumentException` on invalid identifiers.

```csharp
using EricksonLopez.SqlBuilder;

// Before (v2.0.0)
var wBefore = Window.Ntile<Employee>(0).As("quartile");

// After (v3.0.0)
var wAfter = Window.Ntile<Employee>(4).As("quartile");
```

### `BC-013`: Compound `OR` Parentheses Wrapping in `WHERE` Clauses

When combining user `OrWhere` predicates with `WithConcurrencyToken` or composite cursor pagination nodes, `SqlCompilerBase` and dialect compilers wrap user predicates in outer parentheses (`WHERE ((A) OR (B)) AND ...`), and `SqlCompilerVisitor` wraps top-level `OR` raw predicates in `(...)` to prevent `AND`-over-`OR` operator precedence bypasses.

### `BC-014`: `CopyNode.Format` Identifier Validation

`PostgreSqlCompiler` validates `CopyNode.Format` with `SqlNamingHelper.ValidateIdentifier`, throwing `ArgumentException` on multi-token strings.

```csharp
using EricksonLopez.SqlBuilder.PostgreSql;

// Before (v2.0.0)
var nodeBefore = new CopyNode("users", ["id", "email"], "STDIN", "CSV HEADER DELIMITER ';'");

// After (v3.0.0)
var nodeAfter = new CopyNode("users", ["id", "email"], "STDIN", "csv");
```

### `BC-015`: `BulkInsertOperation<T>` Made Internal

`BulkInsertOperation<T>` is now `internal sealed`. Consume the public `IBulkOperation<T>` interface returned by `Sql.Bulk<T>(entities).Insert()`.

```csharp
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Builders.Bulk.Operations;

// Before (v2.0.0)
BulkInsertOperation<Order> opBefore = (BulkInsertOperation<Order>)Sql.Bulk<Order>(orders).Insert();

// After (v3.0.0)
IBulkOperation<Order> opAfter = Sql.Bulk<Order>(orders).Insert();
```

### `BC-016`: Native AOT Diagnostics on `AotConnectionExtensions` `ISqlQuery` Overloads

All 8 `ISqlQuery`-accepting overloads on `AotConnectionExtensions` are annotated with `[RequiresDynamicCode]` and `[RequiresUnreferencedCode]`. In trimmed or Native AOT builds, pass pre-compiled `SqlResult` instances alongside source-generated `T.GetReaderParser()` delegates:

```csharp
using System.Threading;
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.Aot;
using EricksonLopez.SqlBuilder.SqlServer;

// Before (v2.0.0 - emits IL2026/IL3050 in v3.0.0)
var selectQuery = Sql.From<User>().Where(u => u.IsActive);
var usersBefore = await connection.AotQueryAsync<User>(selectQuery, new SqlServerCompiler());

// After (v3.0.0 - zero trim/AOT warnings)
var raw = new RawQuery($"SELECT [id], [name] FROM [users] WHERE [is_active] = {true}");
var compiled = new SqlResult(raw.RawSql, raw.Parameters!);
var usersAfter = await connection.AotQueryAsync(compiled, User.GetReaderParser(), cancellationToken: CancellationToken.None);
```

### `BC-017`: `ExcludeGeneratedRule<TEntity>` Excludes `ColumnFlags.Identity`

`ExcludeGeneratedRule<TEntity>` now excludes `ColumnFlags.Identity` alongside `ColumnFlags.GeneratedAlways` and `ColumnFlags.Computed`.

### `BC-018` & `BC-019`: `EricksonLopez.SqlBuilder.Testing` Encapsulation & Exception Contract

1. **`CrudTestsBase<TFixture>.Fixture`**: Converted from a `protected readonly` field to `protected TFixture Fixture { get; }` (`CA1051`). Recompile subclasses referencing `Fixture`.
2. **`QueryTestingExtensions.ShouldGenerate`**: Now throws `Xunit.Sdk.XunitException` instead of bare `System.Exception` (`CA2201`).

```csharp
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Testing;
using Xunit;
using Xunit.Sdk;

// Before (v2.0.0)
Assert.Throws<System.Exception>(() => query.ShouldGenerate(compiler, "WRONG SQL"));

// After (v3.0.0)
Assert.Throws<XunitException>(() => query.ShouldGenerate(compiler, "WRONG SQL"));
```

### `BC-020`: Upstream Dependency Alignment

Update your `Directory.Packages.props` or project references to match the Wave 2 lockstep versions:

- `EricksonLopez.Result`: `4.0.0` (22 breaking changes)
- `EricksonLopez.SharedKernel`: `5.0.0`
- `EricksonLopez.Pagination`: `3.0.0` (17 breaking changes)
- `EricksonLopez.Pagination.Abstractions`: `3.0.0`
- `Microsoft.Extensions.Logging.Abstractions`: `10.0.16`

### `BC-021`: `EricksonLopez.SqlBuilder.Dapper` Pagination Deduplication & `DapperPaginationExtensions` (`CP0001`, `CP0002`)

In `2.0.0`, `EricksonLopez.SqlBuilder.Dapper` embedded duplicate `EricksonLopez.Pagination.PagedList<T>` and `CountedPagedList<T>` types and exposed `QueryPagedRawAsync<T>`, `QueryPagedMultipleAsync<T>`, and `QueryPagedAsync<T>` without `CancellationToken`.

In `3.0.0`:
- `PagedList<T>` and `CountedPagedList<T>` come exclusively from `EricksonLopez.Pagination` `3.0.0`.
- `QueryPagedRawAsync<T>` and `QueryPagedMultipleAsync<T>` are removed.
- `QueryPagedAsync<T>` adds `CancellationToken cancellationToken = default`.

### `BC-022`: `ICursorEncoder` Relocated in `EricksonLopez.SqlBuilder.Pagination` (`CP0002`)

`SqlBuilderPaginationExtensions.ApplyCursor<T, TKey>` and `ToCursorPagedList<T, TKey>` now accept `EricksonLopez.Pagination.Abstractions.ICursorEncoder?` instead of `EricksonLopez.Pagination.ICursorEncoder?`. Add `using EricksonLopez.Pagination.Abstractions;` and recompile.

### `BC-023`: `EricksonLopez.SqlBuilder.PostgreSql` Legacy Bulk Helpers Removed (`CP0001`, `CP0002`)

Removed `BulkParameters`, `BulkParameters<T>`, `TransactionExtensions`, and the raw `NpgsqlParameter[]` `PostgreSqlDapperExtensions.BulkInsertAsync` / `BulkUpsertAsync` overloads present in `2.0.0`. Migrate to `NpgsqlCopyStrategy`, `NpgsqlBulkMergeStrategy`, `BulkCopyAsync<T>`, or `BulkInsertUnnestAsync<T>`.

### `BC-024`: Roslyn Packaging Layout Fix for `Analyzers` & `SourceGenerators` (`PKV006`)

`EricksonLopez.SqlBuilder.Analyzers` and `EricksonLopez.SqlBuilder.SourceGenerators` now pack under `analyzers/dotnet/cs/` (`IncludeBuildOutput=false`) against `Microsoft.CodeAnalysis.CSharp` `5.9.0` instead of `lib/netstandard2.0/`.

### `BC-025`: Pure `.NET 10 LTS` (`net10.0`) Runtime Floor

All 14 runtime, dialect, execution adapter, and testing packages drop `net8.0` and `net9.0` multi-targeting and exclusively target `net10.0` (`.NET 10 LTS`). `EricksonLopez.SqlBuilder.Analyzers` and `EricksonLopez.SqlBuilder.SourceGenerators` continue targeting `netstandard2.0` for universal IDE and MSBuild compiler host compatibility.

### `BC-026`: `MySqlExtensions` and `MariaDbExtensions` Identifier & JSON Path Validation

All JSON, full-text, and pagination extension methods in `MySqlExtensions` and `MariaDbExtensions` enforce valid SQL identifiers, unqualified aliases (`SelectJsonArrayAgg`, `SelectJsonObjectAgg`, `OrderByFullText`), valid `$.path` JSON paths, non-empty column lists, and `Int32.MaxValue` offset overflow bounds.

### `BC-027`: `BulkInsertUnnestAsync<T>` Native AOT Diagnostics

`PostgreSqlDapperExtensions.BulkInsertUnnestAsync<T>` now carries `[RequiresDynamicCode]` and `[RequiresUnreferencedCode]`. Migrate Native AOT workloads to `NpgsqlCopyStrategy.BulkInsertAsync<T>`.

### `BC-028`: `ESQL002` Expanded to `RawHaving`, `RawJoin`, `RawOrderBy`, and `new RawQuery(...)`

`UnsafeStringConcatenationAnalyzer` (`DiagnosticSeverity.Error`) flags `+` string concatenation across `RawHaving`, `RawJoin`, `RawOrderBy`, and `new RawQuery(...)` in addition to `Raw`, `RawSelect`, and `RawWhere`. Use interpolated `FormattableString` / `SqlInterpolatedStringHandler` parameters instead.

### `BC-029`: Multi-Table `DELETE` and Oracle `UPDATE` `NotSupportedException`

`SqlCompilerBase.CompileDelete` and `OracleCompiler.CompileUpdate` throw `NotSupportedException` when `FromNode` or `JoinNodes` are attached. Rewrite using `WhereIn` or `WhereExists` subqueries.

### `BC-030` – `BC-034`: Update PK Exclusion, ASCII Grammar, Context & BulkMerge Guards

- **`BC-030`**: `UpdateQuery<T>.Set(entity)` and `DiffUpdateExtensions.ApplyDiffUpdate` automatically exclude the resolved primary key (`Id`/`id`) from `SET` when multiple columns exist, and `Update(string)` rejects whitespace overrides (`ArgumentException`).
- **`BC-031`**: `SqlNamingHelper.ValidateIdentifier` and `ParameterManager.AddNamed` enforce ASCII `[A-Za-z_][A-Za-z0-9_]*` segments, and dialect compilers enforce parameter caps (`65535` / `32766`).
- **`BC-032`**: `SqlBuilderConnectionContext` throws `InvalidOperationException` when `Insert`, `Update`, or `Delete` is invoked on `default(SqlBuilderConnectionContext)`.
- **`BC-033`**: `CursorPaginationExtensions.Seek` throws `ArgumentNullException` on `null` `lastValue` and `ArgumentOutOfRangeException` on `limit < 1`.
- **`BC-034`**: `NpgsqlBulkMergeStrategy` and `SqlBulkMergeStrategy` throw `InvalidOperationException` before SQL execution when `T` defines no `ColumnFlags.PrimaryKey` column.
