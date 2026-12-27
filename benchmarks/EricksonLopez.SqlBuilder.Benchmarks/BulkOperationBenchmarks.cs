// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Linq;
using BenchmarkDotNet.Attributes;
using EricksonLopez.SqlBuilder.SqlServer;

namespace EricksonLopez.SqlBuilder.Benchmarks
{
    [MemoryDiagnoser]
    public class BulkOperationBenchmarks
    {
        private static readonly SqlServerCompiler Compiler = new SqlServerCompiler();
        private List<Customer> _customers = new();

        [Params(10, 100, 1000)]
        public int BatchSize { get; set; }

        [GlobalSetup]
        public void Setup()
        {
            _customers = Enumerable.Range(1, BatchSize).Select(i => new Customer
            {
                Id = i,
                Name = $"Customer {i}",
                Email = $"customer{i}@example.com",
                IsActive = i % 2 == 0
            }).ToList();
        }

        [Benchmark]
        public string SqlBuilder_BulkInsert()
        {
            var query = new InsertQuery<Customer>().Bulk(_customers);
            return query.Build(Compiler).Sql;
        }

        [Benchmark]
        public string SqlBuilder_BulkUpdate()
        {
            var ids = _customers.Select(c => c.Id).ToList();
            var query = Sql.Update<Customer>()
                .Set(c => c.IsActive, true)
                .Where(c => ids.Contains(c.Id));
            return query.Build(Compiler).Sql;
        }

        [Benchmark]
        public string SqlBuilder_BulkDelete()
        {
            var ids = _customers.Select(c => c.Id).ToList();
            var query = Sql.Delete<Customer>().Where(c => ids.Contains(c.Id));
            return query.Build(Compiler).Sql;
        }
    }
}

