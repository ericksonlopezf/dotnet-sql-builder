// Copyright © Erickson Lopez. MIT License.
using System;
using System.Linq;

namespace EricksonLopez.SqlBuilder.MySql;

/// <summary>
/// Provides extension methods for MySQL-specific SQL features.
/// </summary>
public static class MySqlExtensions
{

    /// <summary>
    /// Adds a raw WHERE clause using MySQL JSON_EXTRACT function.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <param name="query">The SQL query AST builder.</param>
    /// <param name="column">The column name containing the JSON document.</param>
    /// <param name="path">The JSON path expression (e.g. <c>"$.status"</c>).</param>
    /// <param name="value">The expected value to match.</param>
    /// <returns>A new <see cref="SelectQuery{T}"/> with the JSON_EXTRACT condition applied.</returns>
    public static SelectQuery<T> WhereJsonExtract<T>(
        this SelectQuery<T> query, string column, string path, object value) where T : class, new()
    {
        ArgumentNullException.ThrowIfNull(query);
        ValidateIdentifier(column, nameof(column));
        ValidateJsonPath(path, nameof(path));

        // Where(FormattableString) handles parameter binding automatically
        return query.Where(System.Runtime.CompilerServices.FormattableStringFactory.Create($"JSON_EXTRACT({FormatBacktickIdentifier(column)}, '{path}') = {{0}}", value));
    }

    /// <summary>
    /// Adds a SELECT clause using JSON_ARRAYAGG to aggregate column values into a JSON array.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <param name="query">The SQL query AST builder.</param>
    /// <param name="column">The column to aggregate into a JSON array.</param>
    /// <param name="alias">The alias name for the aggregated column.</param>
    /// <returns>A new <see cref="SelectQuery{T}"/> with the JSON_ARRAYAGG selection applied.</returns>
    public static SelectQuery<T> SelectJsonArrayAgg<T>(
        this SelectQuery<T> query, string column, string alias) where T : class, new()
    {
        ArgumentNullException.ThrowIfNull(query);
        ValidateIdentifier(column, nameof(column));
        ValidateSimpleIdentifier(alias, nameof(alias));

        return query.RawSelect(System.Runtime.CompilerServices.FormattableStringFactory.Create($"JSON_ARRAYAGG({FormatBacktickIdentifier(column)}) AS `{alias}`"));
    }

    /// <summary>
    /// Adds a SELECT clause using JSON_OBJECTAGG to aggregate key-value pairs into a JSON object.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <param name="query">The SQL query AST builder.</param>
    /// <param name="keyColumn">The column whose values will become JSON keys.</param>
    /// <param name="valueColumn">The column whose values will become JSON property values.</param>
    /// <param name="alias">The alias name for the aggregated column.</param>
    /// <returns>A new <see cref="SelectQuery{T}"/> with the JSON_OBJECTAGG selection applied.</returns>
    public static SelectQuery<T> SelectJsonObjectAgg<T>(
        this SelectQuery<T> query, string keyColumn, string valueColumn, string alias) where T : class, new()
    {
        ArgumentNullException.ThrowIfNull(query);
        ValidateIdentifier(keyColumn, nameof(keyColumn));
        ValidateIdentifier(valueColumn, nameof(valueColumn));
        ValidateSimpleIdentifier(alias, nameof(alias));

        return query.RawSelect(System.Runtime.CompilerServices.FormattableStringFactory.Create($"JSON_OBJECTAGG({FormatBacktickIdentifier(keyColumn)}, {FormatBacktickIdentifier(valueColumn)}) AS `{alias}`"));
    }

    /// <summary>
    /// Adds a WHERE MATCH AGAINST full-text search clause in boolean mode.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <param name="query">The SQL query AST builder.</param>
    /// <param name="searchTerm">The full-text search query string.</param>
    /// <param name="columns">The columns included in the full-text search index.</param>
    /// <returns>A new <see cref="SelectQuery{T}"/> with the full-text search condition applied.</returns>
    public static SelectQuery<T> WhereFullText<T>(
        this SelectQuery<T> query, string searchTerm, params string[] columns) where T : class, new()
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(columns);
        if (columns.Length == 0)
        {
            throw new ArgumentException("At least one column must be specified for full-text search.", nameof(columns));
        }

        for (int i = 0; i < columns.Length; i++)
        {
            ValidateIdentifier(columns[i], nameof(columns));
        }

