# EricksonLopez.SqlBuilder.SourceGenerators

Roslyn Incremental Source Generators targeting `netstandard2.0` that emit zero-reflection entity metadata (`IStaticEntityMetadata<T>`), `IDataReader` parsers (`GetReaderParser()`), strongly typed filters, and multi-map descriptors at compile time for full Native AOT compatibility.

> **Full Ecosystem Documentation:** [Repository README](https://github.com/ericksonlopezf/dotnet-sql-builder#readme) | [Official Docs](https://github.com/ericksonlopezf/dotnet-sql-builder/tree/main/docs) | [Web Portal](https://ericksonlopez.dev/sql-builder)

## Installation

```bash
dotnet add package EricksonLopez.SqlBuilder.SourceGenerators
```

Configure `OutputItemType="Analyzer"` and `ReferenceOutputAssembly="false"` in your `.csproj`:

```xml
<ItemGroup>
  <PackageReference Include="EricksonLopez.SqlBuilder.SourceGenerators"
                    OutputItemType="Analyzer"
                    ReferenceOutputAssembly="false" />
</ItemGroup>
```

## Quick Start

```csharp
using System;
using EricksonLopez.SqlBuilder.Annotations;

namespace MyProject.Domain;

[SqlEntity("customers")]
public sealed partial class Customer
{
    [DatabaseGenerated]
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public bool IsActive { get; set; }
}

// The generator emits IStaticEntityMetadata<Customer>, column masks,
// and Customer.GetReaderParser() for zero-reflection Native AOT materialization.
```

## Key Types & Capabilities

| Type / Extension | Responsibility | Native AOT |
|---|---|---|
| `SqlEntityGenerator` | Emits `IStaticEntityMetadata<T>`, `GetReaderParser()`, and column masks for `[SqlEntity]` partial types | ✅ (Build Tool) |
| `FilterGenerator` | Generates strongly typed filter builders (`ISqlFilter<TEntity>`) at compile time | ✅ (Build Tool) |
| `MultiMapDescriptorGenerator` | Emits reflection-free multi-entity join materialization descriptors | ✅ (Build Tool) |
