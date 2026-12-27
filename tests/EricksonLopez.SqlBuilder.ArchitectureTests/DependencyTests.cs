// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using ArchUnitNET.Domain;
using ArchUnitNET.Loader;
using ArchUnitNET.xUnit;
using AwesomeAssertions;
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.Analyzers;
using EricksonLopez.SqlBuilder.Aot;
using EricksonLopez.SqlBuilder.Dapper;
using EricksonLopez.SqlBuilder.Dapper.Aot;
using EricksonLopez.SqlBuilder.MariaDb;
using EricksonLopez.SqlBuilder.MySql;
using EricksonLopez.SqlBuilder.OpenTelemetry;
using EricksonLopez.SqlBuilder.Oracle;
using EricksonLopez.SqlBuilder.Pagination;
using EricksonLopez.SqlBuilder.PostgreSql;
using EricksonLopez.SqlBuilder.SourceGenerators;
using EricksonLopez.SqlBuilder.Sqlite;
using EricksonLopez.SqlBuilder.SqlServer;
using EricksonLopez.SqlBuilder.Testing;
using Xunit;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace EricksonLopez.SqlBuilder.ArchitectureTests;

public class DependencyTests
{
    private static readonly System.Reflection.Assembly[] AllSixteenSrcAssemblies =
    {
        typeof(ISqlQuery).Assembly,                    // 1. Abstractions
        typeof(SqlCompilerBase).Assembly,              // 2. SqlBuilder (Core)
        typeof(SqlServerCompiler).Assembly,            // 3. SqlServer
        typeof(PostgreSqlCompiler).Assembly,           // 4. PostgreSql
        typeof(MySqlCompiler).Assembly,                // 5. MySql
        typeof(MariaDbCompiler).Assembly,              // 6. MariaDb
        typeof(SqliteCompiler).Assembly,               // 7. Sqlite
        typeof(OracleCompiler).Assembly,               // 8. Oracle
        typeof(AotQueryExecutor).Assembly,             // 9. Aot
        typeof(DapperExtensions).Assembly,             // 10. Dapper
        typeof(AotDapperExtensions).Assembly,          // 11. Dapper.Aot
        typeof(SqlBuilderPaginationExtensions).Assembly,// 12. Pagination
        typeof(SqlBuilderInstrumentation).Assembly,    // 13. OpenTelemetry
        typeof(SqlEntityGenerator).Assembly,           // 14. SourceGenerators
        typeof(DeleteWithoutWhereAnalyzer).Assembly,   // 15. Analyzers
        typeof(MockSqlCompiler).Assembly               // 16. Testing
    };

    private static readonly Architecture Architecture = new ArchLoader()
        .LoadAssemblies(AllSixteenSrcAssemblies)
        .Build();

    private readonly IObjectProvider<IType> _abstractionsLayer =
        Types().That().ResideInAssembly(typeof(ISqlQuery).Assembly).As("Abstractions Layer");

    private readonly IObjectProvider<IType> _coreLayer =
        Types().That().ResideInAssembly(typeof(SqlCompilerBase).Assembly).As("Core Layer");

    private readonly IObjectProvider<IType> _dialectLayers =
        Types().That().ResideInAssembly(
            typeof(SqlServerCompiler).Assembly,
            typeof(PostgreSqlCompiler).Assembly,
            typeof(MySqlCompiler).Assembly,
            typeof(MariaDbCompiler).Assembly,
            typeof(SqliteCompiler).Assembly,
            typeof(OracleCompiler).Assembly).As("Dialect Layers");

    private readonly IObjectProvider<IType> _adapterAndToolingLayers =
        Types().That().ResideInAssembly(
            typeof(AotQueryExecutor).Assembly,
            typeof(DapperExtensions).Assembly,
            typeof(AotDapperExtensions).Assembly,
            typeof(SqlBuilderPaginationExtensions).Assembly,
            typeof(SqlBuilderInstrumentation).Assembly,
            typeof(SqlEntityGenerator).Assembly,
            typeof(DeleteWithoutWhereAnalyzer).Assembly,
            typeof(MockSqlCompiler).Assembly).As("Adapter & Tooling Layers");

