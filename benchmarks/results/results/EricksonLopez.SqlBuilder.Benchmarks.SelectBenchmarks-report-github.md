```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.56GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.405
  [Host]    : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3
  .NET 10.0 : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3

Job=.NET 10.0  Runtime=.NET 10.0  Toolchain=net10.0  

```
| Method                   | Mean     | Error     | StdDev    | Gen0   | Allocated |
|------------------------- |---------:|----------:|----------:|-------:|----------:|
| SqlBuilder_SimpleSelect  | 1.273 μs | 0.0058 μs | 0.0049 μs | 0.1068 |   1.93 KB |
| SqlBuilder_ComplexSelect | 2.643 μs | 0.0118 μs | 0.0092 μs | 0.2136 |   3.55 KB |
| SqlBuilder_GroupBy       | 1.807 μs | 0.0107 μs | 0.0089 μs | 0.1373 |   2.43 KB |
