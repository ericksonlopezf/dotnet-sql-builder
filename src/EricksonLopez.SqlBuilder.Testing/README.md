# EricksonLopez.SqlBuilder.Testing

Semantic SQL query assertions (`QueryAssert`, `SnapshotAssert`, `QueryComparer`), `MockSqlCompiler`, test data builders, and multi-engine Testcontainers fixtures for `EricksonLopez.SqlBuilder` on `.NET 10 LTS` (`net10.0`). Marked `<IsAotCompatible>false</IsAotCompatible>` (`EX-AOT-PARTIAL`) as a test harness wrapping xUnit, Verify, Bogus, and Testcontainers.

> **Full Ecosystem Documentation:** [Repository README](https://github.com/ericksonlopezf/dotnet-sql-builder#readme) | [Official Docs](https://github.com/ericksonlopezf/dotnet-sql-builder/tree/main/docs) | [Web Portal](https://ericksonlopez.dev/sql-builder)

## Installation

```bash
dotnet add package EricksonLopez.SqlBuilder.Testing
```

## Quick Start

```csharp
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.PostgreSql;
using EricksonLopez.SqlBuilder.Testing;
using EricksonLopez.SqlBuilder.Testing.Domain;
using Xunit;

public sealed class UserQueryTests
{
    [Fact]
    public void ActiveUsersQuery_GeneratesExpectedPostgreSql()
    {
        var query = Sql.From<User>()
            .Select("Id", "Name")
            .Where(u => u.IsActive);

        QueryAssert.SqlMatchesPostgreSql(
            query,
            "SELECT \"Id\", \"Name\" FROM \"users\" WHERE \"IsActive\" = @p0");
    }
}
```

## Key Types & Capabilities

| Type / Extension | Responsibility | Native AOT |
|---|---|---|
| `QueryAssert` | Semantic SQL and parameter assertions (`SqlMatches`, `SqlMatchesPostgreSql`, `ParametersMatch`, `QueriesMatch`, `VerifySql`) | ❌ (Test Harness) |
| `SnapshotAssert` | Golden-file and Verify.Xunit snapshot verification (`Verify`, `MatchesSnapshot`, `VerifyContract`, `MatchesContract`) | ❌ (Test Harness) |
| `MockSqlCompiler` | Deterministic in-memory `ISqlCompiler` test double for unit testing AST structure | ❌ (Test Harness) |
| `QueryComparer` | Structural SQL and parameter diff engine for regression tests | ❌ (Test Harness) |
| `PostgreSqlFixture` / `SqlServerFixture` / `MySqlFixture` / `SqliteFixture` / `OracleFixture` | Containerized and in-memory multi-dialect integration test fixtures | ❌ (Test Harness) |