    [Fact]
    public void ArchitectureSuite_SolutionAssemblies_LoadsAllSixteenSrcAssemblies()
    {
        AllSixteenSrcAssemblies.Distinct().Should().HaveCount(16);
    }

    [Fact]
    public void CoreLayer_ShouldNotDependOn_DialectOrAdapterLayers()
    {
        Classes().That().Are(_coreLayer)
            .Should().NotDependOnAny(_dialectLayers).WithoutRequiringPositiveResults()
            .Check(Architecture);

        Classes().That().Are(_coreLayer)
            .Should().NotDependOnAny(_adapterAndToolingLayers).WithoutRequiringPositiveResults()
            .Check(Architecture);
    }

    [Fact]
    public void AbstractionsLayer_ShouldNotDependOn_CoreDialectOrAdapterLayers()
    {
        Classes().That().Are(_abstractionsLayer)
            .Should().NotDependOnAny(_coreLayer).WithoutRequiringPositiveResults()
            .Check(Architecture);

        Classes().That().Are(_abstractionsLayer)
            .Should().NotDependOnAny(_dialectLayers).WithoutRequiringPositiveResults()
            .Check(Architecture);

        Classes().That().Are(_abstractionsLayer)
            .Should().NotDependOnAny(_adapterAndToolingLayers).WithoutRequiringPositiveResults()
            .Check(Architecture);
    }

    [Fact]
    public void CoreAndAbstractions_ShouldNotDependOn_ConcreteAdoNetDriversOrOrms()
    {
        string[] forbiddenPrefixes =
        {
            "Dapper",
            "Microsoft.EntityFrameworkCore",
            "Microsoft.Data.SqlClient",
            "Microsoft.Data.Sqlite",
            "Npgsql",
            "MySqlConnector",
            "Oracle.ManagedDataAccess",
            "OpenTelemetry",
            "EricksonLopez.Pagination"
        };

        foreach (var asm in new[] { typeof(ISqlQuery).Assembly, typeof(SqlCompilerBase).Assembly })
        {
            var violations = FindForbiddenDependencies(asm, forbiddenPrefixes);

            violations.Should().BeEmpty(
                $"{asm.GetName().Name} must never depend on concrete drivers, Dapper, OTel, or Pagination (violations: {string.Join(", ", violations)})");
        }
    }

    [Fact]
    public void AotAndDapperAot_ShouldNotDependOn_DapperOrReflectionEmit()
    {
        foreach (var asm in new[] { typeof(AotQueryExecutor).Assembly, typeof(AotDapperExtensions).Assembly })
        {
            var violations = FindForbiddenDependencies(asm, "Dapper", "System.Reflection.Emit");

            violations.Should().BeEmpty(
                $"{asm.GetName().Name} must remain reflection-emit-free and Dapper-free (violations: {string.Join(", ", violations)})");
        }
    }

    [Fact]
    public void IndependentDialects_ShouldNotCrossDepend_ExceptDocumentedMariaDbOnMySql()
    {
        var isolatedDialects = new (System.Reflection.Assembly Asm, string[] Forbidden)[]
        {
            (typeof(PostgreSqlCompiler).Assembly, new[] { "EricksonLopez.SqlBuilder.SqlServer", "EricksonLopez.SqlBuilder.MySql", "EricksonLopez.SqlBuilder.MariaDb", "EricksonLopez.SqlBuilder.Sqlite", "EricksonLopez.SqlBuilder.Oracle" }),
            (typeof(SqlServerCompiler).Assembly,  new[] { "EricksonLopez.SqlBuilder.PostgreSql", "EricksonLopez.SqlBuilder.MySql", "EricksonLopez.SqlBuilder.MariaDb", "EricksonLopez.SqlBuilder.Sqlite", "EricksonLopez.SqlBuilder.Oracle" }),
            (typeof(MySqlCompiler).Assembly,      new[] { "EricksonLopez.SqlBuilder.PostgreSql", "EricksonLopez.SqlBuilder.SqlServer", "EricksonLopez.SqlBuilder.MariaDb", "EricksonLopez.SqlBuilder.Sqlite", "EricksonLopez.SqlBuilder.Oracle" }),
            (typeof(SqliteCompiler).Assembly,     new[] { "EricksonLopez.SqlBuilder.PostgreSql", "EricksonLopez.SqlBuilder.SqlServer", "EricksonLopez.SqlBuilder.MySql", "EricksonLopez.SqlBuilder.MariaDb", "EricksonLopez.SqlBuilder.Oracle" }),
            (typeof(OracleCompiler).Assembly,     new[] { "EricksonLopez.SqlBuilder.PostgreSql", "EricksonLopez.SqlBuilder.SqlServer", "EricksonLopez.SqlBuilder.MySql", "EricksonLopez.SqlBuilder.MariaDb", "EricksonLopez.SqlBuilder.Sqlite" }),
            (typeof(MariaDbCompiler).Assembly,    new[] { "EricksonLopez.SqlBuilder.PostgreSql", "EricksonLopez.SqlBuilder.SqlServer", "EricksonLopez.SqlBuilder.Sqlite", "EricksonLopez.SqlBuilder.Oracle" })
        };

        foreach (var (asm, forbidden) in isolatedDialects)
        {
            var violations = FindForbiddenDependencies(asm, forbidden);

            violations.Should().BeEmpty(
                $"{asm.GetName().Name} violated Pay-for-Play dialect isolation (violations: {string.Join(", ", violations)})");
        }
    }

