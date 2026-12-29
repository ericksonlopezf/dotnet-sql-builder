# Architecture Decision Records — Index

> This directory contains all Architecture Decision Records (ADRs) for EricksonLopez.SqlBuilder.
> ADRs document **why** decisions were made, including decisions to **NOT** implement certain features.
> Every significant architectural decision requires an ADR before implementation begins.

## Status Legend

| Icon | Meaning |
|------|---------|
| ✅ Accepted | Decision is in effect; implementation complete or active governance invariant |
| ❌ Rejected | Evaluated and intentionally discarded |
| 🔄 Superseded | Replaced by a newer ADR |

---

## Core Architecture

| ADR | Title | Status | Version |
|-----|-------|--------|---------|
| [ADR-001](./adr-001-stryker-source-generator-exclusion.md) | Stryker exclusion of Source Generator | ✅ Accepted | v1.0 |
| [ADR-006](./adr-006-source-generator-strategy.md) | Source Generator strategy (IIncrementalGenerator) | ✅ Accepted | v1.0 |
| [ADR-013](./adr-013-aot-guarantees.md) | AOT guarantees and NativeAOT scope | ✅ Accepted | v1.0 |
| [ADR-014](./adr-014-zero-allocation-benchmark-proof.md) | Zero-allocation claims require benchmark proof | ✅ Accepted | v1.0 |
| [ADR-017](./adr-017-immutable-ast-record-semantics.md) | Immutable AST via C# record semantics | ✅ Accepted | v1.0 |
| [ADR-024](./adr-024-no-automatic-query-caching.md) | No automatic query caching | ✅ Accepted | v1.0 |
| [ADR-041](./adr-041-test-naming-osherove-ide1006.md) | Osherove test naming pattern and IDE1006 suppression | ✅ Accepted | v1.3 |
| [ADR-044](./adr-044-contractual-result-pattern-dependency.md) | Contractual `Result<T>` pattern dependency in Abstractions | ✅ Accepted | v1.0 / v2.0 |
| [ADR-051](./adr-051-native-aot-trimming-boundaries.md) | Native AOT trimming boundaries and dynamic expression path | ✅ Accepted | v1.0 |

---

## Dialect & Package Architecture

| ADR | Title | Status | Version |
|-----|-------|--------|---------|
| [ADR-009](./adr-009-dialect-isolation-separate-packages.md) | Dialect isolation in separate packages | ✅ Accepted | v1.0 |
| [ADR-023](./adr-023-no-di-logging-core-dependencies.md) | No DI or logging as Core dependencies | ✅ Accepted | v1.0 |
| [ADR-028](./adr-028-oracle-pagination-strategy.md) | Oracle pagination strategy (FETCH FIRST / ROWNUM) | ✅ Accepted | v1.2 |
| [ADR-029](./adr-029-nulls-ordering-emulation.md) | NULLS FIRST / LAST emulation across dialects | ✅ Accepted | v1.2 |
| [ADR-030](./adr-030-packaging-independence-and-cpm.md) | Package independence and CPM governance | ✅ Accepted | v1.2 |

---

## Integration Packages

| ADR | Title | Status | Version |
|-----|-------|--------|---------|
| [ADR-002](./adr-002-dapper-integration-optional.md) | Dapper integration is optional | ✅ Accepted | v1.0 |
| [ADR-003](./adr-003-polly-not-core-dependency.md) | Polly is never a Core dependency | ✅ Accepted | v1.0 |
| [ADR-004](./adr-004-unitofwork-outside-core.md) | UnitOfWork outside Core (separate package; see `EricksonLopez.Transaction`) | ✅ Accepted | v1.0 |
| [ADR-005](./adr-005-multi-mapping-beyond-7-entities.md) | Multi-mapping (2–7 entities + `MultiMapDescriptorGenerator`) | ✅ Accepted | v1.0 |
| [ADR-015](./adr-015-resilience-integration-architecture.md) | Resilience integration architecture (external Polly v8 / `EricksonLopez.Transaction.Resilience`) | ✅ Accepted | v1.0 |
| [ADR-016](./adr-016-transaction-retry-semantics.md) | Transaction + retry semantic correctness | ✅ Accepted | v1.0 |
| [ADR-052](./adr-052-testing-package-mutation-boundary.md) | Testing package mutation boundary and test harness architecture | ✅ Accepted | v1.0 / v2.0 |

---

## SQL Features

