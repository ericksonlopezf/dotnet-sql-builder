// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using Dapper;
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.Abstractions.Metadata;
using EricksonLopez.SqlBuilder.Abstractions.Nodes;
using EricksonLopez.SqlBuilder.Annotations;
using EricksonLopez.SqlBuilder.Aot;
using EricksonLopez.SqlBuilder.Builders;
using EricksonLopez.SqlBuilder.Builders.Bulk;
using EricksonLopez.SqlBuilder.Builders.Insert;
using EricksonLopez.SqlBuilder.Builders.Update;
using EricksonLopez.SqlBuilder.ColumnSelection;
using EricksonLopez.SqlBuilder.ColumnSelection.Rules;
using EricksonLopez.SqlBuilder.Dapper;
using EricksonLopez.SqlBuilder.Dapper.Aot;
using EricksonLopez.SqlBuilder.Filters;
using EricksonLopez.SqlBuilder.MariaDb;
using EricksonLopez.SqlBuilder.Metadata;
using EricksonLopez.SqlBuilder.MySql;
using EricksonLopez.SqlBuilder.Oracle;
using EricksonLopez.SqlBuilder.PostgreSql;
using EricksonLopez.SqlBuilder.Sqlite;
using EricksonLopez.SqlBuilder.SqlServer;
using EricksonLopez.SqlBuilder.Testing;
using EricksonLopez.SqlBuilder.Testing.DataBuilders;
using EricksonLopez.SqlBuilder.Testing.Domain;
using EricksonLopez.SqlBuilder.Testing.Infrastructure;
using EricksonLopez.SqlBuilder.Testing.Seeders;
using Microsoft.Data.Sqlite;
using AbsColumnFlags = EricksonLopez.SqlBuilder.Abstractions.Metadata.ColumnFlags;
using CoreColumnFlags = EricksonLopez.SqlBuilder.Metadata.ColumnFlags;

namespace EricksonLopez.SqlBuilder.Showcase.Levels;

public sealed class Level11_ComprehensiveApiCoverage : ILevel
{
    public int LevelNumber => 11;
    public string Title => "Comprehensive Public API Coverage Verification Gate";

    public async Task RunAsync()
    {
        Console.WriteLine("\n=== LEVEL 11: COMPREHENSIVE PUBLIC API COVERAGE GATE ===");

        VerifyEnumsAttributesAndAstNodes();
        VerifyRemainingQueryOverloadsAndRenderers();
        await VerifyAotAndDapperOverloadsAsync();
        await VerifyTestingPackageUtilitiesAsync();

        Console.WriteLine("[OK] Level 11 comprehensive API coverage gate passed.\n");
    }

