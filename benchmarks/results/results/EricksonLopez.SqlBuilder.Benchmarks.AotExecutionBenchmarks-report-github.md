```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.56GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.405
  [Host]    : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3
  .NET 10.0 : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3

Job=.NET 10.0  Runtime=.NET 10.0  Toolchain=net10.0  

```
| Method                               | Mean          | Error      | StdDev     | Ratio    | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------------- |--------------:|-----------:|-----------:|---------:|--------:|-------:|----------:|------------:|
| Baseline_RawString                   |     0.2730 ns |  0.0190 ns |  0.0178 ns |     1.00 |    0.09 |      - |         - |          NA |
| SqlBuilder_AotSelect_Compile         | 1,812.2832 ns | 15.2518 ns | 14.2665 ns | 6,664.46 |  405.00 | 0.1373 |    2512 B |          NA |
| SourceGen_GetColumnNames             |     7.2773 ns |  0.0916 ns |  0.0812 ns |    26.76 |    1.64 | 0.0038 |      64 B |          NA |
| SourceGen_GetValues                  |    26.5579 ns |  0.1930 ns |  0.1711 ns |    97.66 |    5.92 | 0.0081 |     136 B |          NA |
| RawQuery_FormattableString_Compile   |   396.4105 ns |  1.6311 ns |  1.2734 ns | 1,457.75 |   88.05 | 0.0792 |    1328 B |          NA |
| AotPath_RenderInsert                 | 1,113.7492 ns |  6.9875 ns |  5.4554 ns | 4,095.68 |  247.81 | 0.1450 |    2456 B |          NA |
| AotPath_RenderUpdate                 | 2,194.3836 ns | 40.1875 ns | 37.5914 ns | 8,069.59 |  504.64 | 0.2136 |    3728 B |          NA |
| ZeroAlloc_ColumnSelection_Stackalloc |     4.0058 ns |  0.0390 ns |  0.0365 ns |    14.73 |    0.90 |      - |         - |          NA |
| ZeroAlloc_EscapeIdentifier_Span      |    24.6964 ns |  0.1202 ns |  0.1066 ns |    90.82 |    5.49 |      - |         - |          NA |
