# Performance Benchmarks

EricksonLopez.SqlBuilder is designed for high-performance SQL generation with a focus on minimal allocations and Native AOT compatibility.

> [!NOTE]
> **Measured BenchmarkDotNet Evidence**: The measurements below come directly from [`BenchmarkDotNet.Artifacts/results/EricksonLopez.SqlBuilder.Benchmarks.SelectBenchmarks-report-github.md`](../BenchmarkDotNet.Artifacts/results/EricksonLopez.SqlBuilder.Benchmarks.SelectBenchmarks-report-github.md) (.NET 10.0.11, BenchmarkDotNet v0.14.0) and the CI regression gate baseline [`benchmarks/results/baseline.json`](../benchmarks/results/baseline.json) (.NET 10.0 Release, generated `2026-12-13`). Actual numbers vary by hardware, OS, and runtime version.

## Measured BenchmarkDotNet Results

### SelectBenchmarks Report (`.NET 10.0.11`, `BenchmarkDotNet v0.14.0`)

| Method | Mean | Error | StdDev | Gen0 | Allocated |
|---|---:|---:|---:|---:|---:|
| `SqlBuilder_SimpleSelect` | **544.0 ns** | 28.80 ns | 1.58 ns | 0.0381 | 1.92 KB |
| `SqlBuilder_ComplexSelect` | **1,305.3 ns** | 4,479.81 ns | 245.55 ns | 0.0687 | 3.65 KB |
| `SqlBuilder_GroupBy` | **1,567.2 ns** | 14,110.14 ns | 773.42 ns | 0.0458 | 2.42 KB |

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