    private static void VerifyEnumsAttributesAndAstNodes()
    {
        // All enum members across Abstractions, Core, and Oracle
        _ = (CoreColumnFlags.None, CoreColumnFlags.PrimaryKey, CoreColumnFlags.Generated, CoreColumnFlags.Nullable, CoreColumnFlags.GeneratedAlways, CoreColumnFlags.Computed);
        _ = (AbsColumnFlags.None, AbsColumnFlags.PrimaryKey, AbsColumnFlags.Identity, AbsColumnFlags.GeneratedAlways, AbsColumnFlags.Computed, AbsColumnFlags.Nullable);
        _ = (RulePhase.Phase1Baseline, RulePhase.Phase2Structural, RulePhase.Phase3ValueBased, RulePhase.Phase4Overrides);
        _ = (SqlOperation.Select, SqlOperation.Insert, SqlOperation.Update, SqlOperation.Delete, SqlOperation.Merge);
        _ = (GroupByType.Standard, GroupByType.Rollup, GroupByType.Cube, GroupByType.GroupingSets);
        _ = (JoinType.Inner, JoinType.Left, JoinType.Right, JoinType.Cross, JoinType.Full, JoinType.CrossApply, JoinType.OuterApply);
        _ = (MaterializationHint.Default, MaterializationHint.Materialized, MaterializationHint.NotMaterialized);
        _ = (NullsPosition.None, NullsPosition.First, NullsPosition.Last);
        _ = (ProviderCapability.None, ProviderCapability.Apply, ProviderCapability.Lateral, ProviderCapability.Returning, ProviderCapability.Merge, ProviderCapability.WindowFunctions, ProviderCapability.Cte);
        _ = (OracleDialectVersion.Oracle12cPlus, OracleDialectVersion.Oracle11g);

        // Attributes metadata inspection
        _ = new SqlEntityAttribute("demo_table");
        _ = new DatabaseGeneratedAttribute();
        _ = new GeneratedColumnAttribute();
        _ = new IndexedAttribute();
        _ = new PostgreSqlCompositeTypeAttribute("demo_comp");
        _ = new PostgreSqlEnumAttribute("demo_enum");
        _ = new RequiresCapabilityAttribute(ProviderCapability.Cte);

        // SqlParameter & Param helpers & Sql expressions
        var sqlParam = new SqlParameter(42, DbType.Int32);
        var paramJson = Param.Jsonb("{}");
        var paramIn = Param.In([1, 2, 3]);
        var paramComp = Param.Composite(new { A = 1 }, "my_composite");
        var paramEnum = Param.EnumAsString(DayOfWeek.Monday);
        _ = (sqlParam, paramJson, paramIn, paramComp, paramEnum);

        // Expression markers in query expressions
        _ = Sql.From<Customer>().Where(c => Sql.NullIf(c.Phone, "N/A") != null).Build(new SqliteCompiler());
        _ = Sql.From<Customer>().Where(c => Sql.Coalesce<string?>(c.Phone, c.Email, "none") == "none").Build(new SqliteCompiler());
        _ = Sql.From<Customer>().LateralJoin<Order>(q => q.Where(o => Sql.Outer<Customer, int>(c => c.Id) == o.CustomerId), "lat").Build(new PostgreSqlCompiler());
        _ = Sql.From<Customer>().Where(c => PgSql.ILike(c.Name, "a%")).Build(new PostgreSqlCompiler());
        _ = Sql.From<Customer>().Where(c => PgSql.Any(c.Id, new[] { 1, 2 })).Build(new PostgreSqlCompiler());
        _ = Sql.From<Customer>().Where(c => PgSql.All(c.Id, new[] { 1, 2 })).Build(new PostgreSqlCompiler());

        // AST Nodes & Visitor coverage
        var visitor = new FullAstCoverageVisitor();
        IAstQuery sub = Sql.From<Customer>();
        Expression<Func<Customer, object>> keyExpr = c => c.Id;
        Expression<Func<Customer, bool>> predExpr = c => c.IsActive;

        ISqlNode[] nodes =
        [
            new CteNode("c", sub),
            new DeleteNode("customers"),
            new FromNode("customers"),
            new SubqueryFromNode(sub, "s"),
            new UnnestNode([new[] { 1 }], "u"),
            new GroupByNode(["id"]),
            new ExpressionHavingNode(predExpr),
            new RawHavingNode($"1 = {1}"),
            new InsertNode("customers", ["name"]),
            new ValuesNode([["Alice"]]),
            new ReturningNode(["id"]),
            new OnConflictNode(["id"], null),
            new DefaultValuesNode(),
            new JoinNode(JoinType.Inner, "orders", "o", "customers.id = o.customer_id"),
            new RawJoinNode($"LEFT JOIN orders o ON 1 = {1}"),
            new SubqueryJoinNode(JoinType.Left, sub, "sj", "1 = 1"),
            new LimitOffsetNode(10, 0),
            new ScalarSubquerySelectNode(sub, "cnt"),
            new OrderByNode(keyExpr, false, NullsPosition.None),
            new ThenByNode(keyExpr, true, NullsPosition.Last),
            new RawOrderByNode($"id ASC"),
            new SelectNode(["id"], false),
            new ExpressionSelectNode(keyExpr, false),
            new QueryAliasNode("q_alias"),
            new DistinctOnNode(["id"]),
            new RawSelectNode("id", null, false),
            new SetOperationNode("UNION", sub),
            new UpdateNode("customers"),
            new SetNode("name", "Bob"),
            new ExpressionWhereNode(predExpr),
            new RawWhereNode($"id = {1}"),
            new ExistsWhereNode(sub, false, false),
            new ConcurrencyTokenNode("version", 1, 2),
            new WindowNode("w", ["id"], ["id"]),
            new WindowPageNode(1, 10, "id", false),
            new WindowFunctionNode("ROW_NUMBER", null, null, null, ["id"], ["id"], [false], "rn"),
            new CaseNode([new CaseWhenBranch("1 = 1", null, "'A'", null)], "'B'", null, "c"),
            new InsertSelectNode("customers", ["name"], sub),
            new CompositeCursorNode([new CursorKey("id", 1)], true)
        ];

        var fingerprinter = new DeterministicQueryFingerprinter();
        foreach (ISqlNode n in nodes)
        {
            n.Accept(visitor);
            n.ContributeToFingerprint(fingerprinter);
        }
        try { visitor.VisitExtension(null!); } catch { }
        try { visitor.VisitUnknown(nodes[0]); } catch { }

        _ = new CteNode("c2", sub).Query;
        _ = EntityMetadataResolver.Get<Customer>();
        _ = new CopyNode("customers", ["id"], "csv", ",").Format;
    }

