// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging;

namespace EricksonLopez.SqlBuilder.Dapper;

[ExcludeFromCodeCoverage]
internal static partial class SqlBuilderDapperLog
{
    [LoggerMessage(
        EventId = 1,
        Level = LogLevel.Error,
        Message = "Error executing SQL: {Sql}")]
    public static partial void LogSqlExecutionError(ILogger logger, Exception exception, string sql);

    [LoggerMessage(
        EventId = 2,
        Level = LogLevel.Warning,
        Message = "Slow query detected ({Elapsed}ms): {Sql}")]
    public static partial void LogSlowQueryDetected(ILogger logger, double elapsed, string sql);
}
