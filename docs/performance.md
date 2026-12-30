# Performance Benchmarks

EricksonLopez.SqlBuilder is designed for high-performance SQL generation with a focus on minimal allocations and Native AOT compatibility.

> [!NOTE]
> **Measured BenchmarkDotNet Evidence**: The measurements below come from the `7` reports under [`benchmarks/results/results/`](../benchmarks/results/results) (BenchmarkDotNet v0.15.8, .NET 10.0.16, AMD EPYC 7763 64-Core, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)) and the CI regression gate baseline [`benchmarks/results/baseline.json`](../benchmarks/results/baseline.json). Actual numbers vary by hardware, OS, and runtime version.

## Measured BenchmarkDotNet Results

### SelectBenchmarks Report (`.NET 10.0.16`, `BenchmarkDotNet v0.15.8`)

| Method | Mean | Error | StdDev | Gen0 | Allocated |
|---|---:|---:|---:|---:|---:|
| `SqlBuilder_SimpleSelect` | **1.273 μs** | 0.0253 μs | 0.0443 μs | 0.1144 | 1.93 KB |
| `SqlBuilder_ComplexSelect` | **2.643 μs** | 0.0528 μs | 0.1235 μs | 0.2174 | 3.55 KB |
| `SqlBuilder_GroupBy` | **1.807 μs** | 0.0361 μs | 0.0956 μs | 0.1488 | 2.43 KB |

### BulkOperationBenchmarks Highlight (`BatchSize = 10 / 100 / 1000`)

| Method | BatchSize=10 | BatchSize=100 | BatchSize=1000 |
|---|---:|---:|---:|
| `SqlBuilder_BulkInsert` | `6.183 μs / 12.86 KB` | `55.411 μs / 118.38 KB` | **`NA`** (`Benchmarks with issues`) |
| `SqlBuilder_BulkUpdate` | `3.822 μs / 5.67 KB` | `13.513 μs / 26.68 KB` | `109.048 μs / 263.43 KB` |
| `SqlBuilder_BulkDelete` | `2.711 μs / 4.45 KB` | `12.237 μs / 25.45 KB` | `110.380 μs / 262.11 KB` |

### AotExecutionBenchmarks & Expression Visitor Highlights (`.NET 10.0.16`, `BenchmarkDotNet v0.15.8`)

| Method | Mean Latency | Allocated Memory | Suite |
|---|---:|---:|---|
| `ZeroAlloc_ColumnSelection_Stackalloc` | **4.0058 ns** | **0 B** | `AotExecutionBenchmarks` |
| `ZeroAlloc_EscapeIdentifier_Span` | **24.6964 ns** | **0 B** | `AotExecutionBenchmarks` |
| `SourceGen_GetColumnNames` | **7.2773 ns** | 64 B | `AotExecutionBenchmarks` |
| `SourceGen_GetValues` | **26.5579 ns** | 136 B | `AotExecutionBenchmarks` |
| `RawQuery_FormattableString_Compile` | **396.4105 ns** | 1,328 B | `AotExecutionBenchmarks` |
| `Expression_AstVisitor_Evaluation` | **12.4610 ns** | 32 B | `SqlExpressionVisitorBenchmarks` |
| `Expression_Compile_Cold` (Comparison) | **94,933.0708 ns** | 5,338 B | `SqlExpressionVisitorBenchmarks` |

### CI Regression Gate Baselines (`benchmarks/results/baseline.json`)

| Method | Mean Latency | Allocated Memory | Zero-Alloc Gate |
|---|---:|---:|:---:|
| `ZeroAlloc_ColumnSelection_Stackalloc` | **5.82 ns** | **0 B** | ✅ Required |
| `ZeroAlloc_EscapeIdentifier_Span` | **28.06 ns** | **0 B** | ✅ Required |
| `SourceGen_GetColumnNames` | **9.38 ns** | 64 B | — |
| `SourceGen_GetValues` | **26.87 ns** | 136 B | — |
| `RawQuery_FormattableString_Compile` | **502.96 ns** | 1,392 B | — |
| `SqlBuilder_SimpleSelect` | **1,675.75 ns** | 1,976 B | — |
| `SqlBuilder_ComplexSelect` | **3,348.85 ns** | 3,632 B | — |
| `Expression_AstVisitor_Evaluation` | **8.76 ns** | 32 B | — |
| `Expression_Compile_Cold` (Comparison) | **133,844.91 ns** | 5,335 B | — |

## Running Benchmarks

The `EricksonLopez.SqlBuilder.Benchmarks` project uses [BenchmarkDotNet](https://benchmarkdotnet.org/).

```bash
# Run from the repository root — Release configuration required
dotnet run \
  --project benchmarks/EricksonLopez.SqlBuilder.Benchmarks/EricksonLopez.SqlBuilder.Benchmarks.csproj \
  --configuration Release \
  -- --job short --exporters json markdown
```

Benchmark results are uploaded as workflow artifacts when the `benchmarks` job runs in CI (on `main` push or manual dispatch via `workflow_dispatch` with `run_benchmarks=true`).

## Design Goals

The core query compiler is designed to achieve:

- **Zero allocations** on repeated identical query paths (enabled by immutable AST reuse and `ImmutableArray` nodes)
- **Compile-time entity metadata** via Source Generators — no `System.Reflection` at runtime
- **AOT safety** — no `Emit`, no `DynamicMethod`, no dynamic proxy

These goals are validated by the benchmark suite and enforced by [ADR-014](decisions/adr-014-zero-allocation-benchmark-proof.md), which requires benchmark proof before any zero-allocation claim is published.

## Key Performance Factors

| Factor | Mechanism |
|--------|-----------|
| Zero reflection | `[SqlEntity]` entities use compile-time generated metadata (`IStaticEntityMetadata<T>`) |
| Immutable AST | Query nodes (`SelectQuery<T>`, `WhereNode`, etc.) are immutable records — safe to cache and reuse |
| `ImmutableArray` | Core AST uses `System.Collections.Immutable.ImmutableArray<T>` for structural sharing |
| AOT execution | `AotQueryExecutor` bypasses Dapper entirely — fully reflection-free hot path |

See [ADR-013](decisions/adr-013-aot-guarantees.md) for the full specification of AOT guarantees and [ADR-014](decisions/adr-014-zero-allocation-benchmark-proof.md) for the policy on zero-allocation claims.

