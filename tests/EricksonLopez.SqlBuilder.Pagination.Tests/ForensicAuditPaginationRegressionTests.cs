// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Linq;
using AwesomeAssertions;
using EricksonLopez.Pagination;
using EricksonLopez.Pagination.Abstractions;
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Pagination;
using EricksonLopez.SqlBuilder.PostgreSql;
using Xunit;

namespace EricksonLopez.SqlBuilder.Pagination.Tests;

public class ForensicAuditPaginationRegressionTests
{
    private sealed class TimestampedEvent
    {
        public int Id { get; set; }
        public DateTime OccurredAt { get; set; }
    }

    [Fact]
    public void EXEC021_CursorPagination_PreservesSubSecondDateTimePrecisionAndUtcKind()
    {
        var preciseTimestamp = new DateTime(2026, 12, 13, 2, 15, 30, 456, DateTimeKind.Utc).AddTicks(7890);
        var page1Items = new List<TimestampedEvent>
        {
            new() { Id = 1, OccurredAt = preciseTimestamp },
            new() { Id = 2, OccurredAt = preciseTimestamp.AddMilliseconds(1) }
        };

        var page1 = page1Items.ToCursorPagedList(new CursorPaginationParameters { First = 1 }, e => e.OccurredAt);
        page1.EndCursor.Should().NotBeNullOrEmpty();

        var nextQuery = Sql.From<TimestampedEvent>("events")
            .ApplyCursor(new CursorPaginationParameters { First = 1, After = page1.EndCursor }, e => e.OccurredAt);

        var compiled = nextQuery.Build(new PostgreSqlCompiler());
        var boundDateTime = compiled.Parameters.Values.OfType<DateTime>().Should().ContainSingle().Subject;

        boundDateTime.Should().Be(preciseTimestamp);
        boundDateTime.Kind.Should().Be(DateTimeKind.Utc);
    }
}
