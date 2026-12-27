// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Linq;
using BenchmarkDotNet.Attributes;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.Annotations;
using EricksonLopez.SqlBuilder.SqlServer;

namespace EricksonLopez.SqlBuilder.Benchmarks;

[MemoryDiagnoser]
[BenchmarkCategory("AotExecution")]
public class AotExecutionBenchmarks
{
    private static readonly SqlServerCompiler Compiler = new SqlServerCompiler();
    private static readonly Customer SampleCustomer = new Customer
    {
        Id = 42,
        Name = "Acme Corp",
        Email = "contact@acme.corp",
        CreatedAt = DateTime.UtcNow,
        IsActive = true
    };

    [Benchmark(Baseline = true)]
    public string Baseline_RawString()
    {
        return "SELECT * FROM [Customer] WHERE [Id] = @p0 AND [IsActive] = @p1";
    }

    [Benchmark]
    public string SqlBuilder_AotSelect_Compile()
    {
        var query = Sql.From<Customer>()
            .Where(c => c.Id == 42 && c.IsActive == true);
        return query.Build(Compiler).Sql;
    }

    [Benchmark]
    public string[] SourceGen_GetColumnNames()
    {
        if (SampleCustomer is ISqlEntity entity)
        {
            return entity.GetColumnNames();
        }
        return Array.Empty<string>();
    }

    [Benchmark]
    public object?[] SourceGen_GetValues()
    {
        if (SampleCustomer is ISqlEntity entity)
        {
            return entity.GetValues();
        }
        return Array.Empty<object?>();
    }

    [Benchmark]
    public SqlResult RawQuery_FormattableString_Compile()
    {
        int customerId = 42;
        bool active = true;
        var query = Sql.Raw($"SELECT * FROM [Customer] WHERE [Id] = {customerId} AND [IsActive] = {active}");
        return query.Build(Compiler);
    }

    [Benchmark]
    public SqlResult AotPath_RenderInsert()
    {
        var insert = Sql.Insert(SampleCustomer);
        return insert.Build(Compiler);
    }

    [Benchmark]
    public SqlResult AotPath_RenderUpdate()
    {
        var update = Sql.Update(SampleCustomer).Where(c => c.Id == 42);
        return update.Build(Compiler);
    }

    private readonly System.Text.StringBuilder _preallocatedSb = new(64);

    [Benchmark]
    public int ZeroAlloc_ColumnSelection_Stackalloc()
    {
        Span<bool> mask = stackalloc bool[5];
        EricksonLopez.SqlBuilder.ColumnSelection.ColumnSelectionEngine<Customer>.SelectColumns(
            SampleCustomer,
            EricksonLopez.SqlBuilder.Abstractions.Metadata.SqlOperation.Insert,
            ReadOnlySpan<EricksonLopez.SqlBuilder.ColumnSelection.IColumnSelectionRule<Customer>>.Empty,
            mask);
        return (mask[0] ? 1 : 0) + (mask[1] ? 1 : 0) + (mask[2] ? 1 : 0);
    }

    [Benchmark]
    public int ZeroAlloc_EscapeIdentifier_Span()
    {
        _preallocatedSb.Clear();
        Compiler.EscapeIdentifier(_preallocatedSb, "customer_email".AsSpan());
        return _preallocatedSb.Length;
    }
}


