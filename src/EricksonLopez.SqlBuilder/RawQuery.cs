// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using EricksonLopez.Result;
using EricksonLopez.SqlBuilder.Abstractions;

namespace EricksonLopez.SqlBuilder;

/// <summary>
/// Represents a raw SQL query that is always fully parameterized.
/// Unlike Dapper's raw string approach, <see cref="RawQuery"/> never accepts
/// string concatenation and enforces NativeAOT-safe parameter passing.
/// </summary>
public sealed record RawQuery : ISqlQuery
{
    /// <summary>
    /// Gets the optional tag associated with this query for diagnostics or interception.
    /// </summary>
    public string? Tag { get; init; }

    /// <summary>
    /// Creates a new <see cref="RawQuery"/> with the specified diagnostic tag.
    /// </summary>
    /// <param name="tag">The diagnostic tag to associate with the query.</param>
    /// <returns>A new query instance containing the applied tag.</returns>
    public RawQuery WithTag(string tag) => this with { Tag = tag };

    /// <summary>
    /// Gets the parameterized SQL command text.
    /// </summary>
    public string RawSql { get; }

    /// <summary>
    /// Gets the parameters associated with this query.
    /// </summary>
    public object? Parameters { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="RawQuery"/> class from a compile-time interpolated SQL expression.
    /// </summary>
    /// <param name="sql">The interpolated SQL handler containing parameterized values.</param>
    /// <exception cref="ArgumentException">The resulting SQL command text is empty or whitespace.</exception>
    public RawQuery(SqlInterpolatedStringHandler sql)
    {
        var (builtSql, parameters) = sql.Build();
        if (string.IsNullOrWhiteSpace(builtSql))
        {
            throw new ArgumentException("SQL cannot be empty", nameof(sql));
        }

        RawSql = builtSql;
        Parameters = parameters;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="RawQuery"/> class from an interpolated SQL string.
    /// </summary>
    /// <param name="sql">The formattable SQL string containing parameter placeholders and values.</param>
    /// <exception cref="ArgumentNullException"><paramref name="sql"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="sql"/> contains malformed or out-of-range format placeholders.</exception>
    /// <example>
    /// <code>
    /// int minAge = 18;
    /// string status = "Active";
    /// var q = new RawQuery($"SELECT * FROM users WHERE age &gt;= {minAge} AND status = {status}");
    /// // SQL: SELECT * FROM users WHERE age >= @p0 AND status = @p1
    /// </code>
    /// </example>
    public RawQuery(FormattableString sql)
    {
        ArgumentNullException.ThrowIfNull(sql);
        var args = sql.GetArguments();
        RawSql = RewriteFormattableFormat(sql.Format, args.Length);
        var dict = new Dictionary<string, object?>(args.Length);
        for (int i = 0; i < args.Length; i++)
        {
            dict[$"@p{i}"] = args[i];
        }
        Parameters = dict;
    }

    internal static string RewriteFormattableFormat(string format, int argCount)
    {
        var sb = new System.Text.StringBuilder(format.Length + (argCount * 2));
        int len = format.Length;
        int i = 0;
        while (i < len)
        {
            char c = format[i];
            if (c == '{')
            {
                if (i + 1 < len && format[i + 1] == '{')
                {
                    sb.Append('{');
                    i += 2;
                    continue;
                }

                int close = format.IndexOf('}', i + 1);
                if (close < 0)
                {
                    throw new FormatException("Unclosed placeholder brace '{' in FormattableString SQL.");
                }

                int tokenEnd = close;
                int colon = format.IndexOf(':', i + 1, close - i - 1);
                int comma = format.IndexOf(',', i + 1, close - i - 1);
                if (colon >= 0 && (comma < 0 || colon < comma))
                {
                    tokenEnd = colon;
                }
                else if (comma >= 0)
                {
                    tokenEnd = comma;
                }

                var indexSpan = format.AsSpan(i + 1, tokenEnd - i - 1).Trim();
                if (!int.TryParse(indexSpan, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int argIndex) ||
                    argIndex < 0 || argIndex >= argCount)
                {
                    throw new FormatException($"Invalid FormattableString argument index '{indexSpan.ToString()}' for {argCount} argument(s).");
                }

                sb.Append("@p").Append(argIndex.ToString(System.Globalization.CultureInfo.InvariantCulture));
                i = close + 1;
            }
            else if (c == '}')
            {
                if (i + 1 < len && format[i + 1] == '}')
                {
                    sb.Append('}');
                    i += 2;
                    continue;
                }

                throw new FormatException("Unescaped closing brace '}' in FormattableString SQL.");
            }
            else
            {
                sb.Append(c);
                i++;
            }
        }

        return sb.ToString();
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="RawQuery"/> class from a SQL string and parameter collection.
    /// </summary>
    /// <param name="sql">The parameterized SQL string.</param>
    /// <param name="parameters">The parameter values container.</param>
    /// <exception cref="ArgumentException"><paramref name="sql"/> is empty or whitespace.</exception>
    /// <exception cref="InvalidOperationException">Entity column count does not match value count.</exception>
    /// <exception cref="NotSupportedException"><paramref name="parameters"/> uses reflection or an unsupported format.</exception>
    public RawQuery(string sql, object? parameters = null)
    {
        if (string.IsNullOrWhiteSpace(sql))
        {
            throw new ArgumentException("SQL cannot be empty", nameof(sql));
        }

        RawSql = sql;

        if (parameters == null)
        {
            Parameters = new Dictionary<string, object?>();
        }
        else if (parameters is IReadOnlyDictionary<string, object?> readOnlyDict)
        {
            Parameters = readOnlyDict;
        }
        else if (parameters is IDictionary<string, object?> dict)
        {
            Parameters = new Dictionary<string, object?>(dict);
        }
        else if (parameters is EricksonLopez.SqlBuilder.Annotations.ISqlEntity sqlEntity)
        {
            var cols = sqlEntity.GetColumnNames();
            var vals = sqlEntity.GetValues();

            if (cols.Length != vals.Length)
            {
                throw new InvalidOperationException($"Entity metadata mismatch: GetColumnNames() returned {cols.Length} items, but GetValues() returned {vals.Length}. They must match.");
            }

            var map = new Dictionary<string, object?>(cols.Length);
            for (int i = 0; i < cols.Length; i++)
            {
                map[cols[i]] = vals[i];
            }
            Parameters = map;
        }
        else if (parameters is IEnumerable<KeyValuePair<string, object?>> kvpEnum)
        {
            var map = new Dictionary<string, object?>();
            foreach (var kvp in kvpEnum)
            {
                map[kvp.Key] = kvp.Value;
            }
            Parameters = map;
        }
        else
        {
            throw new NotSupportedException($"Passing untyped object '{parameters.GetType().Name}' via Reflection is not NativeAOT compliant. Use FormattableString ($'...'), Dictionary<string, object?>, or [SqlEntity] instead.");
        }
    }

    /// <summary>
    /// Compiles the raw query into an executable SQL string and its parameters.
    /// </summary>
    /// <param name="compiler">The SQL compiler specific to the target database provider.</param>
    /// <returns>The compiled SQL result.</returns>
    [RequiresDynamicCode("SQL expression compilation uses dynamic code generation when evaluating typed LINQ expressions. Use Sql.Raw() for NativeAOT strict paths.")]
    [RequiresUnreferencedCode("SQL expression compilation accesses member metadata that may be trimmed. Use Sql.Raw() for NativeAOT strict paths.")]
    public SqlResult Build(ISqlCompiler compiler) => compiler.Compile(this);
}




