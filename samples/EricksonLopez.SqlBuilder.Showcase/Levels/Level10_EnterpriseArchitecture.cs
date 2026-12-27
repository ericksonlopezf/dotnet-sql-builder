// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Dapper;
using EricksonLopez.Pagination.Abstractions;
using EricksonLopez.Result;
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.Annotations;
using EricksonLopez.SqlBuilder.Dapper;
using EricksonLopez.SqlBuilder.Filters;
using EricksonLopez.SqlBuilder.OpenTelemetry;
using EricksonLopez.SqlBuilder.Showcase.Support;
using EricksonLopez.SqlBuilder.Sqlite;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;

namespace EricksonLopez.SqlBuilder.Showcase.Levels;

// Domain Layer
[SqlEntity("enterprise_users")]
public partial class EnterpriseUser
{
    [DatabaseGenerated]
    [Indexed]
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = "User";
    public int Version { get; set; }
}

[SqlEntity("audit_logs")]
public partial class AuditLogEntry
{
    [DatabaseGenerated]
    public int Id { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityName { get; set; } = string.Empty;
    public int EntityId { get; set; }
    public DateTime OccurredAt { get; set; }
}

// Application Layer
public sealed class AdminRoleSpecification : ISqlFilter<EnterpriseUser>
{
    public SelectQuery<EnterpriseUser> Apply(SelectQuery<EnterpriseUser> query)
        => query.Where(u => u.Role == "Admin");
}

public interface IEnterpriseUserRepository
{
    Task<EnterpriseUser?> GetByIdAsync(int id);
    Task CreateAsync(EnterpriseUser user);
    Task<int> UpdateWithConcurrencyAsync(EnterpriseUser original, EnterpriseUser current);
    Task<IReadOnlyList<EnterpriseUser>> GetPagedAsync(int pageNumber, int pageSize);
    Task<IReadOnlyList<EnterpriseUser>> FindAsync(params ISqlFilter<EnterpriseUser>[] filters);
}

// Infrastructure Layer
public sealed class EnterpriseUserRepository : IEnterpriseUserRepository
{
    private readonly IDbConnection _connection;

    public EnterpriseUserRepository(IDbConnection connection) => _connection = connection;

    public async Task<EnterpriseUser?> GetByIdAsync(int id)
    {
        Result<IReadOnlyList<EnterpriseUser>> result = await Sql.From<EnterpriseUser>()
            .Where(u => u.Id == id)
            .Limit(1)
            .ToResultAsync(_connection);

        return result.IsSuccess ? result.Value!.FirstOrDefault() : null;
    }

    public async Task CreateAsync(EnterpriseUser user)
    {
        await _connection.ExecuteAsync(Sql.Insert(user));
    }

    public async Task<int> UpdateWithConcurrencyAsync(EnterpriseUser original, EnterpriseUser current)
    {
        var updateQuery = ((Sql.Update<EnterpriseUser>() as IUpdateSetBuilder<EnterpriseUser>)!
            .ApplyDiff(original, current) as UpdateQuery<EnterpriseUser>)!
            .Where(u => u.Id == original.Id)
            .WithConcurrencyToken(u => u.Version, expectedValue: original.Version);

        return await _connection.ExecuteWithConcurrencyCheckAsync<EnterpriseUser>(updateQuery);
    }

    public async Task<IReadOnlyList<EnterpriseUser>> GetPagedAsync(int pageNumber, int pageSize)
    {
        Result<IPagedList<EnterpriseUser>> paged = await Sql.From<EnterpriseUser>()
            .OrderBy(u => u.Id)
            .ToPagedListAsync(_connection, pageNumber, pageSize);

        return paged.IsSuccess ? (IReadOnlyList<EnterpriseUser>)paged.Value! : Array.Empty<EnterpriseUser>();
    }