    private static IReadOnlyList<string> FindForbiddenDependencies(
        System.Reflection.Assembly assembly,
        params string[] forbiddenPrefixes)
    {
        var violations = new HashSet<string>(StringComparer.Ordinal);

        // 1. Direct AssemblyName manifest references via System.Reflection
        foreach (AssemblyName referencedAssembly in assembly.GetReferencedAssemblies())
        {
            if (MatchesAnyPrefix(referencedAssembly.Name, forbiddenPrefixes))
            {
                violations.Add($"AssemblyRef:{referencedAssembly.Name}");
            }
        }

        // 2. Full PE metadata table inspection (AssemblyReferences + TypeReferences across all IL instructions)
        if (!string.IsNullOrEmpty(assembly.Location) && File.Exists(assembly.Location))
        {
            using FileStream peStream = File.OpenRead(assembly.Location);
            using PEReader peReader = new(peStream);
            if (peReader.HasMetadata)
            {
                MetadataReader metadataReader = peReader.GetMetadataReader();

                foreach (AssemblyReferenceHandle asmRefHandle in metadataReader.AssemblyReferences)
                {
                    AssemblyReference asmRef = metadataReader.GetAssemblyReference(asmRefHandle);
                    string asmName = metadataReader.GetString(asmRef.Name);
                    if (MatchesAnyPrefix(asmName, forbiddenPrefixes))
                    {
                        violations.Add($"MetadataAssemblyRef:{asmName}");
                    }
                }

                foreach (TypeReferenceHandle typeRefHandle in metadataReader.TypeReferences)
                {
                    TypeReference typeRef = metadataReader.GetTypeReference(typeRefHandle);
                    string ns = metadataReader.GetString(typeRef.Namespace);
                    string name = metadataReader.GetString(typeRef.Name);
                    string fullName = string.IsNullOrEmpty(ns) ? name : $"{ns}.{name}";

                    if (MatchesAnyPrefix(ns, forbiddenPrefixes) || MatchesAnyPrefix(fullName, forbiddenPrefixes))
                    {
                        violations.Add($"MetadataTypeRef:{fullName}");
                    }
                }
            }
        }

        // 3. Reflected type hierarchy, members, signatures, custom attributes, and method body locals/clauses
        const BindingFlags DeclaredAll =
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

        var visitedTypes = new HashSet<System.Type>();

        foreach (System.Type definedType in assembly.GetTypes())
        {
            InspectCustomAttributes(definedType.GetCustomAttributesData(), definedType.FullName ?? definedType.Name, forbiddenPrefixes, visitedTypes, violations);

            if (definedType.BaseType is not null)
            {
                InspectReferencedType(definedType.BaseType, definedType.FullName ?? definedType.Name, forbiddenPrefixes, visitedTypes, violations);
            }

            foreach (System.Type iface in definedType.GetInterfaces())
            {
                InspectReferencedType(iface, definedType.FullName ?? definedType.Name, forbiddenPrefixes, visitedTypes, violations);
            }

            if (definedType.IsGenericTypeDefinition)
            {
                foreach (System.Type genericParam in definedType.GetGenericArguments())
                {
                    foreach (System.Type constraint in genericParam.GetGenericParameterConstraints())
                    {
                        InspectReferencedType(constraint, definedType.FullName ?? definedType.Name, forbiddenPrefixes, visitedTypes, violations);
                    }
                }
            }

            foreach (FieldInfo field in definedType.GetFields(DeclaredAll))
            {
                string owner = $"{definedType.FullName}.{field.Name}";
                InspectReferencedType(field.FieldType, owner, forbiddenPrefixes, visitedTypes, violations);
                InspectCustomAttributes(field.GetCustomAttributesData(), owner, forbiddenPrefixes, visitedTypes, violations);
            }

            foreach (PropertyInfo property in definedType.GetProperties(DeclaredAll))
            {
                string owner = $"{definedType.FullName}.{property.Name}";
                InspectReferencedType(property.PropertyType, owner, forbiddenPrefixes, visitedTypes, violations);
                InspectCustomAttributes(property.GetCustomAttributesData(), owner, forbiddenPrefixes, visitedTypes, violations);
            }

            foreach (EventInfo evt in definedType.GetEvents(DeclaredAll))
            {
                string owner = $"{definedType.FullName}.{evt.Name}";
                if (evt.EventHandlerType is not null)
                {
                    InspectReferencedType(evt.EventHandlerType, owner, forbiddenPrefixes, visitedTypes, violations);
                }
                InspectCustomAttributes(evt.GetCustomAttributesData(), owner, forbiddenPrefixes, visitedTypes, violations);
            }

            foreach (ConstructorInfo ctor in definedType.GetConstructors(DeclaredAll))
            {
                InspectMethodBase(ctor, $"{definedType.FullName}..ctor", forbiddenPrefixes, visitedTypes, violations);
            }

            foreach (MethodInfo method in definedType.GetMethods(DeclaredAll))
            {
                string owner = $"{definedType.FullName}.{method.Name}";
                InspectReferencedType(method.ReturnType, owner, forbiddenPrefixes, visitedTypes, violations);
                InspectCustomAttributes(method.ReturnParameter.GetCustomAttributesData(), owner, forbiddenPrefixes, visitedTypes, violations);
                if (method.IsGenericMethodDefinition)
                {
                    foreach (System.Type genericParam in method.GetGenericArguments())
                    {
                        foreach (System.Type constraint in genericParam.GetGenericParameterConstraints())
                        {
                            InspectReferencedType(constraint, owner, forbiddenPrefixes, visitedTypes, violations);
                        }
                    }
                }
                InspectMethodBase(method, owner, forbiddenPrefixes, visitedTypes, violations);
            }
        }

        return violations.OrderBy(v => v, StringComparer.Ordinal).ToArray();
    }

