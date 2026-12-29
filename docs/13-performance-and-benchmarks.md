# 13. Performance and Benchmarks

EricksonLopez.SqlBuilder maintains a dedicated [BenchmarkDotNet](https://benchmarkdotnet.org/) suite in `benchmarks/EricksonLopez.SqlBuilder.Benchmarks` with automated zero-allocation and latency regression checks (`benchmark-regression-gate.yml`).

## Measured Results (`v0.15.8`, `.NET 10.0.16`, AMD EPYC 7763)

The 7 benchmark reports stored in [`benchmarks/results/results/`](../benchmarks/results/results) measure compilation, expression traversal, pagination, CRUD, bulk serialization, and Native AOT paths directly:

| Benchmark | Suite | Mean | Allocated | Source |
|---|---|---:|---:|---|
| `ZeroAlloc_ColumnSelection_Stackalloc` | `AotExecutionBenchmarks` | **4.01 ns** | **0 B** | [`AotExecutionBenchmarks`](../benchmarks/results/results/EricksonLopez.SqlBuilder.Benchmarks.AotExecutionBenchmarks-report-github.md) |
| `ZeroAlloc_EscapeIdentifier_Span` | `AotExecutionBenchmarks` | **24.70 ns** | **0 B** | [`AotExecutionBenchmarks`](../benchmarks/results/results/EricksonLopez.SqlBuilder.Benchmarks.AotExecutionBenchmarks-report-github.md) |
| `SourceGen_GetColumnNames` | `AotExecutionBenchmarks` | **7.28 ns** | 64 B | [`AotExecutionBenchmarks`](../benchmarks/results/results/EricksonLopez.SqlBuilder.Benchmarks.AotExecutionBenchmarks-report-github.md) |
| `Expression_AstVisitor_Evaluation` | `SqlExpressionVisitorBenchmarks` | **12.46 ns** | 32 B | [`SqlExpressionVisitorBenchmarks`](../benchmarks/results/results/EricksonLopez.SqlBuilder.Benchmarks.SqlExpressionVisitorBenchmarks-report-github.md) |
| `Expression_Compile_Cold` | `SqlExpressionVisitorBenchmarks` | **94,933.07 ns** | 5,338 B | [`SqlExpressionVisitorBenchmarks`](../benchmarks/results/results/EricksonLopez.SqlBuilder.Benchmarks.SqlExpressionVisitorBenchmarks-report-github.md) |
| `SqlBuilder_SimpleSelect` | `SelectBenchmarks` | **1,273.00 ns** | 1,976 B | [`SelectBenchmarks`](../benchmarks/results/results/EricksonLopez.SqlBuilder.Benchmarks.SelectBenchmarks-report-github.md) |
| `SqlBuilder_ComplexSelect` | `SelectBenchmarks` | **2,643.00 ns** | 3,635 B | [`SelectBenchmarks`](../benchmarks/results/results/EricksonLopez.SqlBuilder.Benchmarks.SelectBenchmarks-report-github.md) |
| `SqlBuilder_BulkInsert [BatchSize=1000]` | `BulkOperationBenchmarks` | **`NA`** | **`NA`** | [`BulkOperationBenchmarks`](../benchmarks/results/results/EricksonLopez.SqlBuilder.Benchmarks.BulkOperationBenchmarks-report-github.md) (`Benchmarks with issues`) |

> [!NOTE]
> See [`docs/performance.md`](performance.md) for the complete 7-suite summary and `benchmarks/results/baseline.json` regression gate thresholds.

## Running the Benchmarks

To run the benchmark suite on your own hardware (requires .NET 10 SDK):

```bash
dotnet run --project benchmarks/EricksonLopez.SqlBuilder.Benchmarks/EricksonLopez.SqlBuilder.Benchmarks.csproj -c Release -- --job short --exporters json markdown
```

> [!WARNING]
> Never run the BenchmarkDotNet suite in `Debug` configuration or with attached debuggers, as JIT optimizations are disabled and measurements will be skewed.
