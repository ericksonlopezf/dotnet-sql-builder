# Level 00: Conceptual & Invariant Foundation

## 1. Overview & Problem Statement
In high-throughput .NET data access layers, generating dynamic SQL queries via string concatenation, reflection-based LINQ query providers, or heavyweight micro-ORMs introduces three structural hazards:
- **Mutable Query State**: Mutating shared query objects across threads or conditional branches introduces subtle race conditions.
- **Magic Strings & SQL Injection**: Raw string concatenation breaks refactoring safety and creates SQL injection exposure.
- **Dialect Fragmentation & Reflection Overhead**: Divergent syntax across PostgreSQL, SQL Server, MySQL, MariaDB, Oracle, and SQLite often couples domain code to one driver or runtime IL emit.

`EricksonLopez.SqlBuilder` solves these problems with **Immutable AST Records**, **Compile-Time Lambda Safety**, and **Strict Dialect Isolation**.

---

## 2. AST Query Compilation Flow

```mermaid
flowchart TD
    Builder["Fluent Query Builder API (Sql.From&lt;T&gt;())"] --> AST["Immutable Query AST Records (ISqlNode)"]
    AST --> Visitor["SqlVisitorBase & IParameterManager"]
    Visitor --> Compiler["Engine-Specific ISqlCompiler"]
    Compiler --> Pg["PostgreSqlCompiler"]
    Compiler --> Ss["SqlServerCompiler"]
    Compiler --> Ora["OracleCompiler"]
    Compiler --> My["MySqlCompiler / MariaDbCompiler"]
    Compiler --> Lite["SqliteCompiler"]
    Pg & Ss & Ora & My & Lite --> Output["SqlResult { Sql, Parameters }"]
```

---

## 3. High-Level Comparison

| Capability | String Concatenation / Raw Dapper | Mutable Query Builders | EricksonLopez.SqlBuilder |
|---|---|---|---|
| **SQL Injection Safety** | Manual parameterization | Automatic parameterization | **Immutable Parameter Bindings + `SqlInterpolatedStringHandler`** |
| **AST Immutability** | No AST | Mutable query state | **Immutable C# Records (`with` semantics)** |
| **Dialect Portability** | Hardcoded SQL | Runtime dialect branching | **6 Isolated `ISqlCompiler` Implementations** |
| **Native AOT Safety** | Reflection-based mapping | Reflection-heavy | **Zero-Reflection Source Generators & AOT Executors** |

---

## Reference

**Source:** [`Levels/Level00_ConceptualFoundation.cs`](../../samples/EricksonLopez.SqlBuilder.Showcase/Levels/Level00_ConceptualFoundation.cs)
**Verified:** Compiles with `-warnaserror` and executes autonomously via `--all`.