    private static void InspectMethodBase(
        MethodBase methodBase,
        string owner,
        string[] forbiddenPrefixes,
        HashSet<System.Type> visitedTypes,
        HashSet<string> violations)
    {
        InspectCustomAttributes(methodBase.GetCustomAttributesData(), owner, forbiddenPrefixes, visitedTypes, violations);

        foreach (ParameterInfo parameter in methodBase.GetParameters())
        {
            InspectReferencedType(parameter.ParameterType, owner, forbiddenPrefixes, visitedTypes, violations);
            InspectCustomAttributes(parameter.GetCustomAttributesData(), owner, forbiddenPrefixes, visitedTypes, violations);
        }

        MethodBody? body = methodBase.GetMethodBody();
        if (body is not null)
        {
            foreach (LocalVariableInfo local in body.LocalVariables)
            {
                InspectReferencedType(local.LocalType, owner, forbiddenPrefixes, visitedTypes, violations);
            }

            foreach (ExceptionHandlingClause clause in body.ExceptionHandlingClauses)
            {
                if (clause.Flags == ExceptionHandlingClauseOptions.Clause && clause.CatchType is not null)
                {
                    InspectReferencedType(clause.CatchType, owner, forbiddenPrefixes, visitedTypes, violations);
                }
            }
        }
    }

