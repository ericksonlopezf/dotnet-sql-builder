// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Data;
using System.Text.Json;
using System.Threading.Tasks;
using Dapper;
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.Annotations;
using EricksonLopez.SqlBuilder.Builders;
using EricksonLopez.SqlBuilder.Builders.Bulk;
using EricksonLopez.SqlBuilder.Builders.Insert;
using EricksonLopez.SqlBuilder.Builders.Update;
using EricksonLopez.SqlBuilder.ColumnSelection;
using EricksonLopez.SqlBuilder.ColumnSelection.Rules;
using EricksonLopez.SqlBuilder.Dapper;
using EricksonLopez.SqlBuilder.Oracle;
using EricksonLopez.SqlBuilder.Showcase.Support;
using EricksonLopez.SqlBuilder.Sqlite;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;
using AbstractionsColumnFlags = EricksonLopez.SqlBuilder.Abstractions.Metadata.ColumnFlags;

namespace EricksonLopez.SqlBuilder.Showcase.Levels;

#pragma warning disable CS8765
public sealed class ProductMetadataTypeHandler : SqlMapper.TypeHandler<ProductMetadata>, ITypeHandler
{
    public override ProductMetadata Parse(object value)
    {
        if (value is ProductMetadata metadata)
        {
            return metadata;
        }

        string? json = value?.ToString();
        return string.IsNullOrEmpty(json)
            ? new ProductMetadata()
            : JsonSerializer.Deserialize(json, ShowcaseJsonContext.Default.ProductMetadata) ?? new ProductMetadata();
    }

    public override void SetValue(IDbDataParameter parameter, ProductMetadata value)
    {
        parameter.Value = value is null
            ? DBNull.Value
            : JsonSerializer.Serialize(value, ShowcaseJsonContext.Default.ProductMetadata);
        parameter.DbType = DbType.String;
    }

    void ITypeHandler.SetValue(IDbDataParameter parameter, object? value)
    {
        SetValue(parameter, (ProductMetadata)value!);
    }

    object? ITypeHandler.Parse(Type destinationType, object? value)
    {
        if (value is ProductMetadata metadata)
        {
            return JsonSerializer.Serialize(metadata, ShowcaseJsonContext.Default.ProductMetadata);
        }
        return Parse(value!);
    }
}
#pragma warning restore CS8765

[SqlEntity("products")]
public partial class ConfiguredProduct
{
    [DatabaseGenerated]
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public ProductMetadata Meta { get; set; } = new();
}

public sealed class Level02_ConfigurationAndAotSerialization : ILevel
{
    public int LevelNumber => 2;
    public string Title => "Configuration, Builders & Native AOT Serialization";