| ADR | Title | Status | Version |
|-----|-------|--------|---------|
| [ADR-010](./adr-010-bulk-api-architecture.md) | Bulk insert API (IBulkStrategy plugin model) | ✅ Accepted | v1.0 |
| [ADR-011](./adr-011-raw-sql-escape-hatch-policy.md) | Raw SQL escape hatch policy | ✅ Accepted | v1.0 |
| [ADR-012](./adr-012-pagination-strategy.md) | Pagination strategy (Offset + Window + Keyset + Composite Cursor) | ✅ Accepted | v1.0 |
| [ADR-020](./adr-020-recursive-cte-support.md) | Recursive CTE support | ✅ Accepted | v1.0 |
| [ADR-021](./adr-021-returning-output-clause-design.md) | RETURNING / OUTPUT clause design | ✅ Accepted | v1.0 |
| [ADR-022](./adr-022-concurrency-token-update.md) | Concurrency token in UPDATE (optimistic locking) | ✅ Accepted | v1.0 |
| [ADR-018](./adr-018-window-function-expression-support.md) | Window function typed expressions (extended by ADR-035) | ✅ Accepted | v1.0 |
| [ADR-019](./adr-019-cross-apply-lateral-join-deferred.md) | CROSS APPLY / LATERAL JOIN (extended by ADR-036) | ✅ Accepted | v1.0 |
| [ADR-031](./adr-031-set-operations-all-modifiers.md) | Set operations ALL modifiers (INTERSECT ALL, EXCEPT ALL) | ✅ Accepted | v1.3 |
| [ADR-032](./adr-032-null-safe-equality-predicates.md) | Null-safe equality predicates (IS DISTINCT FROM) | ✅ Accepted | v1.3 |
| [ADR-033](./adr-033-projection-sentinels-nullif-coalesce.md) | Projection sentinels (NULLIF and multi-arg COALESCE) | ✅ Accepted | v1.3 |
| [ADR-034](./adr-034-analytical-grouping-sets-rollup-cube.md) | Analytical grouping sets, rollup, and cube | ✅ Accepted | v1.3 |
| [ADR-035](./adr-035-window-function-filter-clause.md) | Window function FILTER (WHERE ...) clause | ✅ Accepted | v1.3 |
| [ADR-036](./adr-036-lateral-join-outer-reference-resolution.md) | Typed LATERAL JOIN with Sql.Outer<T> reference resolution | ✅ Accepted | v1.3 |
| [ADR-037](./adr-037-cte-materialization-hints.md) | CTE Materialization hints (MATERIALIZED / NOT MATERIALIZED) | ✅ Accepted | v1.3 |
| [ADR-038](./adr-038-opentelemetry-semantic-conventions.md) | OpenTelemetry database semantic conventions per dialect | ✅ Accepted | v1.3 |
| [ADR-039](./adr-039-aot-sql-renderer-abstract-bulk-contract.md) | AotSqlRendererBase abstract bulk contract enforcement | ✅ Accepted | v1.3 |
| [ADR-040](./adr-040-esql026-deprecated-merge-analyzer.md) | Roslyn Analyzer ESQL026 for deprecated generic MERGE | ✅ Accepted | v1.3 |
| [ADR-042](./adr-042-scalar-subquery-in-select.md) | Scalar Subquery in SELECT clause | ✅ Accepted | v2.0 |
| [ADR-043](./adr-043-dapper-aot-integration.md) | Dapper.AOT integration package strategy | ✅ Accepted | v2.0 |
| [ADR-046](./adr-046-bulk-identity-retrieval-boundary.md) | Bulk identity retrieval boundary and client-generated keys strategy | ✅ Accepted | v2.0 |
| [ADR-047](./adr-047-publicapi-versioning-release-process.md) | PublicAPI.txt versioning and formal release promotion process | ✅ Accepted | v1.0 |
| [ADR-049](./adr-049-boundary-and-coexistence-with-dapper-extensions.md) | Architectural boundary and coexistence with EricksonLopez.DapperExtensions | ✅ Accepted | v2.0 |
| [ADR-050](./adr-050-oracle-bulk-copy-deferral.md) | Native Oracle Bulk Copy Strategy Implementation | ✅ Accepted | v1.0 |

---

## Intentionally NOT Implemented (Anti-Features)

