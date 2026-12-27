// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Annotations;
using EricksonLopez.SqlBuilder.Dapper;
using EricksonLopez.SqlBuilder.Sqlite;
using Microsoft.Data.Sqlite;

namespace EricksonLopez.SqlBuilder.Showcase.Levels;

[SqlEntity("users")]
public partial class QuickStartUser
{
    [DatabaseGenerated]
    public int Id { get; set; }
    [Indexed]
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}

public sealed class Level01_QuickStart : ILevel
{
    public int LevelNumber => 1;
    public string Title => "Quick Start (Minimal Setup & CRUD Round-Trip)";

    public async Task RunAsync()
    {
        Console.WriteLine("\n=== LEVEL 01: QUICK START ===");

        DapperExtensions.RegisterCompiler<SqliteConnection>(() => new SqliteCompiler());

        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        await connection.ExecuteAsync(@"
            CREATE TABLE users (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                name TEXT NOT NULL,
                email TEXT NOT NULL
            )");

        // 1. Insert with RETURNING
        var newUser = new QuickStartUser { Name = "John Doe", Email = "john@example.com" };
        InsertQuery<QuickStartUser> insertQuery = Sql.Insert(newUser).Returning(u => u.Id);
        int newId = (await connection.QueryAsync<int>(insertQuery)).Single();
        Console.WriteLine($"[+] Inserted user with Id: {newId}");

        // 2. Select via fluent query
        SelectQuery<QuickStartUser> selectQuery = Sql.From<QuickStartUser>()
            .Where(u => u.Id == newId);
        QuickStartUser? fetchedUser = (await connection.QueryAsync<QuickStartUser>(selectQuery)).SingleOrDefault();
        Console.WriteLine($"[+] Retrieved: {fetchedUser?.Name} ({fetchedUser?.Email})");

        // 3. Connection-bound fluent context via ConnectionSqlExtensions.Sql()
        SqlBuilderConnectionContext db = connection.Sql();
        BoundSelectQuery<QuickStartUser> bound = db.Select<QuickStartUser>()
            .Where(u => u.Id == newId)
            .OrderBy(u => u.Name);
        var result = await bound.ToResultAsync();
        Console.WriteLine($"[+] BoundSelectQuery returned {result.Value?.Count ?? 0} row(s).");

        // 4. Update & Delete
        await connection.ExecuteAsync(
            Sql.Update<QuickStartUser>()
                .Set(u => u.Email, "john.updated@example.com")
                .Where(u => u.Id == newId));

        int deleted = await connection.ExecuteAsync(
            Sql.Delete<QuickStartUser>()
                .Where(u => u.Id == newId));

        Console.WriteLine($"[+] Updated and deleted {deleted} user row(s).\n");
    }
}