        var cols = string.Join(", ", columns.Select(FormatBacktickIdentifier));
        // Use RawWhere with the format string {0} pattern for parameter binding
        return query.Where(System.Runtime.CompilerServices.FormattableStringFactory.Create($"MATCH({cols}) AGAINST ({{0}} IN BOOLEAN MODE)", searchTerm));
    }

    /// <summary>
    /// Generates the raw ON DUPLICATE KEY UPDATE assignment string for a set of columns.
    /// </summary>
    /// <param name="columns">The columns to update on conflict.</param>
    /// <returns>The formatted SQL assignment clause.</returns>
    public static string BuildOnDuplicateKeyUpdate(params string[] columns)
    {
        ArgumentNullException.ThrowIfNull(columns);
        if (columns.Length == 0)
        {
            throw new ArgumentException("At least one column must be specified.", nameof(columns));
        }

        for (int i = 0; i < columns.Length; i++)
        {
            ValidateSimpleIdentifier(columns[i], nameof(columns));
        }

        return string.Join(", ", columns.Select(c => $"`{c}` = VALUES(`{c}`)"));
    }

    /// <summary>
    /// Appends LIMIT / OFFSET pagination for a given 1-based page number and page size.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <param name="query">The SQL query AST builder.</param>
    /// <param name="pageNumber">The 1-based page number.</param>
    /// <param name="pageSize">The number of items per page.</param>
    /// <returns>A new <see cref="SelectQuery{T}"/> with the LIMIT and OFFSET applied.</returns>
    public static SelectQuery<T> Page<T>(this SelectQuery<T> query, int pageNumber, int pageSize) where T : class, new()
    {
        ArgumentNullException.ThrowIfNull(query);

        if (pageNumber <= 0)
        {
            pageNumber = 1;
        }

        if (pageSize <= 0)
        {
            pageSize = 10;
        }

        long offset = (long)(pageNumber - 1) * pageSize;
        if (offset > int.MaxValue)
        {
            throw new ArgumentOutOfRangeException(nameof(pageNumber), "Calculated pagination offset exceeds Int32.MaxValue.");
        }

        return query.Limit(pageSize).Offset((int)offset);
    }

    private static string FormatBacktickIdentifier(string identifier)
    {
        if (identifier.IndexOf('.') < 0)
        {
            return $"`{identifier}`";
        }

        return string.Join(".", identifier.Split('.').Select(p => $"`{p}`"));
    }

    private static void ValidateSimpleIdentifier(string identifier, string paramName)
    {
        if (string.IsNullOrWhiteSpace(identifier) || !IsAsciiIdentifierSegment(identifier.AsSpan()))
        {
            throw new ArgumentException($"SQL identifier '{identifier}' contains invalid characters.", paramName);
        }
    }

    private static void ValidateIdentifier(string identifier, string paramName)
    {
        if (string.IsNullOrWhiteSpace(identifier))
        {
            throw new ArgumentException("SQL identifier cannot be null or empty.", paramName);
        }

        ReadOnlySpan<char> remaining = identifier.AsSpan();
        while (true)
        {
            int dotIndex = remaining.IndexOf('.');
            ReadOnlySpan<char> segment = dotIndex < 0 ? remaining : remaining.Slice(0, dotIndex);
            if (!IsAsciiIdentifierSegment(segment))
            {
                throw new ArgumentException($"SQL identifier '{identifier}' contains invalid characters.", paramName);
            }

            if (dotIndex < 0)
            {
                break;
            }

            remaining = remaining.Slice(dotIndex + 1);
        }
    }

    private static void ValidateJsonPath(string path, string paramName)
    {
        if (string.IsNullOrWhiteSpace(path) || path.Length < 2 || path[0] != '$')
        {
            throw new ArgumentException("JSON path must start with '$' followed by valid member or array steps.", paramName);
        }

        int i = 1;
        while (i < path.Length)
        {
            char c = path[i];
            if (c == '.')
            {
                i++;
                if (i < path.Length && path[i] == '*')
                {
                    i++;
                    continue;
                }

                int start = i;
                while (i < path.Length && IsAsciiAlphaNumericOrUnderscore(path[i]))
                {
                    i++;
                }

                if (i == start)
                {
                    throw new ArgumentException($"JSON path '{path}' contains an invalid member segment.", paramName);
                }
            }
            else if (c == '[')
            {
                i++;
                if (i < path.Length && path[i] == '*')
                {
                    i++;
                }
                else
                {
                    int start = i;
                    while (i < path.Length && path[i] is >= '0' and <= '9')
                    {
                        i++;
                    }

                    if (i == start)
                    {
                        throw new ArgumentException($"JSON path '{path}' contains an invalid array index.", paramName);
                    }
                }

                if (i >= path.Length || path[i] != ']')
                {
                    throw new ArgumentException($"JSON path '{path}' has an unclosed array bracket.", paramName);
                }

                i++;
            }
            else
            {
                throw new ArgumentException($"JSON path '{path}' contains unsafe or unsupported characters.", paramName);
            }
        }
    }

    private static bool IsAsciiIdentifierSegment(ReadOnlySpan<char> segment)
    {
        if (segment.IsEmpty)
        {
            return false;
        }

        char first = segment[0];
        if (!(first is (>= 'A' and <= 'Z') or (>= 'a' and <= 'z') or '_'))
        {
            return false;
        }

        for (int i = 1; i < segment.Length; i++)
        {
            if (!IsAsciiAlphaNumericOrUnderscore(segment[i]))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsAsciiAlphaNumericOrUnderscore(char ch) =>
        ch is (>= 'A' and <= 'Z') or (>= 'a' and <= 'z') or (>= '0' and <= '9') or '_';
}