| ADR | Feature Rejected | Reason |
|-----|-----------------|--------|
| [ADR-007](./adr-007-no-change-tracking.md) | Change tracking | Requires mutable state — contradicts immutable AST |
| [ADR-007](./adr-007-no-change-tracking.md) | Navigation properties (lazy loading) | Unpredictable query generation; N+1 trap; defeats predictability |
| [ADR-007](./adr-007-no-change-tracking.md) | Identity map / first-level cache | Hidden state; thread safety; non-obvious lifetime |
| [ADR-008](./adr-008-no-linq-iqueryable-provider.md) | LINQ `IQueryable<T>` provider | Impossible to guarantee AOT safety and predictable SQL translation |
| [ADR-024](./adr-024-no-automatic-query-caching.md) | Automatic query caching | Hidden state; cache invalidation; memory leak risk |
| [ADR-023](./adr-023-no-di-logging-core-dependencies.md) | Built-in DI container integration | Unnecessary coupling; forces framework on all users |
| [ADR-003](./adr-003-polly-not-core-dependency.md) | Polly as Core dependency | Optional concern; forces resilience on users who don't need it |
| [ADR-023](./adr-023-no-di-logging-core-dependencies.md) | ILogger in Core | Forces logging framework; users should choose their stack |
| [ADR-025](./adr-025-no-generic-merge-abstraction.md) | Generic cross-dialect MERGE abstraction | SQL Server MERGE has correctness/concurrency bugs; abstraction would hide them |
| [ADR-026](./adr-026-no-specification-pattern-in-core.md) | Specification pattern in Core | App-layer pattern; adapter package may be added separately |
| [ADR-027](./adr-027-no-repository-pattern.md) | Repository pattern implementation | App-layer architecture; users build repositories on top of SqlBuilder |
| [ADR-045](./adr-045-rejection-of-braces-column-expansion.md) | Braces column expansion shorthand `{col1, col2}` | Zero functional gain; violates AOT-first and type safety principles |
| [REJECT-006](./adr-reject-006-reflection-based-sql-dialect-inference.md) | Runtime reflection for SQL dialect inference | Violates Native AOT trimming guarantees; runtime performance overhead |

---

## Roslyn Analyzer Decisions

| Rule | Feature | Status |
|------|---------|--------|
| ESQL001 | DELETE without WHERE → Error (`Usage`, CodeFix) | ✅ Implemented |
| ESQL002 | Raw SQL string concatenation → Error (`Security`, CodeFix) | ✅ Implemented |
| ESQL003 | UPDATE without WHERE → Error (`Usage`, CodeFix) | ✅ Implemented |
| ESQL004 | Query performance concern → Warning (`Performance`) | ✅ Implemented |
| ESQL005 | Dapper compiler misconfiguration (`Info`) / Non-partial `[SqlEntity]` (`Error`) | ✅ Implemented |
| ESQL006 | Missing ON condition in JOIN → Warning (`Correctness`) | ✅ Implemented |
| ESQL007 | Potential missing index hint → Warning (`Performance`) | ✅ Implemented |
| ESQL008 | Large OFFSET value → Warning (`Performance`) | ✅ Implemented |
| ESQL009 | LIKE without wildcards → Warning (`Performance`) | ✅ Implemented |
| ESQL010 | LIKE leading wildcard → Warning (`Performance`) | ✅ Implemented |
| ESQL011 | `Sql.Raw(string)` unsafe overload → Warning (`Security`, no CodeFix) | ✅ Implemented |
| ESQL012 | Retry pipeline inside transaction → Warning (`Usage`) | ✅ Implemented |
| ESQL020 | Dialect-specific API + incompatible compiler → Warning (`Correctness`) | ✅ Implemented |
| ESQL021 | `[SqlEntity]` without Source Generator → Warning (`Usage`) | ✅ Implemented |
| ESQL022 | Type mapping registration issue → Info (`Usage`) | ✅ Implemented |
| ESQL023 | Synchronous SQL call on UI thread → Warning (`Performance`) | ✅ Implemented |
| ESQL024 | Cartesian product (missing join condition) → Warning (`Correctness`) | ✅ Implemented |
| ESQL025 | SqlKata API detected → Info (`Migration`, CodeFix) | ✅ Implemented |
| ESQL026 | Deprecated generic `Sql.Merge<T>()` detected → Error (`Design`) | ✅ Implemented |
| ELSB004 | Dynamic SQL identifier without allowlist → Warning (`Security`) | ✅ Implemented |
| ELSB006 | Batch size exceeds provider parameter limit → Warning (`Performance`) | ✅ Implemented |
| SQL0003 | `SELECT *` usage → Warning (`Performance`, CodeFix, legacy prefix) | ✅ Implemented |
| SQL0004 | Redundant WHERE condition → Info (`Maintainability`, legacy prefix) | ✅ Implemented |
| SQL0009 | Missing column reference → Warning (`Usage`, legacy prefix) | ✅ Implemented |

---

## Governance & Lifecycle ADRs

| ADR | Title | Status | Version |
|-----|-------|--------|---------|
| [ADR-048](./adr-048-api-deprecation-removal-policy.md) | API Deprecation vs Removal lifecycle policy | ✅ Accepted | v2.0 |
