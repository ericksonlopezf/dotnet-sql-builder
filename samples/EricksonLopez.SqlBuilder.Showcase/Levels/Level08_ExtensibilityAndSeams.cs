// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Dapper;
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.Abstractions.Metadata;
using EricksonLopez.SqlBuilder.Abstractions.Nodes;
using EricksonLopez.SqlBuilder.Annotations;
using EricksonLopez.SqlBuilder.ColumnSelection;
using EricksonLopez.SqlBuilder.Dapper;
using EricksonLopez.SqlBuilder.Filters;
using EricksonLopez.SqlBuilder.Showcase.Support;
using EricksonLopez.SqlBuilder.Sqlite;
using Microsoft.Data.Sqlite;

namespace EricksonLopez.SqlBuilder.Showcase.Levels;

#pragma warning disable CS8765
public sealed class TagSetTypeHandler : SqlMapper.TypeHandler<TagSet>, ITypeHandler
{
    public override TagSet Parse(object value)
    {
        if (value is TagSet tc)
        {
            return tc;
        }

        string? json = value?.ToString();
        return string.IsNullOrEmpty(json)
            ? new TagSet()
            : JsonSerializer.Deserialize(json, ShowcaseJsonContext.Default.TagSet) ?? new TagSet();
    }

    public override void SetValue(IDbDataParameter parameter, TagSet value)
    {
        parameter.Value = value is null
            ? DBNull.Value
            : JsonSerializer.Serialize(value, ShowcaseJsonContext.Default.TagSet);
        parameter.DbType = DbType.String;
    }

    void ITypeHandler.SetValue(IDbDataParameter parameter, object? value)
    {
        if (value is TagSet tc)
        {
            SetValue(parameter, tc);
        }
        else if (value is not null)
        {
            parameter.Value = value.ToString();
            parameter.DbType = DbType.String;
        }
        else
        {
            parameter.Value = DBNull.Value;
        }
    }

    object? ITypeHandler.Parse(Type destinationType, object? value)
    {
        if (value is TagSet tc)
        {
            return JsonSerializer.Serialize(tc, ShowcaseJsonContext.Default.TagSet);
        }

        return Parse(value!);
    }
}
#pragma warning restore CS8765

public sealed class LoggingParameterManager : IParameterManager
{
    private readonly IParameterManager _inner;
    private readonly List<string> _log = new();

    public LoggingParameterManager(ISqlCompiler compiler)
    {
        _inner = compiler.CreateParameterManager();
    }

    public string Add(object? value)
    {
        string name = _inner.Add(value);
        _log.Add($"Unnamed -> {name}={value}");
        return name;
    }

    public string AddNamed(string name, object? value)
    {
        string paramName = _inner.AddNamed(name, value);
        _log.Add($"Named -> {paramName}={value}");
        return paramName;
    }

    public IReadOnlyDictionary<string, object?> GetParameters() => _inner.GetParameters();
    public IReadOnlyList<string> GetLog() => _log.AsReadOnly();
}

[SqlEntity("inventory_products")]
public partial class CustomInventoryProduct
{
    [DatabaseGenerated]
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public TagSet Tags { get; set; } = new();
}

public sealed class PriceAboveFilter : ISqlFilter<CustomInventoryProduct>
{
    private readonly decimal _minPrice;
    public PriceAboveFilter(decimal minPrice) => _minPrice = minPrice;

    public SelectQuery<CustomInventoryProduct> Apply(SelectQuery<CustomInventoryProduct> query)
        => query.Where(p => p.Price >= _minPrice);
}

public sealed class ActiveNameFilter : ISqlFilter<CustomInventoryProduct>
{
    public SelectQuery<CustomInventoryProduct> Apply(SelectQuery<CustomInventoryProduct> query)
        => query.Where(p => p.Name != string.Empty);
}

public sealed class AuditingSqlVisitor : SqlVisitorBase
{
    public int NodeCount { get; private set; }

    public override void Visit(FromNode node)
    {
        NodeCount++;
        base.Visit(node);
    }

    public override void Visit(ExpressionWhereNode node)
    {
        NodeCount++;
        base.Visit(node);
    }
}

public sealed class DeterministicQueryFingerprinter : IQueryFingerprinter
{
    private readonly StringBuilder _sb = new();
    public void Contribute(string? value) => _sb.Append(value).Append('|');
    public void Contribute(int value) => _sb.Append(value).Append('|');
    public void Contribute(bool value) => _sb.Append(value).Append('|');
    public void Contribute(Type? type) => _sb.Append(type?.Name).Append('|');
    public string BuildSignature() => _sb.ToString();
}

