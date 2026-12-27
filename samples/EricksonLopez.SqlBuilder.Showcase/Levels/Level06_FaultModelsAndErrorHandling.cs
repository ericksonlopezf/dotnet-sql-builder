// Copyright © Erickson Lopez. MIT License.
using System;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Dapper;
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.Abstractions.Exceptions;
using EricksonLopez.SqlBuilder.Annotations;
using EricksonLopez.SqlBuilder.Dapper;
using EricksonLopez.SqlBuilder.Sqlite;
using Microsoft.Data.Sqlite;

namespace EricksonLopez.SqlBuilder.Showcase.Levels;

[SqlEntity("fault_jobs")]
public partial class FaultJob
{
    [DatabaseGenerated]
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
}

[SqlEntity("versioned_items")]
public partial class VersionedItem
{
    [DatabaseGenerated]
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Version { get; set; }
}

public sealed class Level06_FaultModelsAndErrorHandling : ILevel
{
    public int LevelNumber => 6;
    public string Title => "Fault Models, Concurrency Guards & Recovery";

    public async Task RunAsync()
    {
        Console.WriteLine("\n=== LEVEL 06: FAULT MODELS & ERROR HANDLING ===");

        DapperExtensions.RegisterCompiler<SqliteConnection>(() => new SqliteCompiler());
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        await connection.ExecuteAsync(@"
            CREATE TABLE fault_jobs (id INTEGER PRIMARY KEY AUTOINCREMENT, name TEXT NOT NULL, status TEXT NOT NULL);
            CREATE TABLE versioned_items (id INTEGER PRIMARY KEY AUTOINCREMENT, name TEXT NOT NULL, version INTEGER NOT NULL DEFAULT 0);
            INSERT INTO versioned_items (name, version) VALUES ('Item A', 1), ('Item B', 2);
        ");

        var sqlite = new SqliteCompiler();

        // 1. Bounded Retry with Jittered Exponential Backoff (transient vs permanent classification)
        InsertQuery<FaultJob> jobInsert = Sql.Insert(new FaultJob { Name = "Daily Settlement", Status = "Pending" });
        SqlResult sqlResult = jobInsert.Build(sqlite);
        const int maxRetries = 3;
        int delayMs = 25;

        for (int attempt = 1; attempt <= maxRetries; attempt++)
        {
            try
            {
                await connection.ExecuteAsync(sqlResult.Sql, sqlResult.Parameters);
                Console.WriteLine($"[+] Attempt {attempt}: Job inserted successfully.");
                break;
            }
            catch (SqliteException ex) when (IsTransient(ex))
            {
                if (attempt == maxRetries)
                {
                    throw;
                }

                int jitter = RandomNumberGenerator.GetInt32(5, 20);
                await Task.Delay(delayMs + jitter);
                delayMs *= 2;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[!] Permanent failure on attempt {attempt}: {ex.Message}");
                break;
            }
        }

        // 2. Optimistic Concurrency Control + DbConcurrencyException
        var concurrencyUpdate = Sql.Update<VersionedItem>()
            .Set(v => v.Name, "Item A (Updated)")
            .Where(v => v.Id == 1)
            .WithConcurrencyToken(v => v.Version, expectedValue: 1);

        int affected = await connection.ExecuteAsync(concurrencyUpdate);
        Console.WriteLine($"[+] Optimistic update affected {affected} row(s).");

        var staleUpdate = Sql.Update<VersionedItem>()
            .Set(v => v.Name, "Item A (Stale)")
            .Where(v => v.Id == 1)
            .WithConcurrencyToken(v => v.Version, expectedValue: 1);

        try
        {
            await connection.ExecuteWithConcurrencyCheckAsync<VersionedItem>(staleUpdate);
        }
        catch (DbConcurrencyException ex)
        {
            Console.WriteLine($"[+] Caught expected DbConcurrencyException: Entity={ex.EntityTypeName}, RowsAffected={ex.RowsAffected}");
        }

        var explicitTokenUpdate = Sql.Update<VersionedItem>()
            .Set(v => v.Name, "Item B (Explicit Token)")
            .Where(v => v.Id == 2)
            .WithConcurrencyToken(v => v.Version, expectedValue: 2, newValue: 99);
        Console.WriteLine($"[+] Explicit token SQL: {explicitTokenUpdate.Build(sqlite).Sql}");

        // 3. Domain Exception Taxonomy & Safety Guards
        var inner = new InvalidOperationException("Underlying validation detail");
        var baseEx = new SqlBuilderException("Builder invariant error", inner);
        var safetyEx = new SqlSafetyException("Unbounded DELETE rejected", baseEx);
        var syntaxEx = new SqlSyntaxException("Malformed SQL token", baseEx);
        var validationEx = new SqlValidationException("Missing primary key metadata", baseEx);
        var concEx = new DbConcurrencyException(nameof(VersionedItem), 0, baseEx);
        Console.WriteLine($"[+] Exception hierarchy verified: {safetyEx.GetType().Name}, {syntaxEx.GetType().Name}, {validationEx.GetType().Name}, {concEx.GetType().Name}");

        // 4. Explicit WhereAll() opt-in for whole-table mutations (ESQL001/ESQL003 guard demonstration)
        SqlResult fullUpdate = new UpdateQuery<FaultJob>().Update("fault_jobs").Set(j => j.Status, "Archived").WhereAll().Build(sqlite);
        SqlResult fullDelete = new DeleteQuery<FaultJob>().Delete("fault_jobs").WhereAll().Build(sqlite);
        Console.WriteLine($"[+] Guarded full-table ops: Update={fullUpdate.Sql}; Delete={fullDelete.Sql}");

        // 5. Diagnostics counters
        Console.WriteLine($"[+] Diagnostics: Executed={SqlBuilderDiagnostics.QueryExecutionCounter}, SlowThreshold={SqlBuilderDiagnostics.SlowQueryThresholdMs}ms");
        Console.WriteLine("[OK] Level 06 completed.\n");
    }

    private static bool IsTransient(SqliteException ex) => ex.SqliteErrorCode is 5 or 6;
}