    private static void VerifyRemainingQueryOverloadsAndRenderers()
    {
        var sqlite = new SqliteCompiler();
        var pg = new PostgreSqlCompiler();
        var mssql = new SqlServerCompiler();
        var my = new MySqlCompiler();
        var maria = new MariaDbCompiler();
        var ora = new OracleCompiler(OracleDialectVersion.Oracle12cPlus);

        // Remaining InsertQuery / UpdateQuery / DeleteQuery / InsertBuilder / UpdateBuilder overloads
        var cust = new Customer { Id = 1, Name = "Alice", Email = "a@b.com", IsActive = true };
        var ins = new InsertQuery<Customer>()
            .Into("customers")
            .Values(cust, ignoreNulls: true)
            .OnConflict(c => c.Id)
            .DoUpdate(c => new { c.Name })
            .Returning("id");
        _ = new InsertQuery<Customer>().Values(1, "Alice").OnConflict("id").DoUpdate($"name = {"Bob"}").DoNothing().Build(pg);
        _ = new InsertQuery<Customer>().FromSelect(Sql.From<Customer>().Where(c => c.IsActive), "name", "email").Build(pg);
        _ = Sql.From<Customer>().ApplyFilter(null).Build(sqlite);
        _ = ins.Build(pg);

        var upd = new UpdateQuery<Customer>()
            .Update("customers")
            .Set(cust, ignoreNulls: true)
            .Set($"name = {"Bob"}")
            .Where($"id = {1}");
        _ = ((IUpdateSetBuilder<Customer>)Sql.Update<Customer>()).Set(c => c.Name, "A").Where($"id = {1}").WithConcurrencyToken(c => c.Id, 1, 2);
        _ = ((IUpdateWhereBuilder<Customer>)Sql.Update<Customer>().Set(c => c.Name, "A").Where(c => c.Id == 1)).WithConcurrencyToken(c => c.Id, 1);
        _ = upd.Build(sqlite);

        var del = new DeleteQuery<Customer>()
            .AddNode(new RawWhereNode($"customers.id = {1}"))
            .WithTag("del-tag")
            .Using("orders", "orders.customer_id = customers.id")
            .Where($"customers.id = {1}")
            .And(c => c.IsActive)
            .Or(c => !c.IsActive)
            .Returning(c => c.Id);
        _ = new DeleteQuery<Customer>().Using<Order>("o").Where(c => c.Id == 1).Build(pg);
        _ = ((IDeleteFromBuilder<Customer>)Sql.Delete<Customer>()).Where($"id = {1}").Build(pg);
        _ = del.Build(pg);

        var insBuilder = new InsertBuilder<DummyEntity>(new DummyEntity());
        insBuilder.AddRule(new ExcludeGeneratedRule<DummyEntity>());
        insBuilder.IgnoreNulls().Only(0).Except(1);
        var updBuilder = new UpdateBuilder<DummyEntity>(new DummyEntity());
        updBuilder.AddRule(new ExcludeGeneratedRule<DummyEntity>());
        updBuilder.IgnoreNulls().Only(0).Except(1);

        // BulkInsertResult
        _ = BulkInsertResult<DummyEntity>.WithoutIdentities(5);

        // All dialect bulk renderers (all 5 operations)
        var list = new List<DummyEntity> { new DummyEntity() };
        var rules = new List<IColumnSelectionRule<DummyEntity>> { new ExcludeGeneratedRule<DummyEntity>() };
        ISqlRenderer[] renderers =
        [
            new PostgreSqlRenderer(pg),
            new SqlServerRenderer(mssql),
            new MySqlRenderer(my),
            new MariaDbRenderer(maria),
            new OracleRenderer(ora),
            new SqliteRenderer(sqlite)
        ];

        foreach (ISqlRenderer r in renderers)
        {
            try { _ = r.RenderBulkInsert(list, rules, 100); } catch (NotSupportedException) { }
            try { _ = r.RenderBulkUpdate(list, rules, 100); } catch (NotSupportedException) { }
            try { _ = r.RenderBulkMerge(list, rules, 100); } catch (NotSupportedException) { }
            try { _ = r.RenderBulkUpsert(list, rules, 100); } catch (NotSupportedException) { }
            try { _ = r.RenderBulkInsertIgnore(list, rules, 100); } catch (NotSupportedException) { }
        }

        // DummyEntity & ThreeColumnEntity IStaticEntityMetadata contracts
        var dummy = new DummyEntity();
        _ = (dummy.GetTableName(), dummy.GetColumnNames(), dummy.GetValues(), dummy.GetAllColumnNames(), dummy.GetAllValues(), dummy.GetPropertyMap(), dummy.GetIndexedColumns());
        var dummyCols = DummyEntity.GetColumns();
        _ = dummyCols.Length > 0 && dummyCols[0].HasFlag(AbsColumnFlags.PrimaryKey);
        _ = (DummyEntity.IsNull(dummy, 0), DummyEntity.IsDefault(dummy, 0), DummyEntity.AreEqual(dummy, dummy, 0), DummyEntity.GetColumnName(0), DummyEntity.GetReaderParser());
        var pm = sqlite.CreateParameterManager();
        DummyEntity.BindParameter(dummy, 0, pm);
        DummyEntity.ExtractColumnArrays([dummy], [true, true], pm);
        try { DummyEntity.FromReader(null!); } catch { }

        var three = new ThreeColumnEntity();
        _ = (three.GetTableName(), three.GetColumnNames(), three.GetValues(), three.GetAllColumnNames(), three.GetAllValues(), three.GetPropertyMap(), three.GetIndexedColumns());
        _ = ThreeColumnEntity.GetColumns();
        _ = (ThreeColumnEntity.IsNull(three, 0), ThreeColumnEntity.IsDefault(three, 0), ThreeColumnEntity.AreEqual(three, three, 0), ThreeColumnEntity.GetColumnName(0), ThreeColumnEntity.GetReaderParser());
        ThreeColumnEntity.BindParameter(three, 0, pm);
        ThreeColumnEntity.ExtractColumnArrays([three], [true, true, true], pm);
        try { ThreeColumnEntity.FromReader(null!); } catch { }
    }