    public async Task RunAsync()
    {
        Console.WriteLine("\n=== LEVEL 02: CONFIGURATION, BUILDERS & AOT SERIALIZATION ===");

        // 1. Diagnostics configuration
        SqlBuilderDiagnostics.LoggerFactory = NullLoggerFactory.Instance;
        SqlBuilderDiagnostics.LogParameters = true;
        SqlBuilderDiagnostics.SlowQueryThresholdMs = 50;

        // 2. Native AOT JsonSerializerContext + TypeHandler registration
        var handler = new ProductMetadataTypeHandler();
        SqlMapper.AddTypeHandler(handler);
        Sql.RegisterTypeHandler<ProductMetadata>(handler);
        DapperExtensions.RegisterCompiler<SqliteConnection>(() => new SqliteCompiler());

        // 3. BulkOptions configuration & defaults
        var defaultBulk = BulkOptions.Default;
        var customBulk = new BulkOptions
        {
            BatchSize = 250,
            TimeoutSeconds = 45,
            ReturnIdentities = true
        };
        Console.WriteLine($"[+] BulkOptions Default={defaultBulk.BatchSize}, Custom={customBulk.BatchSize}, Timeout={customBulk.TimeoutSeconds}s, ReturnId={customBulk.ReturnIdentities}");

        // 4. Oracle dialect version & parameter manager configuration
        var ora12 = new OracleCompiler(OracleDialectVersion.Oracle12cPlus);
        var ora11 = new OracleCompiler(OracleDialectVersion.Oracle11g);
        var oraParamMgr = new OracleParameterManager(":p");
        string p0 = oraParamMgr.Add("value");
        string p1 = oraParamMgr.AddNamed("custom", 42);
        Console.WriteLine($"[+] Oracle versions: {ora12.DialectVersion}, {ora11.DialectVersion}; params={p0},{p1} (count={oraParamMgr.GetParameters().Count})");

        // 5. SqlInterpolatedStringHandler direct mechanic (compile-time parameterization contract)
        var stringHandler = new SqlInterpolatedStringHandler(literalLength: 36, formattedCount: 3);
        stringHandler.AppendLiteral("SELECT * FROM products WHERE price >= ");
        stringHandler.AppendFormatted(100m);
        stringHandler.AppendLiteral(" AND name = ");
        stringHandler.AppendFormatted("Laptop", format: null);
        stringHandler.AppendLiteral(" AND id > ");
        stringHandler.AppendFormatted(0, alignment: 0);
        stringHandler.AppendLiteral(" AND id < ");
        stringHandler.AppendFormatted(1000, alignment: 0, format: null);
        RawQuery handCraftedRaw = Sql.Raw($"SELECT * FROM products WHERE price >= {100m}");
        Console.WriteLine($"[+] SqlInterpolatedStringHandler parameterized SQL: {handCraftedRaw.Build(new SqliteCompiler()).Sql}");

        // 6. InsertBuilder<T>, UpdateBuilder<T>, and ColumnSelectionRules
        var product = new ConfiguredProduct
        {
            Id = 1,
            Name = "Workstation",
            Price = 2499.99m,
            Meta = new ProductMetadata { CreatedBy = "Architect", Environment = "staging" }
        };

        var insertBuilder = new InsertBuilder<ConfiguredProduct>(product);
        insertBuilder.AddRule(new ExcludeGeneratedRule<ConfiguredProduct>());
        insertBuilder.AddRule(new IgnoreNullsRule<ConfiguredProduct>());
        insertBuilder.AddRule(new OnlyColumnsRule<ConfiguredProduct>([1, 2, 3]));
        SqlResult builtInsert = insertBuilder.Build(new SqliteRenderer(new SqliteCompiler()));

        var updateBuilder = new UpdateBuilder<ConfiguredProduct>(product);
        updateBuilder.AddRule(new ExcludePrimaryKeysRule<ConfiguredProduct>());
        updateBuilder.AddRule(new ExceptColumnsRule<ConfiguredProduct>([0]));
        SqlResult builtUpdate = updateBuilder.Build(new SqliteRenderer(new SqliteCompiler()));

        Console.WriteLine($"[+] InsertBuilder SQL : {builtInsert.Sql}");
        Console.WriteLine($"[+] UpdateBuilder SQL : {builtUpdate.Sql}");
        Console.WriteLine($"[+] RulePhase order   : {RulePhase.Phase1Baseline}, {RulePhase.Phase2Structural}, {RulePhase.Phase3ValueBased}, {RulePhase.Phase4Overrides}");
        Console.WriteLine($"[+] ColumnFlags       : {AbstractionsColumnFlags.PrimaryKey | AbstractionsColumnFlags.Identity}");

        // 7. In-memory SQLite verification with AOT JsonSerializerContext
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        await connection.ExecuteAsync(@"
            CREATE TABLE products (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                name TEXT NOT NULL,
                price DECIMAL NOT NULL,
                meta TEXT NULL
            )");

        await connection.ExecuteAsync(Sql.Insert(product));

        IEnumerable<ConfiguredProduct> items = await connection.QueryAsync<ConfiguredProduct>(
            Sql.From<ConfiguredProduct>()
                .OrderByDynamic("Name", descending: true)
                .Limit(10)
                .Offset(0));

        foreach (ConfiguredProduct item in items)
        {
            string aotJson = JsonSerializer.Serialize(item.Meta, ShowcaseJsonContext.Default.ProductMetadata);
            Console.WriteLine($"[+] Loaded {item.Name} (${item.Price}) | AOT JSON: {aotJson}");
        }

        Console.WriteLine("[OK] Level 02 completed.\n");
    }
}
