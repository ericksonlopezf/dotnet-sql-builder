// Copyright © Erickson Lopez. MIT License.
using System;
using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using Microsoft.CodeAnalysis.Diagnostics;
using NSubstitute;
using Xunit;

namespace EricksonLopez.SqlBuilder.Analyzers.Tests;

public class ForensicAuditAnalyzerRegressionTests
{
    [Fact]
    public async Task ROSLYN011_StringConcatenation_InRawHavingRawOrderByAndNewRawQuery_ReportsESQL002()
    {
        var code = @"
namespace TestNamespace
{
    public class RawQuery
    {
        public RawQuery(string sql) { }
    }

    public class Query
    {
        public Query RawHaving(string sql) => this;
        public Query RawOrderBy(string sql) => this;
    }

    public class TestClass
    {
        public void TestMethod(string input)
        {
            var q = new Query();
            q.RawHaving({|#0:""COUNT(*) > "" + input|});
            q.RawOrderBy({|#1:""name "" + input|});
            var rq = new RawQuery({|#2:""SELECT * FROM t WHERE x = "" + input|});
        }
    }
}";

        await VerifyCSFix.VerifyAnalyzerAsync(
            code,
            VerifyCSFix.Diagnostic("ESQL002").WithLocation(0),
            VerifyCSFix.Diagnostic("ESQL002").WithLocation(1),
            VerifyCSFix.Diagnostic("ESQL002").WithLocation(2));
    }

    [Fact]
    public async Task ROSLYN012_CodeFix_EscapesBracesInLiteralsAndParenthesizesConditionalExpressions()
    {
        var code = @"
namespace TestNamespace
{
    public class Query
    {
        public Query RawWhere(string sql) => this;
    }

    public class TestClass
    {
        public void TestMethod(bool flag, string a, string b)
        {
            var q = new Query();
            q.RawWhere({|#0:""payload = '{\""k\"":1}' AND x = "" + (flag ? a : b)|});
        }
    }
}";

        var fixedCode = @"
namespace TestNamespace
{
    public class Query
    {
        public Query RawWhere(string sql) => this;
    }

    public class TestClass
    {
        public void TestMethod(bool flag, string a, string b)
        {
            var q = new Query();
            q.RawWhere($""payload = '{{\""k\"":1}}' AND x = {(flag ? a : b)}"");
        }
    }
}";

        await VerifyCSFix.VerifyCodeFixAsync(
            code,
            new[] { VerifyCSFix.Diagnostic("ESQL002").WithLocation(0) },
            fixedCode);
    }

    [Fact]
    public async Task ROSLYN013_RemovedSqlMerge_StillReportsESQL026MigrationDiagnostic()
    {
        var code = @"
namespace EricksonLopez.SqlBuilder
{
    public static class Sql
    {
    }
}

namespace ConsumerApp
{
    using EricksonLopez.SqlBuilder;

    public class User { public int Id { get; set; } }

    public class Repo
    {
        public void Run()
        {
            {|#0:Sql.Merge<User>()|};
        }
    }
}";

        var test = new Microsoft.CodeAnalysis.CSharp.Testing.CSharpAnalyzerTest<MergeQueryAnalyzer, Microsoft.CodeAnalysis.Testing.DefaultVerifier>
        {
            TestCode = code,
            ReferenceAssemblies = Microsoft.CodeAnalysis.Testing.ReferenceAssemblies.Net.Net50,
            CompilerDiagnostics = Microsoft.CodeAnalysis.Testing.CompilerDiagnostics.None
        };
        test.ExpectedDiagnostics.Add(
            Microsoft.CodeAnalysis.CSharp.Testing.CSharpAnalyzerVerifier<MergeQueryAnalyzer, Microsoft.CodeAnalysis.Testing.DefaultVerifier>
                .Diagnostic("ESQL026")
                .WithLocation(0));

        await test.RunAsync();
    }

    [Fact]
    public void AllAnalyzers_SupportedDiagnosticsAndInitialize_ConfigureConcurrentExecutionGeneratedCodeNoneAndHelpLinkUri()
    {
        var analyzerTypes = typeof(CartesianJoinAnalyzer).Assembly
            .GetTypes()
            .Where(t => !t.IsAbstract && typeof(DiagnosticAnalyzer).IsAssignableFrom(t))
            .OrderBy(t => t.Name, StringComparer.Ordinal)
            .ToList();

        analyzerTypes.Should().HaveCountGreaterThanOrEqualTo(18);

        foreach (var analyzerType in analyzerTypes)
        {
            var analyzer = (DiagnosticAnalyzer)Activator.CreateInstance(analyzerType)!;
            analyzer.SupportedDiagnostics.Should().NotBeEmpty();

            foreach (var descriptor in analyzer.SupportedDiagnostics)
            {
                (descriptor.Id.StartsWith("ESQL", StringComparison.Ordinal) ||
                 descriptor.Id.StartsWith("ELSB", StringComparison.Ordinal) ||
                 descriptor.Id.StartsWith("SQL", StringComparison.Ordinal)).Should().BeTrue();
                descriptor.Title.ToString().Should().NotBeNullOrWhiteSpace();
                descriptor.MessageFormat.ToString().Should().NotBeNullOrWhiteSpace();
                descriptor.Description.ToString().Should().NotBeNullOrWhiteSpace();
                descriptor.HelpLinkUri.Should().StartWith("https://github.com/ericksonlopezf/dotnet-sql-builder/blob/main/docs/analyzers.md#");
            }

            var ctx = Substitute.For<AnalysisContext>();
            analyzer.Initialize(ctx);
            ctx.Received(1).ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            ctx.Received(1).EnableConcurrentExecution();
        }
    }

    [Fact]
    public async Task MergeQueryAnalyzer_UnresolvedMethodOnMergeQueryInstanceAndEmptyLiteralCodeFix_KillRemainingMutants()
    {
        var mergeInstanceCode = @"
namespace EricksonLopez.SqlBuilder
{
    public class MergeQuery<T>
    {
    }
}

namespace ConsumerApp
{
    using EricksonLopez.SqlBuilder;

    public class User { public int Id { get; set; } }

    public class Repo
    {
        public void Run(MergeQuery<User> mq)
        {
            {|#0:mq.Merge()|};
        }
    }
}";

        var mergeTest = new Microsoft.CodeAnalysis.CSharp.Testing.CSharpAnalyzerTest<MergeQueryAnalyzer, Microsoft.CodeAnalysis.Testing.DefaultVerifier>
        {
            TestCode = mergeInstanceCode,
            ReferenceAssemblies = Microsoft.CodeAnalysis.Testing.ReferenceAssemblies.Net.Net50,
            CompilerDiagnostics = Microsoft.CodeAnalysis.Testing.CompilerDiagnostics.None
        };
        mergeTest.ExpectedDiagnostics.Add(
            Microsoft.CodeAnalysis.CSharp.Testing.CSharpAnalyzerVerifier<MergeQueryAnalyzer, Microsoft.CodeAnalysis.Testing.DefaultVerifier>
                .Diagnostic("ESQL026")
                .WithLocation(0));
        await mergeTest.RunAsync();

        var emptyLiteralCode = @"
namespace TestNamespace
{
    public class Query
    {
        public Query RawWhere(string sql) => this;
    }

    public class TestClass
    {
        public void TestMethod(string input)
        {
            var q = new Query();
            q.RawWhere({|#0:"""" + input|});
        }
    }
}";

        var emptyLiteralFixed = @"
namespace TestNamespace
{
    public class Query
    {
        public Query RawWhere(string sql) => this;
    }

    public class TestClass
    {
        public void TestMethod(string input)
        {
            var q = new Query();
            q.RawWhere($""{input}"");
        }
    }
}";

        await VerifyCSFix.VerifyCodeFixAsync(
            emptyLiteralCode,
            new[] { VerifyCSFix.Diagnostic("ESQL002").WithLocation(0) },
            emptyLiteralFixed);
    }
}
