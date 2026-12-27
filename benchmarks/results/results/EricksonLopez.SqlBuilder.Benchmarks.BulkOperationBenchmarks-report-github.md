```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.56GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.405
  [Host]    : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3
  .NET 10.0 : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3

Job=.NET 10.0  Runtime=.NET 10.0  Toolchain=net10.0  

```
| Method                | BatchSize | Mean       | Error     | StdDev    | Gen0    | Gen1   | Allocated |
|---------------------- |---------- |-----------:|----------:|----------:|--------:|-------:|----------:|
| **SqlBuilder_BulkInsert** | **10**        |   **6.183 μs** | **0.0334 μs** | **0.0312 μs** |  **0.7858** | **0.0153** |  **12.86 KB** |
| SqlBuilder_BulkUpdate | 10        |   3.822 μs | 0.0713 μs | 0.0667 μs |  0.3357 |      - |   5.67 KB |
| SqlBuilder_BulkDelete | 10        |   2.711 μs | 0.0269 μs | 0.0238 μs |  0.2594 |      - |   4.45 KB |
| **SqlBuilder_BulkInsert** | **100**       |  **55.411 μs** | **0.3944 μs** | **0.3496 μs** |  **7.2021** | **1.4038** | **118.38 KB** |
| SqlBuilder_BulkUpdate | 100       |  13.513 μs | 0.0896 μs | 0.0700 μs |  1.5869 | 0.0610 |  26.68 KB |
| SqlBuilder_BulkDelete | 100       |  12.237 μs | 0.1155 μs | 0.0965 μs |  1.5259 | 0.0610 |  25.45 KB |
| **SqlBuilder_BulkInsert** | **1000**      |         **NA** |        **NA** |        **NA** |      **NA** |     **NA** |        **NA** |
| SqlBuilder_BulkUpdate | 1000      | 109.048 μs | 1.6273 μs | 1.5222 μs | 16.1133 | 7.3242 | 263.43 KB |
| SqlBuilder_BulkDelete | 1000      | 110.380 μs | 1.7661 μs | 1.5656 μs | 15.6250 | 5.3711 | 262.11 KB |

Benchmarks with issues:
  BulkOperationBenchmarks.SqlBuilder_BulkInsert: .NET 10.0(Runtime=.NET 10.0, Toolchain=net10.0) [BatchSize=1000]