    public async Task<IReadOnlyList<EnterpriseUser>> FindAsync(params ISqlFilter<EnterpriseUser>[] filters)
    {
        Result<IReadOnlyList<EnterpriseUser>> result = await Sql.From<EnterpriseUser>()
            .ApplyFilters(filters)
            .ToResultAsync(_connection);

        return result.IsSuccess ? result.Value! : Array.Empty<EnterpriseUser>();
    }
}

public sealed class Level10_EnterpriseArchitecture : ILevel
{
    public int LevelNumber => 10;
    public string Title => "Enterprise Reference Architecture (Clean Architecture & DI)";

    public async Task RunAsync()
    {
        Console.WriteLine("\n=== LEVEL 10: ENTERPRISE REFERENCE ARCHITECTURE ===");

        DapperExtensions.RegisterCompiler<SqliteConnection>(() => new SqliteCompiler());

        var services = new ServiceCollection();
        services.AddSingleton<ISqlCompiler, SqliteCompiler>();
        services.AddScoped<IDbConnection>(_ =>
        {
            var conn = new SqliteConnection("Data Source=:memory:");
            conn.Open();
            return conn;
        });
        services.AddScoped<IEnterpriseUserRepository, EnterpriseUserRepository>();

        await using ServiceProvider provider = services.BuildServiceProvider();
        using IServiceScope scope = provider.CreateScope();

        var connection = scope.ServiceProvider.GetRequiredService<IDbConnection>();
        var compiler = scope.ServiceProvider.GetRequiredService<ISqlCompiler>();
        var repo = scope.ServiceProvider.GetRequiredService<IEnterpriseUserRepository>();

        await connection.ExecuteAsync(@"
            CREATE TABLE enterprise_users (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                username TEXT NOT NULL,
                email TEXT NOT NULL,
                role TEXT NOT NULL DEFAULT 'User',
                version INTEGER NOT NULL DEFAULT 1
            );
            CREATE TABLE audit_logs (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                action TEXT NOT NULL,
                entity_name TEXT NOT NULL,
                entity_id INTEGER NOT NULL,
                occurred_at DATETIME NOT NULL
            );
            INSERT INTO enterprise_users (username, email, role, version) VALUES
                ('alice', 'alice@example.com', 'Admin', 1),
                ('bob', 'bob@example.com', 'User', 1);
        ");

        EnterpriseUser? alice = await repo.GetByIdAsync(1);
        var updatedAlice = new EnterpriseUser
        {
            Id = alice!.Id,
            Username = alice.Username,
            Email = "alice@enterprise.dev",
            Role = alice.Role,
            Version = alice.Version
        };
        int rows = await repo.UpdateWithConcurrencyAsync(alice, updatedAlice);

        IReadOnlyList<EnterpriseUser> admins = await repo.FindAsync(new AdminRoleSpecification());
        IReadOnlyList<EnterpriseUser> page1 = await repo.GetPagedAsync(1, 5);
        await repo.CreateAsync(new EnterpriseUser { Username = "carol", Email = "carol@enterprise.dev", Role = "User", Version = 1 });

        // Contract & OpenTelemetry governance
        SelectQuery<EnterpriseUser> adminQuery = Sql.From<EnterpriseUser>()
            .Select("id", "username", "role")
            .Where(u => u.Role == "Admin")
            .WithTag("enterprise:admin:list");

        QueryContract contract = adminQuery.GetContract();
        string fingerprint = adminQuery.GetFingerprint();
        SqlResult compiled = adminQuery.Build(compiler);

        using var activity = SqlBuilderInstrumentation.StartQueryActivity(adminQuery, "enterprise_sqlite", compiler);
        var snapshot = new QuerySummarySnapshot
        {
            Dialect = SqlBuilderInstrumentation.ResolveDbSystem(compiler),
            Sql = compiled.Sql,
            ParameterCount = compiled.Parameters.Count
        };
        string snapshotJson = JsonSerializer.Serialize(snapshot, ShowcaseJsonContext.Default.QuerySummarySnapshot);

        Console.WriteLine($"[+] Updated={rows}, Admins={admins.Count}, Page1={page1.Count}, Fingerprint={fingerprint[..12]}..., ContractTables={string.Join(",", contract.Tables)}");
        Console.WriteLine($"[+] AOT Snapshot: {snapshotJson}");
        Console.WriteLine("[OK] Level 10 completed.\n");
    }
}
