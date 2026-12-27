// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using EricksonLopez.SqlBuilder.Abstractions.Nodes;
using EricksonLopez.SqlBuilder.Builders;

namespace EricksonLopez.SqlBuilder.Oracle;

[RequiresDynamicCode("Oracle dialect compiler uses dynamic code generation when evaluating LINQ expressions. Use Sql.Raw() for strict NativeAOT paths.")]
[RequiresUnreferencedCode("Oracle dialect compiler accesses member metadata that may be trimmed. Use Sql.Raw() for strict NativeAOT paths.")]
internal class OracleVisitor : SqlCompilerVisitor
{
    public OracleVisitor(OracleCompiler compiler, CompilationContext context) : base(compiler, context)
    {
    }

    /// <inheritdoc />
    public override void Visit(FromNode node)
    {
        Context.Sql.Append(System.Globalization.CultureInfo.InvariantCulture, $"FROM {Escape(node.TableName)} ");
        if (!string.IsNullOrEmpty(node.Alias))
        {
            Context.Sql.Append(System.Globalization.CultureInfo.InvariantCulture, $"{Escape(node.Alias!)} ");
        }
    }

    /// <inheritdoc />
    public override void Visit(SubqueryFromNode node)
    {
        Context.Sql.Append("FROM (");
        var subResult = Compiler.Compile(node.Query, Context.Parameters);
        Context.Sql.Append(subResult.Sql);
        Context.Sql.Append(System.Globalization.CultureInfo.InvariantCulture, $") {Escape(node.Alias)} ");
    }

    /// <inheritdoc />
    public override void Visit(JoinNode node)
    {
        string joinStr = node.Type switch
        {
            JoinType.Inner => "INNER",
            JoinType.Left => "LEFT",
            JoinType.Right => "RIGHT",
            JoinType.Cross => "CROSS",
            JoinType.Full => "FULL",
            JoinType.CrossApply => "CROSS APPLY",
            JoinType.OuterApply => "OUTER APPLY",
            _ => node.Type.ToString().ToUpperInvariant()
        };

        Context.Sql.Append(System.Globalization.CultureInfo.InvariantCulture, $"{joinStr} JOIN {Escape(node.TableName)} ");
        if (!string.IsNullOrEmpty(node.Alias))
        {
            Context.Sql.Append(System.Globalization.CultureInfo.InvariantCulture, $"{Escape(node.Alias!)} ");
        }

        if (!string.IsNullOrEmpty(node.RawCondition))
        {
            Context.Sql.Append(System.Globalization.CultureInfo.InvariantCulture, $"ON {node.RawCondition} ");
        }
        else if (node.ExpressionCondition != null)
        {
            Context.Sql.Append("ON ");
            var parser = new SqlExpressionVisitor(Context.Sql, Context.Parameters, null);
            parser.Parse(node.ExpressionCondition);
            Context.Sql.Append(' ');
        }
    }

    /// <inheritdoc />
    public override void Visit(SubqueryJoinNode node)
    {
        var joinType = node.Type;
        bool isApply = joinType == JoinType.CrossApply || joinType == JoinType.OuterApply;

        if (isApply)
        {
            string applyKeyword = joinType == JoinType.CrossApply ? "CROSS APPLY" : "OUTER APPLY";
            Context.Sql.Append(applyKeyword).Append(" (");
        }
        else if (node.IsLateral)
        {
            string joinStr = joinType switch
            {
                JoinType.Inner => "INNER",
                JoinType.Left => "LEFT",
                JoinType.Right => "RIGHT",
                JoinType.Cross => "CROSS",
                JoinType.Full => "FULL",
                _ => joinType.ToString().ToUpperInvariant()
            };
            Context.Sql.Append(System.Globalization.CultureInfo.InvariantCulture, $"{joinStr} JOIN LATERAL (");
        }
        else
        {
            string joinStr = joinType switch
            {
                JoinType.Inner => "INNER",
                JoinType.Left => "LEFT",
                JoinType.Right => "RIGHT",
                JoinType.Cross => "CROSS",
                JoinType.Full => "FULL",
                _ => joinType.ToString().ToUpperInvariant()
            };
            Context.Sql.Append(System.Globalization.CultureInfo.InvariantCulture, $"{joinStr} JOIN (");
        }

        var sjResult = Compiler.Compile(node.Subquery, Context.Parameters);
        Context.Sql.Append(sjResult.Sql);
        Context.Sql.Append(") ").Append(Escape(node.Alias)).Append(' ');
        if (!string.IsNullOrEmpty(node.OnCondition))
        {
            Context.Sql.Append("ON ").Append(node.OnCondition).Append(' ');
        }
        else if (node.ExpressionCondition != null)
        {
            Context.Sql.Append("ON ");
            var parser = new SqlExpressionVisitor(Context.Sql, Context.Parameters, null);
            parser.Parse(node.ExpressionCondition);
            Context.Sql.Append(' ');
        }
    }

    /// <inheritdoc />
    public override void Visit(ReturningNode node)
    {
        if (node.Columns.Length == 0)
        {
            throw new NotSupportedException(
                "Oracle RETURNING clause requires explicit column names. " +
                "Use .Returning(\"col1\", \"col2\") instead of .Returning().");
        }

        Context.Sql.Append("RETURNING ");
        Context.Sql.Append(string.Join(", ", node.Columns.Select(c => Escape(c))));
        Context.Sql.Append(" INTO ");

        var outNames = new string[node.Columns.Length];
        for (int i = 0; i < node.Columns.Length; i++)
        {
            string cleanOutName = $"out_{node.Columns[i].ToLowerInvariant()}";
            Context.Parameters.AddNamed(cleanOutName, null);
            outNames[i] = $":{cleanOutName}";
        }

        Context.Sql.Append(string.Join(", ", outNames));
        Context.Sql.Append(' ');
    }

    /// <inheritdoc />
    public override void Visit(OnConflictNode node)
    {
        throw new NotSupportedException(
            "Oracle does not support ON CONFLICT syntax. " +
            "Use Sql.Raw() with a MERGE INTO statement instead.");
    }

    /// <inheritdoc />
    public override void Visit(WindowFunctionNode node)
    {
        if (node.FilterExpression != null || !string.IsNullOrEmpty(node.FilterRaw))
        {
            throw new NotSupportedException("Oracle does not support the FILTER (WHERE ...) clause on window functions. Use conditional aggregation with CASE expressions or Sql.Raw() instead.");
        }

        base.Visit(node);
    }
}
