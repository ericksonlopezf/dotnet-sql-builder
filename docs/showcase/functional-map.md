# Functional Map — EricksonLopez.SqlBuilder

> **Architectural Archetype**: Archetype II — Mediation, Cross-Cutting State, Security, Resilience & Data
> **Target Frameworks**: `.NET 10.0` (`net10.0`) & `.NET Standard 2.0` (`netstandard2.0` for Roslyn Analyzers & Source Generators)
> **Source of Truth**: Derived strictly from [`api-inventory.md`](api-inventory.md) and verified in [`../../samples/EricksonLopez.SqlBuilder.Showcase/Levels/`](../../samples/EricksonLopez.SqlBuilder.Showcase/Levels/).

---

## 1. End-to-End Archetype II Transition Pipeline

`EricksonLopez.SqlBuilder` enforces deterministic SQL construction and execution across six explicit transition stages:

1. **Application Entry & Entity Metadata Resolution**
   - Callers enter via `Sql.From<T>()`, `Sql.Insert(entity)`, `Sql.BulkInsert(entities)`, `Sql.Bulk(entities)`, `Sql.Update<T>()`, `Sql.Delete<T>()`, `Sql.InsertFrom<T>(...)`, or `Sql.Raw($"...")`.
   - `[SqlEntity("table")]` triggers `SqlEntityGenerator`, `FilterGenerator`, and `MultiMapDescriptorGenerator` at compile time to emit `IStaticEntityMetadata<T>`, `IEntityMetadataProvider<T>`, `Columns`, `Parser`, and `<Entity>Filter` without runtime reflection.
2. **Pipeline Interception & Compile-Time Safety Guard**
   - Reusable `ISqlFilter<T>` specifications (`ApplyFilters`) compose domain predicates onto `SelectQuery<T>`.
   - `EricksonLopez.SqlBuilder.Analyzers` inspects call sites at compile time (`ESQL001`/`ESQL003` unbounded `DELETE`/`UPDATE`, `ESQL002`/`ESQL011`/`ELSB004` injection guards, `ESQL007` index hygiene, `ESQL020` dialect capabilities, `ESQL021` partial entity checks, `SQL0009` column existence).
3. **Immutable AST Composition & Parameterization**
   - Fluent calls (`Where`, `Join`, `LateralJoin`, `CTE`, `SelectCase`, `OrderBy`, `SeekAfter`, `WithConcurrencyToken`) append `ISqlNode` records to `ImmutableArray<ISqlNode>` via non-destructive `with` mutations.
   - Values are never concatenated into SQL strings; `SqlInterpolatedStringHandler`, `SqlExpressionVisitor`, and `IParameterManager` bind every literal into named parameters (`@p0`, `:p0`).
4. **Dialect Compilation & High-Throughput Storage Execution**
   - `ISqlCompiler` implementations (`PostgreSqlCompiler`, `SqlServerCompiler`, `MySqlCompiler`, `MariaDbCompiler`, `OracleCompiler`, `SqliteCompiler`) traverse AST nodes via `ISqlVisitor` / `SqlVisitorBase` and emit `SqlResult { Sql, Parameters }`.
   - Execution paths dispatch either reflection-free through `AotQueryExecutor` / `AotConnectionExtensions` / `AotDapperExtensions` + `AotSqlRendererBase` (including PostgreSQL `UNNEST` and dialect bulk strategies) or via `DapperExtensions`.
5. **Structured Telemetry, Contract Fingerprinting & Result Wrapping**
   - `SqlBuilderDiagnostics` (`ActivitySource`, `Meter`, `QueryExecutionCounter`, `QueryDurationHistogram`) and `SqlBuilderInstrumentation.StartQueryActivity(...)` emit OpenTelemetry spans.
   - `GetFingerprint()` and `GetContract()` derive deterministic structural hashes and table/column contracts; `ToResultAsync` and `ToPagedListAsync` wrap outcomes in `EricksonLopez.Result.Result<T>`.
6. **Deterministic Release, Concurrency Verification & Disposal**
   - Optimistic concurrency mutations (`WithConcurrencyToken` + `ExecuteWithConcurrencyCheckAsync<T>`) assert `rowsAffected > 0` or raise `DbConcurrencyException`.
   - Pooled builders (`ArrayPool<bool>`, `ObjectPool<StringBuilder>`) are deterministically returned in `finally` blocks; `IDbConnection` / `IDbTransaction` scopes dispose deterministically.