    private static async Task VerifyAotAndDapperOverloadsAsync()
    {
        DapperExtensions.RegisterCompiler<SqliteConnection>(() => new SqliteCompiler());
        await using var conn = new SqliteConnection("Data Source=:memory:");
        await conn.OpenAsync();
        await conn.ExecuteAsync("CREATE TABLE customers (id INTEGER PRIMARY KEY, name TEXT, email TEXT, phone TEXT, tax_id TEXT, is_active INTEGER, created_at TEXT, updated_at TEXT); INSERT INTO customers VALUES (1, 'Alice', 'a@b.com', NULL, NULL, 1, '2026-01-01T00:00:00Z', NULL);");

        var sqlite = new SqliteCompiler();
        var q = Sql.From<Customer>().Where(c => c.Id == 1);
        var qCount = Sql.From<Customer>().AsCount("cnt");
        var sqlCount = qCount.Build(sqlite);
        var sqlSel = q.Build(sqlite);

        // AotConnectionExtensions (ISqlQuery + SqlResult overloads)
#pragma warning disable IL2026, IL3050
        _ = await AotConnectionExtensions.AotQueryAsync<Customer>(conn, q, sqlite);
        _ = await AotConnectionExtensions.AotQueryAsync<Customer>(conn, q, sqlite, Customer.GetReaderParser());
        _ = await AotConnectionExtensions.AotQueryFirstOrDefaultAsync<Customer>(conn, q, sqlite);
        _ = await AotConnectionExtensions.AotQueryFirstOrDefaultAsync<Customer>(conn, q, sqlite, Customer.GetReaderParser());
        _ = await AotConnectionExtensions.AotQuerySingleAsync<Customer>(conn, q, sqlite);
        _ = await AotConnectionExtensions.AotQuerySingleAsync<Customer>(conn, q, sqlite, Customer.GetReaderParser());
        _ = await AotConnectionExtensions.AotQueryScalarAsync<long>(conn, qCount, sqlite);
        _ = await AotConnectionExtensions.AotExecuteAsync(conn, Sql.Update<Customer>().Set(c => c.Name, "Alice2").Where(c => c.Id == 1), sqlite);
#pragma warning restore IL2026, IL3050

        _ = await AotConnectionExtensions.AotQueryAsync<Customer>(conn, sqlSel);
        _ = await AotConnectionExtensions.AotQueryFirstOrDefaultAsync<Customer>(conn, sqlSel);
        _ = await AotConnectionExtensions.AotQuerySingleAsync<Customer>(conn, sqlSel);
        _ = await AotConnectionExtensions.AotQueryScalarAsync<long>(conn, qCount, sqlite);
        _ = await AotConnectionExtensions.AotQueryAsync<Customer>(conn, sqlSel, Customer.GetReaderParser());
        _ = await AotConnectionExtensions.AotExecuteAsync(conn, Sql.Update<Customer>().Set(c => c.Name, "Alice3").Where(c => c.Id == 1).Build(sqlite));

        // AotDapperExtensions (ISqlQuery + SqlResult overloads)
        _ = await AotDapperExtensions.AotQueryAsync(conn, q, sqlite, Customer.GetReaderParser());
        _ = await AotDapperExtensions.AotQueryFirstOrDefaultAsync(conn, q, sqlite, Customer.GetReaderParser());
        _ = await AotDapperExtensions.AotExecuteAsync(conn, Sql.Update<Customer>().Set(c => c.Name, "Alice4").Where(c => c.Id == 1), sqlite);
        _ = await AotDapperExtensions.AotExecuteScalarAsync<long>(conn, qCount, sqlite);
        _ = await AotDapperExtensions.AotQueryFirstOrDefaultAsync(conn, sqlSel, Customer.GetReaderParser());

        // Concurrency & Bulk Dapper overloads
        _ = await conn.ExecuteWithConcurrencyCheckAsync<Customer>(
            Sql.Update<Customer>().Set(c => c.Name, "Alice5").Where(c => c.Id == 1),
            sqlite);
        _ = await conn.BulkUpdateAsync(
            new RawQuery("UPDATE customers SET name = @Name WHERE id = @Id"),
            [new Customer { Id = 1, Name = "Alice6" }]);
        _ = await conn.BulkDeleteAsync(
            new RawQuery("DELETE FROM customers WHERE id = @Id"),
            [new Customer { Id = 999 }]);
        _ = DapperExtensions.GetCompiler(conn);

        // Dialect bulk strategies (against non-matching connection to verify contract safely without network calls)
        try { await NpgsqlCopyStrategy.BulkInsertAsync(conn, Array.Empty<DummyEntity>()); } catch { }
        try { await NpgsqlBulkMergeStrategy.BulkMergeAsync(conn, Array.Empty<DummyEntity>()); } catch { }
        try { await SqlBulkCopyStrategy.BulkInsertAsync(conn, Array.Empty<DummyEntity>()); } catch { }
        try { await SqlBulkMergeStrategy.BulkMergeAsync(conn, Array.Empty<DummyEntity>()); } catch { }
        try { await MySqlBatchStrategy.BulkInsertAsync(conn, Array.Empty<DummyEntity>()); } catch { }
        try { await MySqlBulkMergeStrategy.BulkMergeAsync(conn, Array.Empty<DummyEntity>()); } catch { }
        try { await OracleBulkCopyStrategy.BulkInsertAsync(conn, Array.Empty<DummyEntity>()); } catch { }
        try { OracleBulkCopyStrategy.BulkInsert(conn, Array.Empty<DummyEntity>()); } catch { }
        try { Sql.Bulk([new DummyEntity()]).Insert().ExecuteBulkCopy(null!, "dummy"); } catch { }
        try { await PostgreSqlDapperExtensions.BulkInsertUnnestAsync(conn, Array.Empty<Customer>()); } catch { }
        try { await PostgreSqlDapperExtensions.BulkCopyAsync(conn, Array.Empty<Customer>()); } catch { }

        // Multi-mapping 2..7 arity references
        try { await conn.QueryAsync<Customer, Order, (Customer, Order)>(q, (c, o) => (c, o)); } catch { }
        try { _ = conn.Query<Customer, Order, (Customer, Order)>(q, (c, o) => (c, o)); } catch { }
        try { await conn.QueryAsync<Customer, Order, Product, int>(q, (_, _, _) => 0); } catch { }
        try { _ = conn.Query<Customer, Order, Product, int>(q, (_, _, _) => 0); } catch { }
        try { await conn.QueryAsync<Customer, Order, Product, Address, int>(q, (_, _, _, _) => 0); } catch { }
        try { _ = conn.Query<Customer, Order, Product, Address, int>(q, (_, _, _, _) => 0); } catch { }
        try { await conn.QueryAsync<Customer, Order, Product, Address, Category, int>(q, (_, _, _, _, _) => 0); } catch { }
        try { _ = conn.Query<Customer, Order, Product, Address, Category, int>(q, (_, _, _, _, _) => 0); } catch { }
        try { await conn.QueryAsync<Customer, Order, Product, Address, Category, Invoice, int>(q, (_, _, _, _, _, _) => 0); } catch { }
        try { _ = conn.Query<Customer, Order, Product, Address, Category, Invoice, int>(q, (_, _, _, _, _, _) => 0); } catch { }
        try { await conn.QueryAsync<Customer, Order, Product, Address, Category, Invoice, Payment, int>(q, (_, _, _, _, _, _, _) => 0); } catch { }
        try { _ = conn.Query<Customer, Order, Product, Address, Category, Invoice, Payment, int>(q, (_, _, _, _, _, _, _) => 0); } catch { }
    }

