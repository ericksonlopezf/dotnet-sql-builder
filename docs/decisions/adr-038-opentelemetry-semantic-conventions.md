# ADR-038: OpenTelemetry Database Semantic Conventions per Dialect

## Status

Accepted

## Date

2026-08-15

## Context

OpenTelemetry semantic conventions for database spans mandate standard values for the `db.system` attribute (e.g. `mssql`, `postgresql`, `mysql`, `sqlite`, `oracle`).
Previously, `SqlBuilderInstrumentation` emitted generic `db.system = "sql"`.

## Problem

Monitoring dashboards (Grafana, Datadog, Honeycomb) could not categorize database query metrics and traces by specific provider.

## Decision

1. Target `EricksonLopez.SqlBuilder.OpenTelemetry` on `net10.0` (`.NET 10 LTS`).
2. Update `SqlBuilderInstrumentation.StartQueryActivity` to accept an optional `ISqlCompiler` and map compiler types to standard OpenTelemetry `db.system` tags.

## Decision Drivers

- **Observability Parity:** Standards-compliant OTel trace attributes.
- **Modern TFM:** First-class support for the .NET 10 LTS runtime.