---

## 2. The 5 Formal Invariant Axes

| Invariant Axis | Formal Contract & Enforcement |
|---|---|
| **(a) Caller Preconditions** | Entities mapped with `[SqlEntity]` must be `partial` (`ESQL005`). `UpdateQuery<T>` and `DeleteQuery<T>` require at least one `Where(...)` predicate or explicit `.WhereAll()` (`ESQL001`/`ESQL003`). Dialect-specific identifiers are validated via `SqlNamingHelper.ValidateIdentifier` / `ISqlCompiler.EscapeIdentifier`. `Window.Ntile(n)` and `Window.NthValue(col, n)` require `n >= 1`. |
| **(b) Atomicity & Consistency Boundary** | AST composition is 100% pure in-memory and thread-safe (immutable records + `ImmutableArray<ISqlNode>`). Database atomicity is bounded by the caller's explicit `IDbTransaction` passed to `AotConnectionExtensions`, `AotDapperExtensions`, `DapperExtensions`, or native bulk strategies (`NpgsqlCopyStrategy`, `SqlBulkCopyStrategy`, `MySqlBatchStrategy`, `OracleBulkCopyStrategy`). |
| **(c) Failure Model** | Structural/contract violations fail fast via typed exceptions (`SqlSafetyException`, `SqlSyntaxException`, `SqlValidationException`, `DbConcurrencyException` deriving from `SqlBuilderException`, plus `ArgumentException`/`ArgumentOutOfRangeException` on invalid inputs and `NotSupportedException` for unsupported dialect renderer ops). Operational query wrappers `ToResultAsync` and `ToPagedListAsync` return `Result<T>` without using exceptions for expected control flow. |
| **(d) Temporal Semantics** | `AotQueryExecutor`, `AotConnectionExtensions`, `AotDapperExtensions`, and `BulkOptions` enforce explicit `commandTimeout` / `TimeoutSeconds` (default `30`s) and cooperative `CancellationToken` propagation across async reader/stream loops. Optimistic concurrency uses monotonic version tokens or explicit `(expectedValue, newValue)` pairs inside atomic `UPDATE ... WHERE ... AND version = @expected`. |
| **(e) Safety & Liveness Under Concurrency** | Shared base `SelectQuery<T>` templates never share mutable state across concurrent tasks; each branch produces an isolated AST snapshot. Compound `OR` predicates are parenthesized (`((A) OR (B)) AND version = @p0`) so operator precedence cannot bypass concurrency or tenant/cursor filters. Parameterization prevents SQL injection across all interpolation paths (`SqlInterpolatedStringHandler`). |

---

## 3. Per-Transition Contracts

| Stage | Input Type | Responsible Component | Observable Mutation / Effect | Output Type |
|---|---|---|---|---|
| 1. Entry & Metadata | `TEntity` / `[SqlEntity]` | `Sql`, `SqlEntityGenerator`, `EntityMetadataResolver` | Emits static column maps and reader parsers at compile time | `SelectQuery<T>` / `InsertQuery<T>` / `IUpdateSetBuilder<T>` / `IDeleteFromBuilder<T>` / `BulkBuilder<T>` |
| 2. Interception & Guard | `SelectQuery<T>`, `ISqlFilter<T>[]` | `FilterExtensions`, `SqlBuilder.Analyzers` | Appends filter AST nodes; fails build on `ESQL001`/`ESQL003` violations | Validated `SelectQuery<T>` |
| 3. AST & Parameterization | Fluent lambdas / `FormattableString` | `SqlExpressionVisitor`, `SqlInterpolatedStringHandler`, `IParameterManager` | Extracts literals into named parameter dictionary | Immutable `ISqlQuery` + `IParameterManager` |
| 4. Compilation & Storage | `ISqlQuery`, `ISqlCompiler` | Dialect `ISqlCompiler` / `AotSqlRendererBase` / `AotQueryExecutor` / `DapperExtensions` | Renders dialect SQL (`UNNEST`, `OFFSET..FETCH`, `RETURNING`), executes DB I/O | `SqlResult` / `BulkSqlResult` / `IReadOnlyList<T>` / `IAsyncEnumerable<T>` |
| 5. Telemetry & Wrapping | `ISqlQuery`, `IDbConnection` | `SqlBuilderInstrumentation`, `SqlBuilderDiagnostics`, `ConnectionSqlExtensions` | Emits `Activity` span, records `Meter` histogram, wraps into `Result<T>` | `QueryContract` / `Result<IReadOnlyList<T>>` / `Result<IPagedList<T>>` |
| 6. Release & Concurrency | `UpdateQuery<T>`, `IDbTransaction` | `DapperConcurrencyExtensions`, `ColumnSelectionEngine<T>` | Checks `rowsAffected > 0`, returns pooled arrays, disposes commands | `int` rows affected or `DbConcurrencyException` |

