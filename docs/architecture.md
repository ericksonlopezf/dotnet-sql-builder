# Architecture & Functional Map — EricksonLopez.SqlBuilder

> **Architectural Layer**: Infrastructure / Data Access (`Tier L3`)
> **Target Frameworks**: `.NET 10.0 LTS` (`net10.0`) & `.NET Standard 2.0` (`netstandard2.0` for Roslyn Analyzers & Source Generators)
> **Core Invariants**: Absolute AST Immutability, Zero-Reflection Native AOT, Strict Dialect Isolation, Compile-Time Safety Diagnostics, Result Pattern Integration.

---

## 1. Architectural Mission & Objectives

`EricksonLopez.SqlBuilder` bridges the gap between heavy, high-allocation Object-Relational Mappers (ORMs) and fragile, error-prone raw SQL strings.

### Core Architectural Invariants
1. **Absolute AST Immutability**: All query structures (`SelectQuery<T>`, `InsertQuery<T>`, `UpdateQuery<T>`, `DeleteQuery<T>`) are implemented as immutable C# records holding `ImmutableArray<ISqlNode>`. Query instances can be shared across threads and reused as base templates without race conditions or side effects.
2. **Zero-Reflection Native AOT Guarantees**: Entity metadata (`IStaticEntityMetadata<T>`), column maps, and `IDataReader` parsers are generated at compile time via Roslyn Source Generators (`[SqlEntity]`). Runtime execution via `AotQueryExecutor`, `AotConnectionExtensions`, and `AotDapperExtensions` is free of `System.Reflection.Emit` or `DynamicMethod`.
3. **Strict Dialect Isolation**: Core query composition is engine-agnostic. Concrete dialect differences (identifier quoting, pagination, upsert semantics, parameter prefixes, `UNNEST` / bulk strategies) are isolated inside standalone compiler packages (`ISqlCompiler` and `AotSqlRendererBase`).
4. **Compile-Time Safety Enforcement**: Built-in Roslyn Diagnostic Analyzers (`ESQL001`–`ESQL026`, `ELSB004`, `ELSB006`, `SQL0003`–`SQL0009`) detect unsafe patterns (unbounded `DELETE`/`UPDATE`, `Sql.Raw(string)` overloads, dynamic identifiers, missing `[Indexed]` columns) during IDE editing and CI builds.

---

## 2. Functional Map: End-to-End Flow

```mermaid
flowchart TD
    subgraph Entry["1. Entry Point"]
        EP["Sql.From&lt;T&gt;() / Sql.Insert / Sql.Update / Sql.Delete / Sql.Bulk / Sql.Raw"]
    end

    subgraph AST["2. Immutable AST & Parameterization"]
        Nodes["Immutable AST (SelectNode, ExpressionWhereNode, JoinNode, LimitOffsetNode)"]
        EXP["SqlExpressionVisitor & IParameterManager"]
        EP --> Nodes --> EXP
    end

    subgraph Dialects["3. Dialect Compilation (ISqlCompiler)"]
        COMP["ISqlCompiler"]
        PG["PostgreSqlCompiler"]
        SS["SqlServerCompiler"]
        SL["SqliteCompiler"]
        MY["MySqlCompiler / MariaDbCompiler"]
        ORA["OracleCompiler"]
        EXP --> COMP
        COMP --> PG & SS & SL & MY & ORA
    end

    subgraph Execution["4. Execution & Dispatch Layer"]
        RES["SqlResult { Sql, Parameters }"]
        PG & SS & SL & MY & ORA --> RES
        DAP["DapperExtensions"]
        AOT["AotQueryExecutor / AotDapperExtensions"]
        RES --> DAP & AOT
    end

    subgraph Storage["5. Relational Storage"]
        DB[("Relational Database")]
        DAP & AOT --> DB
    end
```

---

## 3. Standardized Architecture Diagram Suite

### 3.1 System & Package Architecture (`flowchart TD`)

