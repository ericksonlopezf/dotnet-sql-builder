// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.SqlBuilder.Abstractions;
using EricksonLopez.SqlBuilder.Abstractions.Nodes;

namespace EricksonLopez.SqlBuilder;

/// <summary>
/// Provides extension methods for calculating deterministic query fingerprints.
/// </summary>
public static class SqlQueryFingerprintExtensions
{
    /// <summary>
    /// Computes a deterministic cryptographic fingerprint of the query's Abstract Syntax Tree (AST).
    /// </summary>
    /// <param name="query">The SQL query.</param>
    /// <returns>A SHA256 hexadecimal string representing the query structure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="query"/> is <see langword="null"/>.</exception>
    public static string GetFingerprint(this ISqlQuery query)
    {
        ArgumentNullException.ThrowIfNull(query);
        using var fingerprinter = new QueryFingerprinter();
        ContributeQueryStructure(query, fingerprinter);
        return fingerprinter.GetFingerprint();
    }

    private static void ContributeQueryStructure(ISqlQuery query, IQueryFingerprinter fingerprinter)
    {
        fingerprinter.Contribute(query.GetType());
        fingerprinter.Contribute(query.Tag);

        if (query is RawQuery rawQuery)
        {
            fingerprinter.Contribute(rawQuery.RawSql);
            if (rawQuery.Parameters is System.Collections.Generic.IReadOnlyDictionary<string, object?> roDict)
            {
                fingerprinter.Contribute(roDict.Count);
            }
            return;
        }

        if (query is IAstQuery astQuery)
        {
            var nodes = astQuery.Nodes;
            fingerprinter.Contribute(nodes.Count);
            for (int i = 0; i < nodes.Count; i++)
            {
                ContributeNodeStructure(nodes[i], fingerprinter);
            }
            return;
        }

        query.ContributeToFingerprint(fingerprinter);
    }

    private static void ContributeNodeStructure(ISqlNode node, IQueryFingerprinter fingerprinter)
    {
        node.ContributeToFingerprint(fingerprinter);

        switch (node)
        {
            case SetOperationNode setOp:
                fingerprinter.Contribute(setOp.Operation);
                ContributeQueryStructure(setOp.Query, fingerprinter);
                break;

            case ExistsWhereNode existsNode:
                fingerprinter.Contribute(existsNode.IsNot);
                fingerprinter.Contribute(existsNode.IsOr);
                ContributeQueryStructure(existsNode.Subquery, fingerprinter);
                break;

            case CteNode cteNode:
                fingerprinter.Contribute(cteNode.Name);
                fingerprinter.Contribute(cteNode.IsRecursive);
                fingerprinter.Contribute((int)cteNode.Materialization);
                ContributeQueryStructure(cteNode.Query, fingerprinter);
                break;

            case SubqueryFromNode subFrom:
                ContributeQueryStructure(subFrom.Query, fingerprinter);
                break;

            case SubqueryJoinNode subJoin:
                ContributeQueryStructure(subJoin.Subquery, fingerprinter);
                if (subJoin.ExpressionCondition != null)
                {
                    fingerprinter.Contribute(subJoin.ExpressionCondition.ToString());
                }
                break;

            case ScalarSubquerySelectNode scalarSub when scalarSub.Subquery != null:
                ContributeQueryStructure(scalarSub.Subquery, fingerprinter);
                break;

            case InsertSelectNode insSel:
                fingerprinter.Contribute(insSel.TableName);
                fingerprinter.Contribute(insSel.Columns?.Length ?? -1);
                if (insSel.Columns != null)
                {
                    foreach (var c in insSel.Columns) fingerprinter.Contribute(c);
                }
                ContributeQueryStructure(insSel.SelectQuery, fingerprinter);
                break;

            case OnConflictNode conflict:
                fingerprinter.Contribute(conflict.TargetColumns?.Length ?? -1);
                if (conflict.TargetColumns != null)
                {
                    foreach (var c in conflict.TargetColumns) fingerprinter.Contribute(c);
                }
                fingerprinter.Contribute(conflict.UpdateAction);
                fingerprinter.Contribute(conflict.UpdateExpression?.ToString());
                break;

            case CompositeCursorNode cursor:
                fingerprinter.Contribute(cursor.IsAfter);
                fingerprinter.Contribute(cursor.Keys?.Length ?? 0);
                if (cursor.Keys != null)
                {
                    foreach (var k in cursor.Keys)
                    {
                        fingerprinter.Contribute(k.ColumnName);
                        fingerprinter.Contribute(k.IsDescending);
                    }
                }
                break;

            case ConcurrencyTokenNode token:
                fingerprinter.Contribute(token.ColumnName);
                fingerprinter.Contribute(token.AutoIncrement);
                break;

            case ValuesNode vals:
                fingerprinter.Contribute(vals.ValuesSets.Count);
                if (vals.ValuesSets.Count > 0)
                {
                    fingerprinter.Contribute(vals.ValuesSets[0].Count);
                }
                break;

            case CaseNode caseNode:
                fingerprinter.Contribute(caseNode.Alias);
                fingerprinter.Contribute(caseNode.ElseSql);
                fingerprinter.Contribute(caseNode.Branches?.Length ?? 0);
                if (caseNode.Branches != null)
                {
                    foreach (var b in caseNode.Branches)
                    {
                        fingerprinter.Contribute(b.WhenSql);
                        fingerprinter.Contribute(b.ThenSql);
                    }
                }
                break;

            case WindowNode win:
                fingerprinter.Contribute(win.Name);
                fingerprinter.Contribute(win.PartitionBy?.Length ?? -1);
                if (win.PartitionBy != null)
                {
                    foreach (var p in win.PartitionBy) fingerprinter.Contribute(p);
                }
                fingerprinter.Contribute(win.OrderBy?.Length ?? -1);
                if (win.OrderBy != null)
                {
                    foreach (var o in win.OrderBy) fingerprinter.Contribute(o);
                }
                break;

            case WindowFunctionNode wf:
                fingerprinter.Contribute(wf.FunctionName);
                fingerprinter.Contribute(wf.ColumnName);
                fingerprinter.Contribute(wf.Alias);
                fingerprinter.Contribute(wf.FilterRaw);
                fingerprinter.Contribute(wf.FilterExpression?.ToString());
                break;

            case WindowPageNode wp:
                fingerprinter.Contribute(wp.OrderByColumn);
                fingerprinter.Contribute(wp.Descending);
                break;

            case GroupByNode grp:
                fingerprinter.Contribute(grp.Columns.Count);
                fingerprinter.Contribute(grp.Sets?.Count ?? -1);
                if (grp.Sets != null)
                {
                    foreach (var s in grp.Sets) fingerprinter.Contribute(s.Count);
                }
                break;
        }
    }
}