---

## 4. AST-Grounded Mermaid 12 Architecture Diagrams

### 4.1 Package Topology & Dependency Direction (`flowchart TD`)

```mermaid
flowchart TD
    ABST["EricksonLopez.SqlBuilder.Abstractions (net10.0)"]
    CORE["EricksonLopez.SqlBuilder (net10.0)"]
    AOT["EricksonLopez.SqlBuilder.Aot (net10.0)"]
    DAP["EricksonLopez.SqlBuilder.Dapper (net10.0)"]
    DAPAOT["EricksonLopez.SqlBuilder.Dapper.Aot (net10.0)"]
    PAG["EricksonLopez.SqlBuilder.Pagination (net10.0)"]
    OTEL["EricksonLopez.SqlBuilder.OpenTelemetry (net10.0)"]
    PG["EricksonLopez.SqlBuilder.PostgreSql (net10.0)"]
    SS["EricksonLopez.SqlBuilder.SqlServer (net10.0)"]
    MY["EricksonLopez.SqlBuilder.MySql (net10.0)"]
    MA["EricksonLopez.SqlBuilder.MariaDb (net10.0)"]
    ORA["EricksonLopez.SqlBuilder.Oracle (net10.0)"]
    LITE["EricksonLopez.SqlBuilder.Sqlite (net10.0)"]
    TEST["EricksonLopez.SqlBuilder.Testing (net10.0)"]
    SG["EricksonLopez.SqlBuilder.SourceGenerators (netstandard2.0)"]
    AN["EricksonLopez.SqlBuilder.Analyzers (netstandard2.0)"]

    CORE --> ABST
    AOT --> CORE
    AOT --> ABST
    DAP --> CORE
    DAPAOT --> AOT
    DAPAOT --> CORE
    DAPAOT --> ABST
    PAG --> CORE
    OTEL --> CORE
    PG --> CORE
    SS --> CORE
    MY --> CORE
    MA --> MY
    MA --> CORE
    ORA --> CORE
    LITE --> CORE
    TEST --> CORE
    TEST --> DAP
    SG -.->|"Compile-time metadata emission"| CORE
    AN -.->|"Compile-time safety diagnostics"| CORE
```

### 4.2 End-to-End Archetype II Pipeline (`flowchart LR`)

```mermaid
flowchart LR
    S1["1. Entry: Sql.From&lt;T&gt;() / Bulk&lt;T&gt;()"] --> S2["2. Guard: ISqlFilter&lt;T&gt; & Analyzers"]
    S2 --> S3["3. AST: Immutable ISqlNode + IParameterManager"]
    S3 --> S4["4. Compile & Execute: ISqlCompiler + AotQueryExecutor / Dapper"]
    S4 --> S5["5. Observe: SqlBuilderInstrumentation + Result&lt;T&gt;"]
    S5 --> S6["6. Release: Concurrency Check & Pool Return"]
```

### 4.3 Runtime Execution Sequence (`sequenceDiagram`)

