// Copyright © Erickson Lopez. MIT License.
using System;
using System.Linq;
using Dapper;
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Dapper;
using EricksonLopez.SqlBuilder.Playgrounds.Sqlite;
using EricksonLopez.SqlBuilder.Sqlite;
using Microsoft.Data.Sqlite;

DefaultTypeMap.MatchNamesWithUnderscores = true;
var compiler = new SqliteCompiler();
DapperExtensions.RegisterCompiler<SqliteConnection>(() => compiler);

await using var connection = new SqliteConnection("Data Source=:memory:");
await connection.OpenAsync();

await connection.ExecuteAsync("""
    CREATE TABLE customers (
        id INTEGER PRIMARY KEY AUTOINCREMENT,
        name TEXT NOT NULL,
        phone TEXT NULL,
        email TEXT NOT NULL UNIQUE,
        is_active INTEGER NOT NULL DEFAULT 1,
        created_at TEXT NOT NULL
    );
    CREATE TABLE products (
        id INTEGER PRIMARY KEY AUTOINCREMENT,
        category_id INTEGER NOT NULL,
        name TEXT NOT NULL,
        sku TEXT NOT NULL UNIQUE,
        price NUMERIC NOT NULL,
        stock INTEGER NOT NULL,
        is_active INTEGER NOT NULL DEFAULT 1
    );
    CREATE TABLE orders (
        id INTEGER PRIMARY KEY AUTOINCREMENT,
        customer_id INTEGER NOT NULL,
        status TEXT NOT NULL,
        total_amount NUMERIC NOT NULL,
        is_deleted INTEGER NOT NULL DEFAULT 0,
        created_at TEXT NOT NULL
    );
    """);

var now = DateTime.UtcNow;
await connection.ExecuteAsync(
    new InsertQuery<Customer>().Values(new Customer
    {
        Id = 1,
        Name = "Acme Corp",
        Phone = "+1-555-0100",
        Email = "ops@acme.example",
        IsActive = true,
        CreatedAt = now
    }));

await connection.ExecuteAsync(
    new InsertQuery<Product>().Values(new Product
    {
        Id = 1,
        CategoryId = 1,
        Name = "Mechanical Keyboard",
        Sku = "SKU-KB-01",
        Price = 149.99m,
        Stock = 25,
        IsActive = true
    }));

var activeCustomersQuery = Sql.From<Customer>()
    .Where(c => c.IsActive)
    .OrderBy(c => c.Name);

var compiledSelect = activeCustomersQuery.Build(compiler);
var customers = (await connection.QueryAsync<Customer>(activeCustomersQuery)).ToList();

Console.WriteLine($"SQLite Playground executed: {compiledSelect.Sql}");
Console.WriteLine($"Active customers loaded: {customers.Count} ({customers.FirstOrDefault()?.Name})");
