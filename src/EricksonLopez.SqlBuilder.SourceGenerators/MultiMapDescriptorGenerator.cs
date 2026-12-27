// Copyright © Erickson Lopez. MIT License.
using System;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace EricksonLopez.SqlBuilder.SourceGenerators;

/// <summary>
/// Generates compile-time multi-map metadata methods for entity types annotated with <c>[SqlEntity]</c>.
/// For each entity, emits a <c>GetMultiMapReaderFactory()</c> static method that returns a
/// <c>Func&lt;System.Data.IDataReader, object&gt;</c> — a reflection-free factory for NativeAOT
/// and stream reader execution paths.
/// </summary>
[Generator]
public class MultiMapDescriptorGenerator : IIncrementalGenerator
{
    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var entityProvider = context.SyntaxProvider
            .ForAttributeWithMetadataName(
                "EricksonLopez.SqlBuilder.Annotations.SqlEntityAttribute",
                predicate: static (node, _) => node is TypeDeclarationSyntax,
                transform: static (ctx, _) =>
                {
                    if (ctx.TargetSymbol is not INamedTypeSymbol symbol)
                    {
                        return null;
                    }

                    var isPartial = ((TypeDeclarationSyntax)ctx.TargetNode).Modifiers
                        .Any(m => m.IsKind(SyntaxKind.PartialKeyword));

                    var namespaceName = symbol.ContainingNamespace.IsGlobalNamespace
                        ? string.Empty
                        : symbol.ContainingNamespace.ToDisplayString();

                    return new MultiMapEntityModel(
                        symbol.Name,
                        namespaceName,
                        symbol.IsRecord,
                        symbol.TypeKind == TypeKind.Struct,
                        isPartial);
                })
            .Where(static x => x is not null);

        context.RegisterSourceOutput(entityProvider, static (ctx, model) =>
        {
            if (model is null || !model.IsPartial)
            {
                return;
            }

            var source = EmitDescriptor(model);
            ctx.AddSource($"{model.ClassName}_MultiMapDescriptor.g.cs", SourceText.From(source, Encoding.UTF8));
        });
    }

    private static string EmitDescriptor(MultiMapEntityModel model)
    {
        var className = model.ClassName;
        var namespaceName = model.NamespaceName;
        var hasNamespace = !string.IsNullOrEmpty(namespaceName);
        var typeKeyword = model.IsRecord
            ? (model.IsStruct ? "record struct" : "record")
            : (model.IsStruct ? "struct" : "class");

        var sb = new StringBuilder(2048);
        sb.AppendLine("#nullable enable");
        if (hasNamespace)
        {
            sb.Append("namespace ").AppendLine(namespaceName);
            sb.AppendLine("{");
        }

        sb.AppendLine("    // NativeAOT multi-map support for this entity (generated).");
        sb.Append("    partial ").Append(typeKeyword).Append(' ').AppendLine(className);
        sb.AppendLine("    {");

        // GetMultiMapReaderFactory: returns a Func<IDataReader, object> — no cross-package reference needed
        sb.AppendLine("        /// <summary>");
        sb.AppendLine("        /// Returns a compile-time-generated factory that maps an <see cref=\"System.Data.IDataReader\"/>");
        sb.Append("        /// row to a boxed <see cref=\"").Append(className).AppendLine("\"/> instance, with no reflection.");
        sb.AppendLine("        /// Suitable for NativeAOT and custom multi-entity reader pipelines without reflection.");
        sb.AppendLine("        /// </summary>");
        sb.AppendLine("        /// <returns>A delegate that hydrates a boxed entity instance from an <see cref=\"System.Data.IDataReader\"/> row.</returns>");
        sb.AppendLine("        [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]");
        sb.AppendLine("        public static System.Func<System.Data.IDataReader, object> GetMultiMapReaderFactory()");
        sb.AppendLine("        {");
        sb.AppendLine("            var parser = new Parser();");
        sb.AppendLine("            return reader => parser.Parse(reader);");
        sb.AppendLine("        }");
        sb.AppendLine();
        // Typed version
        sb.AppendLine("        /// <summary>Returns a typed reader factory for mapping rows without reflection.</summary>");
        sb.Append("        /// <returns>A delegate that hydrates a <see cref=\"").Append(className).AppendLine("\"/> instance from an <see cref=\"System.Data.IDataReader\"/> row.</returns>");
        sb.AppendLine("        [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]");
        sb.Append("        public static System.Func<System.Data.IDataReader, ").Append(className).AppendLine("> GetTypedReaderFactory()");
        sb.AppendLine("        {");
        sb.AppendLine("            var parser = new Parser();");
        sb.AppendLine("            return parser.Parse;");
        sb.AppendLine("        }");

        sb.AppendLine("    }");
        if (hasNamespace)
        {
            sb.AppendLine("}");
        }

        return sb.ToString();
    }
}