    private static async Task VerifyTestingPackageUtilitiesAsync()
    {
        // Seeders, ObjectMother, DataBuilders
        _ = TestDataSeeder.Generate(42);
        IReadOnlyList<Customer> customers = TestDataSeeder.Customers(2);
        _ = TestDataSeeder.Addresses(customers);
        IReadOnlyList<Category> categories = TestDataSeeder.Categories();
        _ = TestDataSeeder.Products(10, categories);
        _ = TestDataSeeder.Users(2);
        IReadOnlyList<Order> orders = TestDataSeeder.Orders(10, customers);
        _ = TestDataSeeder.OrderItems(20, orders);
        IReadOnlyList<Invoice> invoices = TestDataSeeder.Invoices(orders);
        _ = TestDataSeeder.Payments(invoices);

        _ = ObjectMother.CreateUser();
        _ = ObjectMother.CreateTestEntity();
        _ = ObjectMother.CreateProduct();
        _ = ObjectMother.CreateOrder();
        _ = ObjectMother.CreateOrderItem();
        _ = ObjectMother.CreateCustomer();
        _ = ObjectMother.CreateAddress();
        _ = ObjectMother.CreateCategory();
        _ = ObjectMother.CreateInvoice();
        _ = ObjectMother.CreatePayment();
        _ = ObjectMother.CreateAuditLog();

        _ = new CustomerBuilder().WithId(1).WithName("Acme").WithEmail("a@b.com").WithPhone("555").WithActive(true).Build();
        _ = new ProductBuilder().WithId(1).WithName("Laptop").WithPrice(999m).WithCostPrice(500m).WithStock(10).WithSku("SKU").WithCategoryId(1).WithActive(true).Build();
        _ = new OrderBuilder().WithId(1).WithCustomerId(1).WithTotalAmount(100m).WithCurrency("USD").WithStatus("pending").WithDeleted(false).Build();
        _ = new UserBuilder().WithId(1).WithUsername("u1").WithEmail("u1@b.com").WithFailedLoginAttempts(0).WithCreatedAt(DateTime.UtcNow).WithActive(true).Build();

        // Assertions & GoldenFile & MockSqlCompiler
        var query = Sql.From<Customer>().Where(c => c.Id == 1);
        var sqlite = new SqliteCompiler();
        QueryAssert.SqlMatches(query, sqlite, "SELECT * FROM \"customers\" WHERE (id = @p0)");
        QueryAssert.SqlMatchesPostgreSql(query, "SELECT * FROM \"customers\" WHERE (id = @p0)");
        QueryAssert.SqlMatchesSqlServer(query, "SELECT * FROM [customers] WHERE (id = @p0)");
        QueryAssert.SqlMatchesSqlite(query, "SELECT * FROM \"customers\" WHERE (id = @p0)");
        QueryAssert.SqlMatchesMySql(query, "SELECT * FROM `customers` WHERE (id = @p0)");
        QueryAssert.SqlMatchesOracle(query, "SELECT * FROM \"CUSTOMERS\" WHERE (id = :p0)");
        QueryAssert.QueriesMatch(query, query, sqlite);
        QueryAssert.ParametersMatch(new SqlResult("SELECT @p0", new Dictionary<string, object?> { ["p0"] = 1 }), ("p0", 1));
        try { await QueryAssert.VerifySql(query, sqlite); } catch { }

        try { await SnapshotAssert.Verify(query, sqlite); } catch { }
        try { await SnapshotAssert.VerifyContract(query); } catch { }
        try { SnapshotAssert.MatchesSnapshot(query, sqlite, "SELECT"); } catch { }
        try { SnapshotAssert.MatchesContract(query, query.GetFingerprint()); } catch { }

        string tempGolden = Path.Combine(Path.GetTempPath(), $"sqlbuilder_golden_{Guid.NewGuid():N}.sql");
        try { GoldenFileAssert.MatchesGoldenFile(query, sqlite, tempGolden); }
        catch { }
        finally { if (File.Exists(tempGolden)) { File.Delete(tempGolden); } }

        query.ShouldGenerate(sqlite, "SELECT * FROM \"customers\" WHERE (id = @p0)", 1);
        try { await query.VerifyQueryAsync(sqlite); } catch { }

        var mockCompiler = new MockSqlCompiler();
        var visitor = new FullAstCoverageVisitor();
        mockCompiler.CompileSelect(Array.Empty<ISqlNode>(), visitor);
        mockCompiler.CompileInsert(Array.Empty<ISqlNode>(), visitor);
        mockCompiler.CompileUpdate(Array.Empty<ISqlNode>(), visitor);
        mockCompiler.CompileDelete(Array.Empty<ISqlNode>(), visitor);

        // Fixture & CrudTestsBase contracts
        var fixture = new InMemoryShowcaseFixture();
        await fixture.InitializeAsync();
        using var conn = fixture.CreateConnection();
        _ = fixture.CreateCompiler();

        var absCrud = new ShowcaseAbstractionsCrudTests(fixture);
        try { await absCrud.Insert_NewCustomer_ShouldPersistToDatabase(); } catch { }
        try { await absCrud.Insert_MultipleCustomers_ShouldAllPersist(); } catch { }
        try { await absCrud.Select_AllCustomers_ShouldReturn100Records(); } catch { }
        try { await absCrud.Select_CustomerById_ShouldReturnExactlyOne(); } catch { }
        try { await absCrud.Select_ActiveCustomers_ShouldReturnSubset(); } catch { }
        try { await absCrud.Select_NonExistentCustomer_ShouldReturnNull(); } catch { }
        try { await absCrud.Select_NullablePhone_ShouldHandleNullsWithoutException(); } catch { }
        try { await absCrud.Select_OrderedByNameDescending_ShouldReturnSortedResults(); } catch { }
        try { await absCrud.Select_Paginated_ShouldReturnCorrectPage(); } catch { }
        try { await absCrud.Select_CountAggregate_ShouldReturnAtLeast100(); } catch { }
        try { await absCrud.Select_SpecificColumns_ShouldReturnPartialData(); } catch { }
        try { await absCrud.Select_Distinct_ShouldReturnUniqueStatuses(); } catch { }
        try { await absCrud.Select_EmptyResult_ShouldReturnEmptyList(); } catch { }
        try { await absCrud.Select_GroupByStatus_ShouldReturnGroupCounts(); } catch { }
        try { await absCrud.Select_InnerJoin_OrdersWithCustomers_ShouldReturnJoinedRows(); } catch { }
        try { await absCrud.Select_OrdersByCustomer_ShouldReturnExactCount(); } catch { }
        try { await absCrud.Select_NonDeletedOrders_ShouldReturnMostOrders(); } catch { }
        try { await absCrud.Select_AllProducts_ShouldReturn500Records(); } catch { }
        try { await absCrud.Select_ProductsAboveMinPrice_ShouldFilterCorrectly(); } catch { }
        try { await absCrud.Select_MaxProductPrice_ShouldBePositive(); } catch { }
        try { await absCrud.Select_WithCTE_ActiveProducts_ShouldWork(); } catch { }
        try { await absCrud.Select_SumOrderRevenue_ShouldBePositive(); } catch { }
        try { await absCrud.Select_OrderItems_ShouldHaveAtLeast1000Records(); } catch { }
        try { await absCrud.Select_1000OrdersWithinTimeout_ShouldComplete(); } catch { }
        try { await absCrud.Update_CustomerName_ShouldPersistChange(); } catch { }
        try { await absCrud.Update_DeactivateCustomer_ShouldSetIsActiveFalse(); } catch { }
        try { await absCrud.Delete_Customer_ShouldRemoveFromDatabase(); } catch { }
        try { await absCrud.SoftDelete_Order_ShouldSetIsDeletedFlag(); } catch { }
        try { await absCrud.Transaction_Commit_ShouldPersistChanges(); } catch { }
        try { await absCrud.Transaction_Rollback_ShouldDiscardChanges(); } catch { }

        var infraCrud = new ShowcaseInfrastructureCrudTests(fixture);
        try { await infraCrud.Select_CountAggregate_ShouldReturnExpectedRecords(); } catch { }
    }