public sealed class SkipColumnZeroRule<TEntity> : IColumnSelectionRule<TEntity>
    where TEntity : IStaticEntityMetadata<TEntity>
{
    public RulePhase Phase => RulePhase.Phase4Overrides;

    public void Apply(ref ColumnSelectionContext<TEntity> context)
    {
        context.Exclude(new ColumnToken(0));
        if (TEntity.ColumnCount > 1)
        {
            context.Include(new ColumnToken(1));
        }
    }
}

public sealed class NoOpCustomBulkStrategy : IBulkStrategy
{
    public bool CanHandle(IDbConnection connection) => false;

    public Task<int> BulkInsertAsync<T>(
        IDbConnection connection,
        IEnumerable<T> entities,
        IDbTransaction? transaction = null,
        CancellationToken cancellationToken = default) where T : class, new()
        => Task.FromResult(0);
}

public sealed class Level08_ExtensibilityAndSeams : ILevel
{
    public int LevelNumber => 8;
    public string Title => "Custom Extensibility & DI Seam Replacement";

    public async Task RunAsync()
    {
        Console.WriteLine("\n=== LEVEL 08: CUSTOM EXTENSIBILITY & SEAM REPLACEMENT ===");

        DapperExtensions.RegisterCompiler<SqliteConnection>(() => new SqliteCompiler());
        var tagHandler = new TagSetTypeHandler();
        DapperExtensions.RegisterTypeHandler<TagSet>(tagHandler);
        DapperExtensions.RegisterBulkStrategy(new NoOpCustomBulkStrategy());

        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        await connection.ExecuteAsync(@"
            CREATE TABLE inventory_products (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                name TEXT NOT NULL,
                price DECIMAL NOT NULL,
                tags TEXT NULL
            )");

        // 1. Custom ITypeHandler with AOT JsonSerializerContext
        var laptop = new CustomInventoryProduct
        {
            Name = "Workstation",
            Price = 1800m,
            Tags = new TagSet { Tags = ["aot", "enterprise", "sql"] }
        };
        await connection.ExecuteAsync(Sql.Insert(laptop));

        // 2. Custom ISqlFilter<T> composition
        var filtered = await connection.QueryAsync<CustomInventoryProduct>(
            Sql.From<CustomInventoryProduct>()
                .ApplyFilters(new PriceAboveFilter(1000m), new ActiveNameFilter()));
        Console.WriteLine($"[+] Custom ISqlFilter + ITypeHandler loaded {filtered.Count()} item(s).");

        // 3. Custom IParameterManager + ISqlCompiler.Compile(query, paramManager)
        ISqlCompiler compiler = new SqliteCompiler();
        var loggingParams = new LoggingParameterManager(compiler);
        SelectQuery<CustomInventoryProduct> q = Sql.From<CustomInventoryProduct>().Where(p => p.Price >= 1000m);
        SqlResult compiled = compiler.Compile(q, loggingParams);
        Console.WriteLine($"[+] Custom IParameterManager logged {loggingParams.GetLog().Count} param(s): {compiled.Sql}");
        Console.WriteLine($"[+] Escape={compiler.Escape("my table")}, EscapeIdentifier={compiler.EscapeIdentifier("user_name")}");

        // 4. Custom SqlVisitorBase + IQueryFingerprinter + IColumnSelectionRule<T>
        var visitor = new AuditingSqlVisitor();
        foreach (ISqlNode node in q.Nodes)
        {
            node.Accept(visitor);
        }

        var fingerprinter = new DeterministicQueryFingerprinter();
        new SelectNode(["id", "name"], false).ContributeToFingerprint(fingerprinter);
        new GroupByNode(["name"]).ContributeToFingerprinter(fingerprinter);

        Span<bool> mask = stackalloc bool[4];
        mask.Fill(true);
        ColumnSelectionEngine<CustomInventoryProduct>.SelectColumns(
            laptop,
            SqlOperation.Update,
            new IColumnSelectionRule<CustomInventoryProduct>[] { new SkipColumnZeroRule<CustomInventoryProduct>() },
            mask);

        Console.WriteLine($"[+] Visitor nodes={visitor.NodeCount}, Fingerprint={fingerprinter.BuildSignature()}, Column0Included={mask[0]}");
        Console.WriteLine("[OK] Level 08 completed.\n");
    }
}
