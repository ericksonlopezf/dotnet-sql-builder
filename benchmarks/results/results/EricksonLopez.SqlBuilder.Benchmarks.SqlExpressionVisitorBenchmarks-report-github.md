```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.56GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.405
  [Host]    : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3
  .NET 10.0 : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3

Job=.NET 10.0  Runtime=.NET 10.0  Toolchain=net10.0  

```
| Method                           | Mean           | Error       | StdDev      | Ratio   | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |---------------:|------------:|------------:|--------:|--------:|-------:|----------:|------------:|
| ManualAstInstantiation           |    109.5106 ns |   0.3926 ns |   0.3480 ns |   1.000 |    0.00 | 0.0110 |     184 B |        1.00 |
| SqlExpressionVisitor             |    465.1271 ns |   5.1378 ns |   4.2903 ns |   4.247 |    0.04 | 0.0372 |     624 B |        3.39 |
| Expression_Compile_Cold          | 94,933.0708 ns | 407.8007 ns | 361.5047 ns | 866.893 |    4.16 | 0.2441 |    5338 B |       29.01 |
| Expression_Compiled_Warm         |      0.5048 ns |   0.0103 ns |   0.0097 ns |   0.005 |    0.00 |      - |         - |        0.00 |
| Expression_AstVisitor_Evaluation |     12.4610 ns |   0.3146 ns |   0.8558 ns |   0.114 |    0.01 | 0.0019 |      32 B |        0.17 |