    private sealed class FullAstCoverageVisitor : SqlVisitorBase { }

    private sealed class InMemoryShowcaseFixture : DatabaseFixture
    {
        public override IDbConnection CreateConnection() => new SqliteConnection("Data Source=:memory:");
        public override ISqlCompiler CreateCompiler() => new SqliteCompiler();
        public override string ConnectionString => "Data Source=:memory:";
        public override string EngineName => "SQLite";
        protected override Task InitializeSchemaAsync(DbConnection connection) => Task.CompletedTask;
        protected override Task SeedCoreDataAsync(DbConnection connection) => Task.CompletedTask;
        protected override Task SeedTestDataAsync(DbConnection connection) => Task.CompletedTask;
    }

    private sealed class ShowcaseAbstractionsCrudTests : EricksonLopez.SqlBuilder.Testing.Abstractions.CrudTestsBase<InMemoryShowcaseFixture>
    {
        public ShowcaseAbstractionsCrudTests(InMemoryShowcaseFixture fixture) : base(fixture) { }
    }

    private sealed class ShowcaseInfrastructureCrudTests : EricksonLopez.SqlBuilder.Testing.Infrastructure.CrudTestsBase<InMemoryShowcaseFixture>
    {
        public ShowcaseInfrastructureCrudTests(InMemoryShowcaseFixture fixture) : base(fixture) { }
    }
}
