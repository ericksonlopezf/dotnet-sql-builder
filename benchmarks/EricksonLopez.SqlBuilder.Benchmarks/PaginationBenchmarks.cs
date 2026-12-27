// Copyright © Erickson Lopez. MIT License.
using System;
using System.Linq;
using BenchmarkDotNet.Attributes;
using EricksonLopez.SqlBuilder.PostgreSql;
using EricksonLopez.SqlBuilder.SqlServer;

namespace EricksonLopez.SqlBuilder.Benchmarks
{
    [MemoryDiagnoser]
    public class PaginationBenchmarks
    {
        private static readonly SqlServerCompiler SqlServerCompiler = new SqlServerCompiler();
        private static readonly PostgreSqlCompiler PostgreSqlCompiler = new PostgreSqlCompiler();

        [Params(1, 10, 100)]
        public int PageNumber { get; set; }

        [Params(10, 50, 100)]
        public int PageSize { get; set; }

        [Benchmark]
        public string SqlServer_OffsetFetch()
        {
            var query = Sql.From<Customer>()
                .OrderBy(c => c.Id)
                .Offset((PageNumber - 1) * PageSize)
                .Limit(PageSize);

            return query.Build(SqlServerCompiler).Sql;
        }

        [Benchmark]
        public string PostgreSql_LimitOffset()
        {
            var query = Sql.From<Customer>()
                .OrderBy(c => c.Id)
                .Offset((PageNumber - 1) * PageSize)
                .Limit(PageSize);

            return query.Build(PostgreSqlCompiler).Sql;
        }
    }
}