```mermaid
sequenceDiagram
    autonumber
    participant Caller as "Application Service"
    participant Query as "SelectQuery<T>"
    participant Compiler as "ISqlCompiler"
    participant Params as "IParameterManager"
    participant Executor as "AotQueryExecutor / DapperExtensions"
    participant DB as "IDbConnection"

    Caller->>Query: "Sql.From<T>().Where(...).OrderBy(...).Limit(10)"
    Query-->>Caller: "New immutable SelectQuery<T>"
    Caller->>Compiler: "query.Build(compiler)"
    Compiler->>Params: "Add(value)"
    Params-->>Compiler: "Named placeholder (@p0)"
    Compiler-->>Caller: "SqlResult { Sql, Parameters }"
    Caller->>Executor: "AotQueryAsync(conn, result, T.GetReaderParser())"
    Executor->>DB: "ExecuteReaderAsync(IDbCommand, CancellationToken)"
    DB-->>Executor: "IDataReader stream"
    Executor-->>Caller: "IReadOnlyList<T>"
```

### 4.4 Query & Optimistic Concurrency Lifecycle (`stateDiagram-v2`)

```mermaid
stateDiagram-v2
    [*] --> Constructed: "Sql.From<T>() / Sql.Update<T>()"
    Constructed --> Composed: "Where / Join / WithConcurrencyToken"
    Composed --> Composed: "Non-destructive with-mutation"
    Composed --> Compiled: "Build(ISqlCompiler) -> SqlResult"
    Compiled --> Executing: "AotQueryExecutor / ExecuteWithConcurrencyCheckAsync"
    Executing --> Succeeded: "RowsAffected > 0 or Rows Materialized"
    Executing --> Conflict: "RowsAffected == 0 with ConcurrencyToken"
    Executing --> Failed: "Transient or Permanent DbException"
    Conflict --> [*]: "Throw DbConcurrencyException"
    Failed --> [*]: "Return Result<T>.Failure or Retry"
    Succeeded --> [*]: "Return Materialized Result"
```

### 4.5 Core Contracts Structure (`classDiagram`)

```mermaid
classDiagram
    class ISqlQuery {
        <<interface>>
        +Tag : string
        +Build(ISqlCompiler compiler) SqlResult
    }
    class IAstQuery {
        <<interface>>
        +Nodes : ImmutableArray~ISqlNode~
    }
    class SelectQuery~T~ {
        +Where(Expression predicate) SelectQuery~T~
        +OrderBy(Expression keySelector) SelectQuery~T~
        +Build(ISqlCompiler compiler) SqlResult
    }
    class ISqlCompiler {
        <<interface>>
        +Compile(ISqlQuery query) SqlResult
        +EscapeIdentifier(string identifier) string
        +SupportsCapability(ProviderCapability capability) bool
        +CreateParameterManager() IParameterManager
    }
    class ISqlRenderer {
        <<interface>>
        +RenderInsert~T~(T entity, Span~bool~ insertMask) SqlResult
        +RenderBulkInsert~T~(IEnumerable~T~ entities, List rules, int batchSize) BulkSqlResult
    }
    class SqlResult {
        +Sql : string
        +Parameters : IReadOnlyDictionary~string, object~
    }

    ISqlQuery <|-- IAstQuery
    IAstQuery <|.. SelectQuery~T~
    SelectQuery~T~ ..> ISqlCompiler : "compiles via"
    ISqlCompiler --> SqlResult : "produces"
    ISqlRenderer --> SqlResult : "renders AOT"
```

### 4.6 Failure & Recovery Decision Tree (`flowchart TD`)

```mermaid
flowchart TD
    Start["Query / Mutation Invocation"] --> CompileCheck{"Build-Time Analyzers Pass?"}
    CompileCheck -- "ESQL001/ESQL003/ESQL011" --> BuildFail["Compile Error / Warning"]
    CompileCheck -- "Pass" --> GuardCheck{"Runtime Guards & Identifier Check"}
    GuardCheck -- "Invalid identifier or empty collection" --> GuardEx["Throw ArgumentException / SqlSafetyException"]
    GuardCheck -- "Valid" --> Execute["Execute Command on IDbConnection"]
    Execute -- "Success" --> WrapResult["Return Materialized T or Result&lt;T&gt;.Success"]
    Execute -- "Concurrency Conflict (0 rows)" --> ConcEx["Throw DbConcurrencyException"]
    Execute -- "Transient DbException" --> RetryCheck{"Retry Budget Remaining?"}
    RetryCheck -- "Yes" --> Backoff["Exponential Backoff + Jitter"] --> Execute
    RetryCheck -- "No" --> ResultFail["Propagate or Return Result&lt;T&gt;.Failure"]
```
