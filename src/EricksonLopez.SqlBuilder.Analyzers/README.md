# EricksonLopez.SqlBuilder.Analyzers

Compile-time Roslyn Diagnostic Analyzers and Code Fix providers (`ESQL001`–`ESQL026`, `ELSB004`, `ELSB006`, `SQL0003`–`SQL0009`) targeting `netstandard2.0` to enforce SQL safety, parameterization, and Native AOT correctness at build time.

> **Full Ecosystem Documentation:** [Repository README](https://github.com/ericksonlopezf/dotnet-sql-builder#readme) | [Official Docs](https://github.com/ericksonlopezf/dotnet-sql-builder/tree/main/docs) | [Web Portal](https://ericksonlopez.dev/sql-builder)

## Installation

```bash
dotnet add package EricksonLopez.SqlBuilder.Analyzers
```

Or reference directly as a build-time analyzer in your `.csproj`:

```xml
<ItemGroup>
  <PackageReference Include="EricksonLopez.SqlBuilder.Analyzers" PrivateAssets="all" />
</ItemGroup>
```

## Quick Start

```csharp
using EricksonLopez.SqlBuilder;

public sealed class Order
{
    public int Id { get; set; }
    public string Status { get; set; } = string.Empty;
}

public static class SafeQueries
{
    // ✅ Passes analyzers: DELETE includes an explicit .Where() filter
    public static DeleteQuery<Order> DeleteCancelledOrder(int orderId) =>
        Sql.Delete<Order>().Where(o => o.Id == orderId);

    // ❌ Triggers ESQL001 (Error): DELETE query without a .Where() or .WhereAll() clause
    // var unsafeDelete = Sql.Delete<Order>();

    // ❌ Triggers ESQL002 (Error): Unsafe raw string concatenation inside Sql.Raw(string)
    // var unsafeRaw = Sql.Raw("SELECT Id FROM orders WHERE status = '" + status + "'");
}
```

## Key Types & Capabilities

| Type / Extension | Responsibility | Native AOT |
|---|---|---|
| `DeleteWithoutWhereAnalyzer` (`ESQL001`, `ESQL003`) | Blocks `DELETE` and `UPDATE` builders missing `.Where()` or `.WhereAll()` (`Error`) | ✅ (Build Tool) |
| `UnsafeStringConcatenationAnalyzer` (`ESQL002`) | Rejects raw string concatenation SQL injection vectors with CodeFix (`Error`) | ✅ (Build Tool) |
| `RawStringOverloadAnalyzer` (`ESQL011`) | Flags `Sql.Raw(string)` in favor of parameterized `FormattableString` (`Warning`) | ✅ (Build Tool) |
| `RetryInsideTransactionAnalyzer` (`ESQL012`) | Detects Polly retry policies nested inside active transactions (`Warning`) | ✅ (Build Tool) |
| `MergeQueryAnalyzer` (`ESQL026`) | Prohibits deprecated `MergeQuery<T>` in favor of dialect upsert (`Error`) | ✅ (Build Tool) |
| `DynamicIdentifierAnalyzer` (`ELSB004`) / `SelectStarAnalyzer` (`SQL0003`) | Guards dynamic identifiers and `SELECT *` projections (`Warning`) | ✅ (Build Tool) |