```mermaid
flowchart TD
    subgraph QueryAPI["Fluent Query Construction API"]
        Sql["Static Entry Point: Sql"]
        SelectQ["SelectQuery&lt;T&gt;"]
        InsertQ["InsertQuery&lt;T&gt;"]
        UpdateQ["UpdateQuery&lt;T&gt;"]
        DeleteQ["DeleteQuery&lt;T&gt;"]
        BulkB["BulkBuilder&lt;T&gt;"]
    end

    subgraph AstEngine["Immutable AST & Visitor Engine"]
        AstNode["ISqlNode Records"]
        Visitor["SqlVisitorBase / ISqlVisitor"]
        ParamMgr["IParameterManager (@p0, :p0)"]
    end

    subgraph Compilers["Dialect Compilers (ISqlCompiler)"]
        Postgres["EricksonLopez.SqlBuilder.PostgreSql"]
        SqlServer["EricksonLopez.SqlBuilder.SqlServer"]
        Sqlite["EricksonLopez.SqlBuilder.Sqlite"]
        MySql["EricksonLopez.SqlBuilder.MySql / MariaDb"]
        Oracle["EricksonLopez.SqlBuilder.Oracle"]
    end

    subgraph ExecutionLayer["Execution, Pagination & Telemetry"]
        AotExec["EricksonLopez.SqlBuilder.Aot"]
        DapperAot["EricksonLopez.SqlBuilder.Dapper.Aot"]
        DapperExt["EricksonLopez.SqlBuilder.Dapper"]
        Pagination["EricksonLopez.SqlBuilder.Pagination"]
        OTel["EricksonLopez.SqlBuilder.OpenTelemetry"]
    end

    subgraph RoslynTooling["Compile-Time Generators & Analyzers"]
        EntityGen["SqlEntityGenerator / FilterGenerator / MultiMapDescriptorGenerator"]
        Analyzers["EricksonLopez.SqlBuilder.Analyzers"]
    end

    Sql --> SelectQ & InsertQ & UpdateQ & DeleteQ & BulkB
    SelectQ & InsertQ & UpdateQ & DeleteQ --> AstNode
    AstNode --> Visitor
    Visitor --> ParamMgr
    Visitor --> Postgres & SqlServer & Sqlite & MySql & Oracle
    Postgres & SqlServer & Sqlite & MySql & Oracle --> SqlResult["SqlResult { Sql, Parameters }"]
    SqlResult --> AotExec & DapperAot & DapperExt & Pagination & OTel
    EntityGen -.->|"Static Metadata & Parsers"| SelectQ
    Analyzers -.->|"Safety Verification"| DeleteQ & UpdateQ & SelectQ
```

### 3.2 Primary Query & Materialization Flow (`flowchart TD`)

```mermaid
flowchart TD
    A["Sql.From&lt;User&gt;().Where(u => u.IsActive).Limit(50)"] --> B["Construct Immutable SelectQuery&lt;User&gt;"]
    B --> C["Invoke query.Build(new PostgreSqlCompiler())"]
    C --> D["Traverse Nodes via ISqlVisitor"]
    D --> E["Bind Literals via IParameterManager (@p0 = true)"]
    E --> F["Emit Dialect Pagination (LIMIT 50)"]
    F --> G["Return SqlResult { Sql, Parameters }"]
    G --> H["AotQueryExecutor.QueryAsync / DapperExtensions.QueryAsync"]
    H --> I["Hydrate via Generated Parser (IDataReader -> T)"]
    I --> J["Return IReadOnlyList&lt;User&gt;"]
```

### 3.3 Runtime Component Interaction (`sequenceDiagram`)

```mermaid
sequenceDiagram
    autonumber
    participant App as "Application Service"
    participant Builder as "SelectQuery<T>"
    participant Compiler as "PostgreSqlCompiler"
    participant ParamMgr as "IParameterManager"
    participant Connection as "IDbConnection (AOT / Dapper)"
    participant Database as "PostgreSQL"

    App->>Builder: "Sql.From<Customer>().Where(c => c.IsActive)"
    Note over Builder: "Immutable AST composition (zero DB or network I/O)"
    App->>Connection: "AotQueryAsync(conn, result, Customer.GetReaderParser())"
    Builder->>Compiler: "Build(Compiler)"
    Compiler->>ParamMgr: "Add(true)"
    ParamMgr-->>Compiler: "@p0"
    Compiler-->>Builder: "SqlResult { Sql, Parameters }"
    Connection->>Database: "ExecuteReaderAsync(DbCommand)"
    Database-->>Connection: "Stream Rows"
    Connection-->>App: "IReadOnlyList<Customer>"
```

### 3.4 Structural Contracts (`classDiagram`)

```mermaid
classDiagram
    class ISqlQuery {
        <<interface>>
        +Tag : string
        +Build(ISqlCompiler compiler) SqlResult
    }

    class SelectQuery~T~ {
        +Nodes : ImmutableArray~ISqlNode~
        +Where(Expression predicate) SelectQuery~T~
        +OrderBy(Expression keySelector) SelectQuery~T~
        +Limit(int limit) SelectQuery~T~
        +Build(ISqlCompiler compiler) SqlResult
    }

    class SqlResult {
        +Sql : string
        +Parameters : IReadOnlyDictionary~string, object~
    }

    class ISqlCompiler {
        <<interface>>
        +EscapeIdentifier(string identifier) string
        +SupportsCapability(ProviderCapability capability) bool
        +CreateParameterManager() IParameterManager
        +Compile(ISqlQuery query) SqlResult
    }

    class PostgreSqlCompiler {
        +EscapeIdentifier(string identifier) string
        +SupportsCapability(ProviderCapability capability) bool
        +CreateParameterManager() IParameterManager
    }

    class IStaticEntityMetadata~TEntity~ {
        <<interface>>
        +TableName : string
        +ColumnCount : int
        +GetColumns() ReadOnlySpan~ColumnMetadata~
    }

    ISqlQuery <|.. SelectQuery~T~
    SelectQuery~T~ ..> ISqlCompiler : "compiles with"
    SelectQuery~T~ --> SqlResult : "produces"
    ISqlCompiler <|.. PostgreSqlCompiler
    SelectQuery~T~ ..> IStaticEntityMetadata~TEntity~ : "resolves columns"
```