    private static void InspectCustomAttributes(
        IList<CustomAttributeData> attributes,
        string owner,
        string[] forbiddenPrefixes,
        HashSet<System.Type> visitedTypes,
        HashSet<string> violations)
    {
        foreach (CustomAttributeData attr in attributes)
        {
            InspectReferencedType(attr.AttributeType, owner, forbiddenPrefixes, visitedTypes, violations);

            foreach (CustomAttributeTypedArgument ctorArg in attr.ConstructorArguments)
            {
                InspectAttributeArgument(ctorArg, owner, forbiddenPrefixes, visitedTypes, violations);
            }

            foreach (CustomAttributeNamedArgument namedArg in attr.NamedArguments)
            {
                InspectAttributeArgument(namedArg.TypedValue, owner, forbiddenPrefixes, visitedTypes, violations);
            }
        }
    }

    private static void InspectAttributeArgument(
        CustomAttributeTypedArgument argument,
        string owner,
        string[] forbiddenPrefixes,
        HashSet<System.Type> visitedTypes,
        HashSet<string> violations)
    {
        InspectReferencedType(argument.ArgumentType, owner, forbiddenPrefixes, visitedTypes, violations);

        if (argument.Value is System.Type typeValue)
        {
            InspectReferencedType(typeValue, owner, forbiddenPrefixes, visitedTypes, violations);
        }
        else if (argument.Value is IReadOnlyCollection<CustomAttributeTypedArgument> nestedArgs)
        {
            foreach (CustomAttributeTypedArgument nested in nestedArgs)
            {
                InspectAttributeArgument(nested, owner, forbiddenPrefixes, visitedTypes, violations);
            }
        }
    }

    private static void InspectReferencedType(
        System.Type type,
        string owner,
        string[] forbiddenPrefixes,
        HashSet<System.Type> visitedTypes,
        HashSet<string> violations)
    {
        if (type.IsByRef || type.IsPointer || type.IsArray)
        {
            System.Type? elementType = type.GetElementType();
            if (elementType is not null)
            {
                InspectReferencedType(elementType, owner, forbiddenPrefixes, visitedTypes, violations);
            }
            return;
        }

        if (type.IsGenericParameter)
        {
            return;
        }

        if (type.IsGenericType)
        {
            foreach (System.Type genericArg in type.GetGenericArguments())
            {
                InspectReferencedType(genericArg, owner, forbiddenPrefixes, visitedTypes, violations);
            }
        }

        System.Type definition = type.IsGenericType ? type.GetGenericTypeDefinition() : type;
        if (!visitedTypes.Add(definition))
        {
            string? cachedAsmName = definition.Assembly.GetName().Name;
            if (MatchesAnyPrefix(cachedAsmName, forbiddenPrefixes) ||
                MatchesAnyPrefix(definition.Namespace, forbiddenPrefixes) ||
                MatchesAnyPrefix(definition.FullName, forbiddenPrefixes))
            {
                violations.Add($"{owner}->{definition.FullName ?? definition.Name}");
            }
            return;
        }

        string? asmName = definition.Assembly.GetName().Name;
        if (MatchesAnyPrefix(asmName, forbiddenPrefixes) ||
            MatchesAnyPrefix(definition.Namespace, forbiddenPrefixes) ||
            MatchesAnyPrefix(definition.FullName, forbiddenPrefixes))
        {
            violations.Add($"{owner}->{definition.FullName ?? definition.Name}");
        }
    }

    private static bool MatchesAnyPrefix(string? candidate, string[] forbiddenPrefixes)
    {
        if (string.IsNullOrEmpty(candidate))
        {
            return false;
        }

        for (int i = 0; i < forbiddenPrefixes.Length; i++)
        {
            string prefix = forbiddenPrefixes[i];
            if (candidate.Equals(prefix, StringComparison.Ordinal) ||
                (candidate.Length > prefix.Length &&
                 candidate[prefix.Length] == '.' &&
                 candidate.StartsWith(prefix, StringComparison.Ordinal)))
            {
                return true;
            }
        }

        return false;
    }
}



