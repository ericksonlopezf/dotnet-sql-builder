# Level 10: Enterprise Reference Architecture

## 1. Purpose
Demonstrates a complete Clean Architecture vertical slice combining all layers on `.NET 10`:
- **Domain**: `[SqlEntity]` entities (`EnterpriseUser`, `AuditLogEntry`) with `[DatabaseGenerated]` and `[Indexed]`.
- **Application**: Specification filters (`AdminRoleSpecification : ISqlFilter<EnterpriseUser>`) and repository port (`IEnterpriseUserRepository`).
- **Infrastructure**: `IServiceCollection` DI container wiring `ISqlCompiler`, `IDbConnection`, `EnterpriseUserRepository`, `ApplyDiff`, `WithConcurrencyToken`, `ToResultAsync`, `ToPagedListAsync`, and `SqlBuilderInstrumentation`.
- **Contract & AOT Telemetry**: `GetContract()`, `GetFingerprint()`, and AOT `JsonSerializerContext` serialization (`ShowcaseJsonContext.Default.QuerySummarySnapshot`).

---

## Reference

**Source:** [`Levels/Level10_EnterpriseArchitecture.cs`](../../samples/EricksonLopez.SqlBuilder.Showcase/Levels/Level10_EnterpriseArchitecture.cs)
