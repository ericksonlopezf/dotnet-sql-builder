```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.56GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.405
  [Host]    : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3
  .NET 10.0 : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3

Job=.NET 10.0  Runtime=.NET 10.0  Toolchain=net10.0  

```
| Method            | Mean     | Error     | StdDev    | Gen0   | Allocated |
|------------------ |---------:|----------:|----------:|-------:|----------:|
| SqlBuilder_Insert | 1.109 μs | 0.0061 μs | 0.0057 μs | 0.1450 |    2.4 KB |
| SqlBuilder_Update | 4.253 μs | 0.0256 μs | 0.0200 μs | 0.3357 |   5.55 KB |
| SqlBuilder_Delete | 1.554 μs | 0.0104 μs | 0.0092 μs | 0.1373 |   2.32 KB |
