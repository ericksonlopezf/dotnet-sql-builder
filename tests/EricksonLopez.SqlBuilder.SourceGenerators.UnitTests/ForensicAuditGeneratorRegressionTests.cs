// Copyright © Erickson Lopez. MIT License.
using System;
using System.Data;
using System.Linq;
using EricksonLopez.SqlBuilder.Annotations;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace EricksonLopez.SqlBuilder.SourceGenerators.Tests;

public class ForensicAuditGeneratorRegressionTests
{
    [Fact]
    public void ROSLYN003_008_BothGenerators_EmitCompilableCSharp_ForGlobalNamespaceAndPartialRecord()
    {
        var source = """
            using EricksonLopez.SqlBuilder.Annotations;

            [SqlEntity("global_items")]
            public partial class GlobalItem
            {
                public int Id { get; set; }
                public string Name { get; set; } = "";
            }

            namespace SampleDomain
            {
                [SqlEntity("record_items")]
                public partial record RecordItem
                {
                    public int Id { get; set; }
                    public string Title { get; set; } = "";
                }
            }
            """;

        var syntaxTree = CSharpSyntaxTree.ParseText(source);
        var references = AppDomain.CurrentDomain.GetAssemblies()
            .Where(a => !a.IsDynamic && !string.IsNullOrWhiteSpace(a.Location))
            .Select(a => MetadataReference.CreateFromFile(a.Location))
            .Cast<MetadataReference>()
            .Concat(new[]
            {
                MetadataReference.CreateFromFile(typeof(SqlEntityAttribute).Assembly.Location),
                MetadataReference.CreateFromFile(typeof(SelectQuery<>).Assembly.Location),
                MetadataReference.CreateFromFile(typeof(IDataReader).Assembly.Location)
            })
            .ToList();

        var compilation = CSharpCompilation.Create(
            assemblyName: "GeneratorCompileVerification",
            syntaxTrees: new[] { syntaxTree },
            references: references,
            options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            new SqlEntityGenerator(),
            new FilterGenerator(),
            new MultiMapDescriptorGenerator());

        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out var genDiagnostics);

        Assert.Empty(genDiagnostics.Where(d => d.Severity == DiagnosticSeverity.Error));
        var compileErrors = outputCompilation.GetDiagnostics()
            .Where(d => d.Severity == DiagnosticSeverity.Error)
            .Select(d => d.ToString())
            .ToList();

        Assert.Empty(compileErrors);
    }

    [Fact]
    public void ROSLYN008_MultiMapDescriptorGenerator_PreservesIncrementalCacheAcrossUnrelatedEdits()
    {
        var source1 = """
            using EricksonLopez.SqlBuilder.Annotations;
            namespace SampleDomain
            {
                [SqlEntity("users")]
                public partial class CachedUser { public int Id { get; set; } }
                public class Unrelated { public int X => 1; }
            }
            """;
        var source2 = source1.Replace("X => 1", "X => 2");

        var references = AppDomain.CurrentDomain.GetAssemblies()
            .Where(a => !a.IsDynamic && !string.IsNullOrWhiteSpace(a.Location))
            .Select(a => MetadataReference.CreateFromFile(a.Location))
            .Cast<MetadataReference>()
            .Append(MetadataReference.CreateFromFile(typeof(SqlEntityAttribute).Assembly.Location))
            .ToList();

        var comp1 = CSharpCompilation.Create("IncTest", new[] { CSharpSyntaxTree.ParseText(source1) }, references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var generator = new MultiMapDescriptorGenerator().AsSourceGenerator();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            generators: new[] { generator },
            driverOptions: new GeneratorDriverOptions(IncrementalGeneratorOutputKind.None, trackIncrementalGeneratorSteps: true));

        driver = driver.RunGenerators(comp1);

        var comp2 = CSharpCompilation.Create("IncTest", new[] { CSharpSyntaxTree.ParseText(source2) }, references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        driver = driver.RunGenerators(comp2);
        var result2 = driver.GetRunResult().Results.Single();

        // Output step must be Cached (never Modified) when an unrelated class changes!
        foreach (var (_, steps) in result2.TrackedOutputSteps)
        {
            foreach (var step in steps)
            {
                foreach (var (_, reason) in step.Outputs)
                {
                    Assert.Equal(IncrementalStepRunReason.Cached, reason);
                }
            }
        }
    }
}
