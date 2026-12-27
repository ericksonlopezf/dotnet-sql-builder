```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.56GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.405
  [Host]    : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3
  .NET 10.0 : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3

Job=.NET 10.0  Runtime=.NET 10.0  Toolchain=net10.0  

```
| Method                 | PageNumber | PageSize | Mean     | Error     | StdDev    | Gen0   | Allocated |
|----------------------- |----------- |--------- |---------:|----------:|----------:|-------:|----------:|
| **SqlServer_OffsetFetch**  | **1**          | **10**       | **1.226 μs** | **0.0057 μs** | **0.0051 μs** | **0.1221** |   **2.01 KB** |
| PostgreSql_LimitOffset | 1          | 10       | 1.260 μs | 0.0080 μs | 0.0075 μs | 0.1183 |   1.96 KB |
| **SqlServer_OffsetFetch**  | **1**          | **50**       | **1.192 μs** | **0.0044 μs** | **0.0037 μs** | **0.1221** |   **2.01 KB** |
| PostgreSql_LimitOffset | 1          | 50       | 1.252 μs | 0.0061 μs | 0.0051 μs | 0.1068 |   1.96 KB |
| **SqlServer_OffsetFetch**  | **1**          | **100**      | **1.187 μs** | **0.0050 μs** | **0.0045 μs** | **0.1221** |   **2.01 KB** |
| PostgreSql_LimitOffset | 1          | 100      | 1.180 μs | 0.0046 μs | 0.0038 μs | 0.1068 |   1.96 KB |
| **SqlServer_OffsetFetch**  | **10**         | **10**       | **1.252 μs** | **0.0220 μs** | **0.0184 μs** | **0.1221** |   **2.01 KB** |
| PostgreSql_LimitOffset | 10         | 10       | 1.197 μs | 0.0099 μs | 0.0083 μs | 0.1068 |   1.96 KB |
| **SqlServer_OffsetFetch**  | **10**         | **50**       | **1.204 μs** | **0.0060 μs** | **0.0050 μs** | **0.1221** |   **2.02 KB** |
| PostgreSql_LimitOffset | 10         | 50       | 1.201 μs | 0.0133 μs | 0.0118 μs | 0.1068 |   1.97 KB |
| **SqlServer_OffsetFetch**  | **10**         | **100**      | **1.184 μs** | **0.0059 μs** | **0.0049 μs** | **0.1221** |   **2.02 KB** |
| PostgreSql_LimitOffset | 10         | 100      | 1.201 μs | 0.0138 μs | 0.0107 μs | 0.1068 |   1.97 KB |
| **SqlServer_OffsetFetch**  | **100**        | **10**       | **1.197 μs** | **0.0096 μs** | **0.0085 μs** | **0.1221** |   **2.02 KB** |
| PostgreSql_LimitOffset | 100        | 10       | 1.202 μs | 0.0176 μs | 0.0147 μs | 0.1068 |   1.97 KB |
| **SqlServer_OffsetFetch**  | **100**        | **50**       | **1.255 μs** | **0.0034 μs** | **0.0028 μs** | **0.1221** |   **2.02 KB** |
| PostgreSql_LimitOffset | 100        | 50       | 1.203 μs | 0.0095 μs | 0.0084 μs | 0.1202 |   1.97 KB |
| **SqlServer_OffsetFetch**  | **100**        | **100**      | **1.210 μs** | **0.0075 μs** | **0.0059 μs** | **0.1221** |   **2.02 KB** |
| PostgreSql_LimitOffset | 100        | 100      | 1.262 μs | 0.0047 μs | 0.0039 μs | 0.1068 |   1.97 KB |