### 3.5 Clean Architecture Layer Boundaries (`flowchart TD`)

```mermaid
flowchart TD
    subgraph Presentation["Presentation / API Host"]
        MinimalEndpoints["Minimal API Endpoints"]
    end

    subgraph Application["Application Layer"]
        QueryHandlers["CQRS Query Handlers"]
        Specs["ISqlFilter&lt;T&gt; Specifications"]
    end

    subgraph Infrastructure["Infrastructure Data Access"]
        SqlBuilderCore["EricksonLopez.SqlBuilder (Core AST)"]
        DialectCompiler["EricksonLopez.SqlBuilder.PostgreSql"]
        AotExec["EricksonLopez.SqlBuilder.Aot / Dapper"]
        DbDriver["ADO.NET IDbConnection"]
    end

    subgraph DatabaseEngine["Relational Storage"]
        PostgresInstance[("PostgreSQL Database")]
    end

    MinimalEndpoints --> QueryHandlers
    QueryHandlers --> Specs
    QueryHandlers --> SqlBuilderCore
    SqlBuilderCore --> DialectCompiler
    AotExec --> SqlBuilderCore
    AotExec --> DbDriver
    DbDriver --> PostgresInstance
```

### 3.6 Error Handling & Result Pipeline (`flowchart TD`)

```mermaid
flowchart TD
    QueryExecution["ToResultAsync / AotQueryAsync(SqlResult)"] --> TryExec{"Execute ADO.NET Command"}
    TryExec -- "Success" --> StreamRows["Stream IDataReader -> Hydrate Entities"]
    StreamRows --> ReturnSuccess["Return Result&lt;IReadOnlyList&lt;T&gt;&gt;.Success()"]

    TryExec -- "Concurrency Conflict" --> ConcurrencyHandler["Detect 0 Rows Affected with ConcurrencyToken"]
    ConcurrencyHandler --> ReturnConflict["Throw DbConcurrencyException"]

    TryExec -- "Transient Error" --> RetryGate{"Bounded Retry Budget"}
    RetryGate -- "Attempts Remaining" --> ExponentialWait["Exponential Backoff & Jitter"] --> TryExec
    RetryGate -- "Max Retries Exceeded" --> ReturnUnavailable["Return Result.Failure(Error)"]

    TryExec -- "Validation / Safety Error" --> FatalTrap["SqlSafetyException / SqlValidationException"]
    FatalTrap --> ReturnFatal["Fail Fast or Return Result.Failure(Error)"]
```

### 3.7 Optimistic Concurrency State Lifecycle (`stateDiagram-v2`)

```mermaid
stateDiagram-v2
    [*] --> Standby: "UpdateQuery with WithConcurrencyToken()"
    Standby --> Executing: "ExecuteWithConcurrencyCheckAsync()"
    Executing --> Evaluated: "RowsAffected Checked"
    Evaluated --> Committed: "RowsAffected > 0"
    Committed --> [*]: "Version Token Incremented"
    Evaluated --> ConflictDetected: "RowsAffected == 0"
    ConflictDetected --> [*]: "Throw DbConcurrencyException"
```

### 3.8 Package Dependency Graph (`flowchart LR`)

```mermaid
flowchart LR
    Core["EricksonLopez.SqlBuilder (net10.0)"]
    Abst["EricksonLopez.SqlBuilder.Abstractions (net10.0)"]
    Aot["EricksonLopez.SqlBuilder.Aot (net10.0)"]
    Dap["EricksonLopez.SqlBuilder.Dapper (net10.0)"]
    DapAot["EricksonLopez.SqlBuilder.Dapper.Aot (net10.0)"]
    Page["EricksonLopez.SqlBuilder.Pagination (net10.0)"]
    OTel["EricksonLopez.SqlBuilder.OpenTelemetry (net10.0)"]
    PG["EricksonLopez.SqlBuilder.PostgreSql (net10.0)"]
    SS["EricksonLopez.SqlBuilder.SqlServer (net10.0)"]
    MY["EricksonLopez.SqlBuilder.MySql (net10.0)"]
    MA["EricksonLopez.SqlBuilder.MariaDb (net10.0)"]
    ORA["EricksonLopez.SqlBuilder.Oracle (net10.0)"]
    Lite["EricksonLopez.SqlBuilder.Sqlite (net10.0)"]
    Test["EricksonLopez.SqlBuilder.Testing (net10.0)"]
    SourceGen["EricksonLopez.SqlBuilder.SourceGenerators (netstandard2.0)"]
    Analyzers["EricksonLopez.SqlBuilder.Analyzers (netstandard2.0)"]

    Core --> Abst
    Aot --> Core
    Dap --> Core
    DapAot --> Aot
    Page --> Core
    OTel --> Core
    PG --> Core
    SS --> Core
    MY --> Core
    MA --> MY
    ORA --> Core
    Lite --> Core
    Test --> Core
    Core -.->|"Source Generator"| SourceGen
    Core -.->|"Roslyn Analyzers"| Analyzers
```
