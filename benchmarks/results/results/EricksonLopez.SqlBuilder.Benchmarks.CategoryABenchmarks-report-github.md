```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.56GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.405
  [Host]    : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3
  .NET 10.0 : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3

Job=.NET 10.0  Runtime=.NET 10.0  Toolchain=net10.0  

```
| Method                                      | Mean          | Error      | StdDev     | Ratio     | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------------------------------------- |--------------:|-----------:|-----------:|----------:|--------:|-------:|----------:|------------:|
| Ast_ImmutableArray_AllocationAndEnumeration |    24.7515 ns |  0.3946 ns |  0.3295 ns |     93.48 |    1.45 | 0.0029 |      48 B |          NA |
| Ast_List_AllocationAndEnumeration           |    30.4990 ns |  0.5165 ns |  0.4832 ns |    115.19 |    2.03 | 0.0048 |      80 B |          NA |
| SqlBuilder_CaseExpression                   |   878.5370 ns |  6.0983 ns |  5.7043 ns |  3,318.11 |   35.61 | 0.1373 |    2312 B |          NA |
| Baseline_RawString_Delete                   |     0.2727 ns |  0.0103 ns |  0.0096 ns |      1.03 |    0.04 |      - |         - |          NA |
| SqlBuilder_DeleteWithWhere                  | 1,192.2104 ns | 20.9995 ns | 19.6430 ns |  4,502.81 |   81.84 | 0.1144 |    1992 B |          NA |
| Baseline_RawString_Insert                   |     0.2874 ns |  0.0199 ns |  0.0186 ns |      1.09 |    0.07 |      - |         - |          NA |
| SqlBuilder_InsertSingleEntity               | 1,103.5401 ns | 14.1649 ns | 13.2498 ns |  4,167.92 |   60.52 | 0.1488 |    2504 B |          NA |
| SqlBuilder_KeysetPagination_SingleKey       | 2,530.2139 ns | 24.0077 ns | 20.0475 ns |  9,556.26 |  110.61 | 0.1984 |    3376 B |          NA |
| SqlBuilder_CompositeCursorPagination        | 2,369.5848 ns | 46.7713 ns | 39.0561 ns |  8,949.59 |  162.07 | 0.2136 |    3656 B |          NA |
| SqlBuilder_RawQuery                         |   259.6621 ns |  3.0670 ns |  2.8688 ns |    980.71 |   13.52 | 0.0625 |    1048 B |          NA |
| Baseline_RawString_SimpleSelect             |     0.2648 ns |  0.0029 ns |  0.0024 ns |      1.00 |    0.01 |      - |         - |          NA |
| Baseline_RawString_ComplexSelect            |     0.2926 ns |  0.0220 ns |  0.0206 ns |      1.11 |    0.08 |      - |         - |          NA |
| SqlBuilder_SimpleSelect                     | 1,295.9774 ns | 15.3267 ns | 14.3366 ns |  4,894.73 |   67.55 | 0.1068 |    1976 B |          NA |
| SqlBuilder_ComplexSelect                    | 2,619.0352 ns | 18.0402 ns | 14.0846 ns |  9,891.73 |  100.10 | 0.2136 |    3632 B |          NA |
| SqlBuilder_SelectWithPagination             | 2,655.7286 ns | 24.0023 ns | 21.2774 ns | 10,030.31 |  116.79 | 0.1831 |    3520 B |          NA |
| SqlBuilder_SelectWithGroupBy                | 1,817.7532 ns |  9.3135 ns |  7.7772 ns |  6,865.40 |   66.09 | 0.1373 |    2488 B |          NA |
| SqlBuilder_SelectWithCte                    | 2,127.4447 ns |  8.6415 ns |  6.7467 ns |  8,035.06 |   74.08 | 0.1831 |    3288 B |          NA |
| Baseline_RawString_Update                   |     0.2710 ns |  0.0101 ns |  0.0094 ns |      1.02 |    0.04 |      - |         - |          NA |
| SqlBuilder_UpdateWithWhere                  | 2,034.0554 ns |  8.4739 ns |  6.6158 ns |  7,682.34 |   71.03 | 0.1831 |    3208 B |          NA |
