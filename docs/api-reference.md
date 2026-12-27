# API Reference — EricksonLopez.SqlBuilder

Comprehensive technical reference modeled after **Microsoft Learn** standards, covering entry points, immutable AST query builders, dialect compilers, AOT executors, Dapper extensions, OpenTelemetry instrumentation, and testing utilities.

All signatures are derived strictly from the AST inventory in [`docs/showcase/api-inventory.md`](showcase/api-inventory.md).

---

## `EricksonLopez.SqlBuilder.Sql.From<T>()`

### 1. Signature
```csharp
public static SelectQuery<T> From<T>() where T : class, new()
public static SelectQuery<T> From<T>(string tableName) where T : class, new()
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `tableName` | `string` | Explicit table name overriding `[SqlEntity]` / snake_case convention. | Must be a non-empty valid SQL identifier when supplied. | `[SqlEntity]` / convention |

### 3. Returns
A new immutable `SelectQuery<T>` initialized with a `FromNode` for entity `T`.

### 4. Exceptions & Failure Contracts
- `ArgumentNullException` / `ArgumentException`: Thrown if `tableName` is null, empty, or invalid when passed explicitly.
- Expected operational query failures are captured only downstream when executing via `ToResultAsync` (`Result<IReadOnlyList<T>>`).

### 5. Remarks
Every fluent method invoked on `SelectQuery<T>` returns a new `sealed record` instance via non-destructive `with` mutation, making base queries safe to share across concurrent threads. Native AOT metadata is resolved statically when `T` is decorated with `[SqlEntity]` and `partial`.

### 6. Basic Example
```csharp
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.Annotations;
using EricksonLopez.SqlBuilder.Sqlite;

public static class UserQueries
{
    public static SqlResult BuildActiveUsersQuery()
    {
        return Sql.From<User>()
            .Where(u => u.IsActive)
            .Build(new SqliteCompiler());
    }
}

[SqlEntity("users")]
public partial class User
{
    public int Id { get; set; }
    public bool IsActive { get; set; }
}
```

### 7. Advanced Example
```csharp
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.Annotations;
using EricksonLopez.SqlBuilder.PostgreSql;

public static class AdminQueries
{
    public static SqlResult BuildAdminQuery()
    {
        SelectQuery<AccountUser> activeBase = Sql.From<AccountUser>("account_users")
            .Where(u => u.IsActive);

        return activeBase
            .Where(u => u.Role == "Admin")
            .OrderByDescending(u => u.Role)
            .Limit(25)
            .WithTag("users:admins:top25")
            .Build(new PostgreSqlCompiler());
    }
}

[SqlEntity("users")]
public partial class AccountUser
{
    public int Id { get; set; }
    [Indexed]
    public string Role { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}
```

### 8. Best Practices
- Decorate `T` with `[SqlEntity("table_name")]` and `partial` so `SqlEntityGenerator` emits zero-reflection static metadata.
- Mark sorted properties with `[Indexed]` to satisfy `ESQL007`.

### 9. Performance Profile
$O(1)$ record allocation for the initial `FromNode`; structural `ImmutableArray<ISqlNode>` sharing on derived branches.

### 10. Common Errors
- Calling `.Where(...)` without capturing the returned `SelectQuery<T>` instance (discarding the immutable result).

### 11. When to Use
- Whenever building strongly-typed `SELECT` queries, CTEs, subqueries, or paginated reports.

### 12. When NOT to Use
- For write operations (`INSERT`, `UPDATE`, `DELETE`) or arbitrary multi-statement scripts; use `Sql.Insert`, `Sql.Update`, `Sql.Delete`, or `Sql.Raw` instead.

---

## `EricksonLopez.SqlBuilder.Sql.Insert<T>(T entity)`

### 1. Signature
```csharp
public static InsertQuery<T> Insert<T>(T entity) where T : class, new()
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `entity` | `T` | Entity instance whose insertable properties are bound as named SQL parameters. | Must be non-null (`ArgumentNullException`); `[DatabaseGenerated]` members are excluded automatically. | Required |

### 3. Returns
An immutable `InsertQuery<T>` pre-configured with `InsertNode` and `ValuesNode`.

### 4. Exceptions & Failure Contracts
- `ArgumentNullException`: Thrown when `entity` is `null`.
- Dialect-unsupported clauses (e.g., `ON CONFLICT` on SQL Server) throw `NotSupportedException` during `.Build(compiler)`.

### 5. Remarks
Properties annotated with `[DatabaseGenerated]` or `[GeneratedColumn]` are automatically excluded from `INSERT` column lists. Chain `.Returning(...)` for PostgreSQL, SQLite, MariaDB, or SQL Server (`OUTPUT INSERTED.*`).

### 6. Basic Example
```csharp
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.Annotations;
using EricksonLopez.SqlBuilder.Sqlite;

public static class CustomerMutations
{
    public static SqlResult BuildInsert(Customer customer) =>
        Sql.Insert(customer).Build(new SqliteCompiler());
}

[SqlEntity("customers")]
public partial class Customer
{
    [DatabaseGenerated]
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}
```

### 7. Advanced Example
```csharp
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.Annotations;
using EricksonLopez.SqlBuilder.PostgreSql;

public static class CustomerUpserts
{
    public static SqlResult BuildUpsert(UpsertCustomer customer) =>
        Sql.Insert(customer)
            .OnConflict(c => c.Id)
            .DoUpdate(c => new { customer.Name })
            .Returning(c => c.Id)
            .WithTag("customer:upsert")
            .Build(new PostgreSqlCompiler());
}

[SqlEntity("customers")]
public partial class UpsertCustomer
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}
```

### 8. Best Practices
- Annotate identity columns with `[DatabaseGenerated]` to avoid explicit identity insert failures.

### 9. Performance Profile
$O(C)$ where $C$ is the number of insertable columns; zero reflection when `[SqlEntity]` is present.

### 10. Common Errors
- Omitting `[DatabaseGenerated]` on auto-increment primary keys.

### 11. When to Use
- Single-row typed inserts and dialect-native `ON CONFLICT` upserts.

### 12. When NOT to Use
- Multi-hundred or multi-thousand row ingestion; use `Sql.BulkInsert<T>`, `Sql.Bulk<T>`, or native copy strategies (`NpgsqlCopyStrategy`, `SqlBulkCopyStrategy`) instead.

---

## `EricksonLopez.SqlBuilder.Sql.Update<T>()`

### 1. Signature
```csharp
public static IUpdateSetBuilder<T> Update<T>() where T : class, new()
public static IUpdateSetBuilder<T> Update<T>(T entity) where T : class, new()
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `entity` | `T` | Optional entity instance used to populate `SET` assignments for non-generated properties. | Must be non-null when calling the `Update<T>(T entity)` overload. | Parameterless overload |

### 3. Returns
`IUpdateSetBuilder<T>`, enforcing compile-time state-machine progression to `.Where(...)` or `.WhereAll()` before compilation.

### 4. Exceptions & Failure Contracts
- Compile-time error `ESQL003` when `.Where(...)` / `.WhereAll()` is omitted.
- `SqlSafetyException` at runtime if built without a `WHERE` clause or `.WhereAll()`.
- `DbConcurrencyException` when executed via `ExecuteWithConcurrencyCheckAsync<T>` and `rowsAffected == 0`.

### 5. Remarks
Supports partial diffing (`ApplyDiff(original, modified)`) and optimistic concurrency tokens (`WithConcurrencyToken`).

### 6. Basic Example
```csharp
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.Annotations;
using EricksonLopez.SqlBuilder.Sqlite;

public static class AccountMutations
{
    public static SqlResult DeactivateAccount(int id) =>
        Sql.Update<Account>()
            .Set(a => a.Status, "inactive")
            .Where(a => a.Id == id)
            .Build(new SqliteCompiler());
}

[SqlEntity("accounts")]
public partial class Account
{
    public int Id { get; set; }
    public string Status { get; set; } = string.Empty;
}
```

### 7. Advanced Example
```csharp
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.Annotations;
using EricksonLopez.SqlBuilder.PostgreSql;

public static class BalanceMutations
{
    public static SqlResult UpdateBalanceOptimistic(int id, decimal newBalance, int expectedVersion) =>
        Sql.Update<VersionedAccount>()
            .Set(a => a.Balance, newBalance)
            .Where(a => a.Id == id)
            .WithConcurrencyToken(a => a.Version, expectedVersion)
            .Returning(a => a.Version)
            .Build(new PostgreSqlCompiler());
}

[SqlEntity("versioned_accounts")]
public partial class VersionedAccount
{
    public int Id { get; set; }
    public decimal Balance { get; set; }
    public int Version { get; set; }
}
```

### 8. Best Practices
- Always pair `WithConcurrencyToken` with `ExecuteWithConcurrencyCheckAsync<T>` for concurrent state transitions.

### 9. Performance Profile
$O(S)$ where $S$ is the number of assigned columns; compound `OR` predicates are safely parenthesized before concurrency filters.

### 10. Common Errors
- Attempting to call `.Where(...)` after `.WithConcurrencyToken(...)` instead of before it.

### 11. When to Use
- Scoped updates, entity-diff updates (`ApplyDiff`), and optimistic concurrency updates.

### 12. When NOT to Use
- Bulk multi-row updates across thousands of entities; use `Sql.Bulk<T>().Update()` or `BulkUpdateAsync` instead.

---

## `EricksonLopez.SqlBuilder.Sql.Delete<T>()`

### 1. Signature
```csharp
public static IDeleteFromBuilder<T> Delete<T>() where T : class, new()
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `None` | `None` | Generic type parameter `T` specifies the target entity table. | `T` must be a class with a parameterless constructor (`where T : class, new()`). | N/A |

### 3. Returns
`IDeleteFromBuilder<T>`, requiring `.Where(...)` or `.WhereAll()` to transition to `IDeleteWhereBuilder<T>`.

### 4. Exceptions & Failure Contracts
- Compile-time error `ESQL001` if `.Where(...)` or `.WhereAll()` is omitted.
- `SqlSafetyException` if compiled without a `WHERE` guard or explicit `.WhereAll()`.

### 5. Remarks
Prevents catastrophic full-table deletions by making unbounded deletes impossible to express accidentally at both compile time and runtime.

### 6. Basic Example
```csharp
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.Annotations;
using EricksonLopez.SqlBuilder.Sqlite;

public static class SessionDeletions
{
    public static SqlResult DeleteSession(int id) =>
        Sql.Delete<Session>()
            .Where(s => s.Id == id)
            .Build(new SqliteCompiler());
}

[SqlEntity("sessions")]
public partial class Session
{
    public int Id { get; set; }
}
```

### 7. Advanced Example
```csharp
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.Annotations;
using EricksonLopez.SqlBuilder.PostgreSql;

public static class PurgeSessionDeletions
{
    public static SqlResult DeleteExpiredWithReturning() =>
        new DeleteQuery<PurgeSession>()
            .Delete("sessions")
            .Where(s => s.Expired)
            .Returning(s => s.Id)
            .Build(new PostgreSqlCompiler());
}

[SqlEntity("sessions")]
public partial class PurgeSession
{
    public int Id { get; set; }
    public bool Expired { get; set; }
}
```

### 8. Best Practices
- Prefer soft-deletes or `.Where(...)` predicates scoped by tenant and primary key; reserve `.WhereAll()` strictly for explicit table purges.

### 9. Performance Profile
$O(1)$ AST node allocation; zero runtime reflection.

### 10. Common Errors
- Trying to call `.Build(...)` directly on `IDeleteFromBuilder<T>` before calling `.Where(...)` or `.WhereAll()`.

### 11. When to Use
- Single-row or predicate-scoped `DELETE` statements.

### 12. When NOT to Use
- Dropping or truncating tables at DDL level, or high-volume batch deletes (`BulkDeleteAsync`).

---

## `EricksonLopez.SqlBuilder.Sql.Raw(SqlInterpolatedStringHandler sql)`

### 1. Signature
```csharp
public static RawQuery Raw(SqlInterpolatedStringHandler sql)
public static RawQuery Raw(FormattableString sql)
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `sql` | `SqlInterpolatedStringHandler` / `FormattableString` | Interpolated SQL template whose `{value}` holes are automatically bound as `@p0`, `@p1` parameters. | Must be non-null (`ArgumentNullException` for `FormattableString`). | Required |

### 3. Returns
An immutable `RawQuery` containing parameterized SQL and its extracted parameter dictionary.

### 4. Exceptions & Failure Contracts
- `ArgumentNullException`: Thrown when `FormattableString` is `null`.
- Analyzer warning `ESQL011` fires if callers bind to the legacy `Sql.Raw(string, object?)` overload instead of interpolated handlers.

### 5. Remarks
C# overload resolution automatically binds interpolated literals `Sql.Raw($"...")` to `SqlInterpolatedStringHandler`, avoiding `FormattableString` boxing on hot paths.

### 6. Basic Example
```csharp
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.Sqlite;

public static SqlResult QueryByStatus(string status) =>
    Sql.Raw($"SELECT id, name FROM users WHERE status = {status}")
        .Build(new SqliteCompiler());
```

### 7. Advanced Example
```csharp
using System;
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.PostgreSql;

public static SqlResult TaggedWindowReport(decimal minTotal)
{
    FormattableString template = $"SELECT account_id, SUM(amount) AS total FROM orders GROUP BY account_id HAVING SUM(amount) >= {minTotal}";
    return Sql.Raw(template)
        .WithTag("reports:orders:summary")
        .Build(new PostgreSqlCompiler());
}
```

### 8. Best Practices
- Always pass interpolated strings directly (`Sql.Raw($"...")`) so values are parameterized automatically.

### 9. Performance Profile
`SqlInterpolatedStringHandler` is a `ref struct`, avoiding `object[]` boxing arrays for interpolated arguments.

### 10. Common Errors
- Storing an interpolated string in a `string` variable first (`string s = $"..."; Sql.Raw(s);`), which triggers `ESQL011` and bypasses parameterization.

### 11. When to Use
- Vendor-specific SQL syntax, recursive CTE bodies, or `MERGE` statements not covered by portable fluent builders.

### 12. When NOT to Use
- Standard `SELECT` / `INSERT` / `UPDATE` / `DELETE` queries; prefer `SelectQuery<T>`, `InsertQuery<T>`, `UpdateQuery<T>`, and `DeleteQuery<T>`.

---

## `EricksonLopez.SqlBuilder.Aot.AotQueryExecutor.QueryAsync<T>`

### 1. Signature
```csharp
public static Task<IReadOnlyList<T>> QueryAsync<T>(
    IDbConnection connection,
    SqlResult result,
    Func<IDataReader, T> mapper,
    IDbTransaction? transaction = null,
    int commandTimeout = 30,
    CancellationToken cancellationToken = default)
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `connection` | `IDbConnection` | Open ADO.NET database connection. | Must be non-null (`ArgumentNullException`). | Required |
| `result` | `SqlResult` | Pre-compiled SQL and parameter dictionary. | Must be non-null (`ArgumentNullException`). | Required |
| `mapper` | `Func<IDataReader, T>` | Zero-reflection hydration delegate (typically `Entity.GetReaderParser()`). | Must be non-null (`ArgumentNullException`). | Required |
| `transaction` | `IDbTransaction?` | Optional active database transaction bound to the connection. | Must belong to `connection` when non-null. | `null` |
| `commandTimeout` | `int` | Database command timeout in seconds. | Non-negative; `0` means no timeout per ADO.NET convention. | `30` |
| `cancellationToken` | `CancellationToken` | Cooperative cancellation token. | Checked during command execution and row materialization. | `default` |

### 3. Returns
`Task<IReadOnlyList<T>>` containing materialized entities without runtime reflection or `IL.Emit`.

### 4. Exceptions & Failure Contracts
- `ArgumentNullException`: If `connection`, `result`, or `mapper` is `null`.
- `OperationCanceledException`: If `cancellationToken` is canceled during execution.

### 5. Remarks
100% compatible with Native AOT (`<PublishAot>true</PublishAot>`) and IL trimming (`IL2026`/`IL3050`-free). Companion methods include `QueryFirstOrDefaultAsync`, `QuerySingleAsync`, `QueryScalarAsync`, and `ExecuteAsync`.

### 6. Basic Example
```csharp
using System.Collections.Generic;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.Annotations;
using EricksonLopez.SqlBuilder.Aot;
using EricksonLopez.SqlBuilder.Sqlite;

public static class AotItemQueries
{
    public static Task<IReadOnlyList<AotItem>> LoadAllAsync(IDbConnection conn, CancellationToken ct)
    {
        SqlResult compiled = Sql.From<AotItem>().Build(new SqliteCompiler());
        return AotQueryExecutor.QueryAsync(conn, compiled, AotItem.GetReaderParser(), cancellationToken: ct);
    }
}

[SqlEntity("items")]
public partial class AotItem
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}
```

### 7. Advanced Example
```csharp
using System.Collections.Generic;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.Aot;
using EricksonLopez.SqlBuilder.PostgreSql;

public static async Task<IReadOnlyList<AotItem>> LoadActiveInTxAsync(
    IDbConnection conn,
    IDbTransaction tx,
    CancellationToken ct)
{
    SqlResult compiled = Sql.From<AotItem>()
        .Where(i => i.Id > 0)
        .Build(new PostgreSqlCompiler());

    return await conn.AotQueryAsync<AotItem>(
        compiled,
        transaction: tx,
        cancellationToken: ct);
}
```

### 8. Best Practices
- Pre-compile queries into `SqlResult` and pass `T.GetReaderParser()` or `AotConnectionExtensions` `SqlResult` overloads to avoid `[RequiresDynamicCode]` warnings.

### 9. Performance Profile
Zero reflection, zero dynamic IL emit, direct `IDataReader` ordinal lookup cached inside the source-generated `Parser`.

### 10. Common Errors
- Passing `ISqlQuery` directly to `AotConnectionExtensions.AotQueryAsync(conn, query, compiler)` in Native AOT builds, which triggers `IL2026`/`IL3050` warnings.

### 11. When to Use
- All Native AOT microservices, trimmed containers, and latency-sensitive read paths.

### 12. When NOT to Use
- Dynamic ad-hoc multi-mapping over 2–7 arbitrary runtime-shaped DTOs when Native AOT is not enabled; use `DapperMultiMappingExtensions` instead.

---

## `EricksonLopez.SqlBuilder.Dapper.ConnectionSqlExtensions.ToResultAsync<T>`

### 1. Signature
```csharp
public static Task<Result<IReadOnlyList<T>>> ToResultAsync<T>(
    this SelectQuery<T> query,
    IDbConnection connection,
    IDbTransaction? transaction = null)
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `query` | `SelectQuery<T>` | Immutable `SELECT` query to compile and execute. | Must be non-null; `DapperExtensions.RegisterCompiler<TConnection>` must be configured. | Required |
| `connection` | `IDbConnection` | Open database connection with a registered compiler. | Must be non-null (`ArgumentNullException`). | Required |
| `transaction` | `IDbTransaction?` | Optional database transaction. | Must belong to `connection` when non-null. | `null` |

### 3. Returns
`Task<Result<IReadOnlyList<T>>>`, converting query execution outcomes into explicit `Result` success or `Error` failure contracts.

### 4. Exceptions & Failure Contracts
- Captures expected execution failures inside `Result.Failure(Error)` rather than throwing exceptions for control flow.

### 5. Remarks
Requires `DapperExtensions.RegisterCompiler<TConnection>(...)` to be configured at startup. Companion method `ToPagedListAsync` returns `Task<Result<IPagedList<T>>>`.

### 6. Basic Example
```csharp
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using EricksonLopez.Result;
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Annotations;
using EricksonLopez.SqlBuilder.Dapper;

public static class OrderResultQueries
{
    public static Task<Result<IReadOnlyList<OrderRecord>>> FindCompletedAsync(IDbConnection conn) =>
        Sql.From<OrderRecord>()
            .Where(o => o.Status == "completed")
            .ToResultAsync(conn);
}

[SqlEntity("orders")]
public partial class OrderRecord
{
    public int Id { get; set; }
    public string Status { get; set; } = string.Empty;
}
```

### 7. Advanced Example
```csharp
using System.Data;
using System.Threading.Tasks;
using EricksonLopez.Pagination.Abstractions;
using EricksonLopez.Result;
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Dapper;

public static async Task<Result<IPagedList<OrderRecord>>> GetPagedOrdersAsync(
    IDbConnection conn,
    IDbTransaction tx,
    int page,
    int size)
{
    return await Sql.From<OrderRecord>()
        .OrderBy(o => o.Id)
        .ToPagedListAsync(conn, page, size, tx);
}
```

### 8. Best Practices
- Use `ToResultAsync` and `ToPagedListAsync` inside Application handlers to return `Result<T>` cleanly to Presentation layers.

### 9. Performance Profile
Delegates to `DapperExtensions.QueryAsync<T>` plus a `Result<T>` wrapper allocation.

### 10. Common Errors
- Calling `ToResultAsync` without first calling `DapperExtensions.RegisterCompiler<TConnection>(...)`.

### 11. When to Use
- Application/CQRS read handlers integrating `EricksonLopez.Result` with Dapper execution.

### 12. When NOT to Use
- Native AOT deployments with trimming enabled (`IsAotCompatible=false` on `EricksonLopez.SqlBuilder.Dapper`); use `AotQueryExecutor` instead.

---

## `EricksonLopez.SqlBuilder.Dapper.Aot.AotDapperExtensions.AotQueryAsync<T>`

### 1. Signature
```csharp
public static Task<IReadOnlyList<T>> AotQueryAsync<T>(
    this IDbConnection connection,
    SqlResult result,
    Func<IDataReader, T> mapper,
    IDbTransaction? transaction = null,
    int commandTimeout = 30,
    CancellationToken cancellationToken = default)
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `connection` | `IDbConnection` | Target database connection to query. | Must be non-null (`ArgumentNullException`). | Required |
| `result` | `SqlResult` | Pre-compiled SQL text and parameter bag. | Must be non-null (`ArgumentNullException`). | Required |
| `mapper` | `Func<IDataReader, T>` | Reflection-free `IDataReader` hydration delegate. | Must be non-null (`ArgumentNullException`). | Required |
| `transaction` | `IDbTransaction?` | Optional active database transaction. | Must match `connection` when specified. | `null` |
| `commandTimeout` | `int` | Command execution timeout in seconds. | Non-negative; defaults to `30`. | `30` |
| `cancellationToken` | `CancellationToken` | Cooperative cancellation token. | Propagated to command execution. | `default` |

### 3. Returns
`Task<IReadOnlyList<T>>` hydrated via `AotQueryExecutor.QueryAsync`.

---

## `EricksonLopez.SqlBuilder.Pagination.SqlBuilderPaginationExtensions.Paginate<T>`

### 1. Signature
```csharp
public static SelectQuery<T> Paginate<T>(
    this SelectQuery<T> query,
    PaginationParameters parameters)
    where T : class, new()
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `query` | `SelectQuery<T>` | Source `SELECT` AST builder to paginate. | Must be non-null (`ArgumentNullException`). | Required |
| `parameters` | `PaginationParameters` | Offset pagination parameters (`Page`, `PageSize`). | `Page` and `PageSize` must yield a valid non-overflowing offset. | Required |

### 3. Returns
A new `SelectQuery<T>` with `.Limit(parameters.PageSize).Offset(offset)` applied. Dynamic filter/key conversion overloads in `SqlBuilderPaginationExtensions` use runtime reflection/expression compilation; use `Paginate` or strongly typed keyset predicates for strict Native AOT.

---

## `EricksonLopez.SqlBuilder.OpenTelemetry.SqlBuilderInstrumentation.StartQueryActivity`

### 1. Signature
```csharp
public static Activity? StartQueryActivity(
    ISqlQuery query,
    string databaseName = "Unknown",
    ISqlCompiler? compiler = null)
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `query` | `ISqlQuery` | SQL AST query being traced. | Must be non-null; propagates `query.Tag` to `db.query.tag` when present. | Required |
| `databaseName` | `string` | Logical database identifier recorded on the `db.name` tag. | Defaults to `"Unknown"`. | `"Unknown"` |
| `compiler` | `ISqlCompiler?` | Optional dialect compiler used to resolve the OpenTelemetry `db.system` semantic tag. | Maps to dialect semantic conventions when non-null. | `null` |

### 3. Returns
An active `Activity?` (`ActivityKind.Client`) under source `"EricksonLopez.SqlBuilder"`, or `null` when no OpenTelemetry listener is sampling.

---

## Dialect Compilers & Satellite Packages Cross-Reference

All 16 packages and full 1,294-member AST details are indexed in [`docs/showcase/api-inventory.md`](showcase/api-inventory.md).

| Package | Core Public Types | AOT Classification |
|---|---|---|
| `EricksonLopez.SqlBuilder.SqlServer` | `SqlServerCompiler`, `SqlBulkCopyStrategy` | Full AOT (`Core` LINQ AST annotated `[RequiresDynamicCode]`) |
| `EricksonLopez.SqlBuilder.PostgreSql` | `PostgreSqlCompiler`, `PostgreSqlExtensions`, `NpgsqlCopyStrategy`, `PostgreSqlDapperExtensions` | Partial (`BulkInsertUnnestAsync<T>` carries `[RequiresDynamicCode]` / `[RequiresUnreferencedCode]`) |
| `EricksonLopez.SqlBuilder.MySql` | `MySqlCompiler`, `MySqlExtensions`, `MySqlBatchStrategy` | Full AOT (`Raw` / generated metadata path) |
| `EricksonLopez.SqlBuilder.MariaDb` | `MariaDbCompiler`, `MariaDbExtensions` | Full AOT (`Raw` / generated metadata path) |
| `EricksonLopez.SqlBuilder.Sqlite` | `SqliteCompiler` | Full AOT (`Raw` / generated metadata path) |
| `EricksonLopez.SqlBuilder.Oracle` | `OracleCompiler`, `OracleBulkCopyStrategy` | Non-AOT (`IsAotCompatible=false`; `Oracle.ManagedDataAccess.Core` uses reflection) |
| `EricksonLopez.SqlBuilder.Testing` | `QueryAssert`, `SnapshotAssert`, `MockSqlCompiler`, `QueryComparer` | Non-AOT (`IsAotCompatible=false`; xUnit/Verify/Testcontainers harness) |
