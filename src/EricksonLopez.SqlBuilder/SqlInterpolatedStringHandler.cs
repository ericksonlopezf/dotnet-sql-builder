// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;

namespace EricksonLopez.SqlBuilder;

/// <summary>
/// Provides a compile-time interpolated string handler that safely parameterizes interpolated SQL expressions
/// passed to <see cref="Sql.Raw(SqlInterpolatedStringHandler)"/> and <see cref="RawQuery(SqlInterpolatedStringHandler)"/>,
/// preventing accidental binding to raw <see cref="string"/> overloads.
/// </summary>
/// <remarks>
/// As a <see langword="ref"/> struct, instances of this type reside exclusively on the stack and are constructed
/// by the compiler for interpolated SQL calls. Do not use a <see langword="default"/> uninitialized instance.
/// </remarks>
[InterpolatedStringHandler]
public ref struct SqlInterpolatedStringHandler
{
    private readonly StringBuilder _builder;
    private readonly Dictionary<string, object?> _parameters;
    private int _parameterIndex;

    /// <summary>
    /// Initializes a new instance of the <see cref="SqlInterpolatedStringHandler"/> struct.
    /// </summary>
    /// <param name="literalLength">The total character length of literal segments.</param>
    /// <param name="formattedCount">The number of interpolated argument placeholders.</param>
    public SqlInterpolatedStringHandler(int literalLength, int formattedCount)
    {
        _builder = new StringBuilder(Math.Max(literalLength + (formattedCount * 4), 16));
        _parameters = new Dictionary<string, object?>(formattedCount);
        _parameterIndex = 0;
    }

    /// <summary>
    /// Appends a constant SQL literal segment from the interpolated string template.
    /// </summary>
    /// <param name="value">The literal SQL text segment.</param>
    public void AppendLiteral(string value)
    {
        _builder.Append(value);
    }

    /// <summary>
    /// Binds an interpolated value as a named SQL parameter and appends its placeholder token.
    /// </summary>
    /// <typeparam name="T">The type of the parameter value.</typeparam>
    /// <param name="value">The parameter value to bind.</param>
    public void AppendFormatted<T>(T value)
    {
        AppendParameter(value);
    }

    /// <summary>
    /// Binds an interpolated value with a format specifier as a named SQL parameter and appends its placeholder token.
    /// </summary>
    /// <typeparam name="T">The type of the parameter value.</typeparam>
    /// <param name="value">The parameter value to bind.</param>
    /// <param name="format">The format string (ignored because the typed value is bound directly as a database parameter).</param>
    public void AppendFormatted<T>(T value, string? format)
    {
        _ = format;
        AppendParameter(value);
    }

    /// <summary>
    /// Binds an interpolated value with an alignment specifier as a named SQL parameter and appends its placeholder token.
    /// </summary>
    /// <typeparam name="T">The type of the parameter value.</typeparam>
    /// <param name="value">The parameter value to bind.</param>
    /// <param name="alignment">The alignment width (ignored because the typed value is bound directly as a database parameter).</param>
    public void AppendFormatted<T>(T value, int alignment)
    {
        _ = alignment;
        AppendParameter(value);
    }

    /// <summary>
    /// Binds an interpolated value with alignment and format specifiers as a named SQL parameter and appends its placeholder token.
    /// </summary>
    /// <typeparam name="T">The type of the parameter value.</typeparam>
    /// <param name="value">The parameter value to bind.</param>
    /// <param name="alignment">The alignment width (ignored because the typed value is bound directly as a database parameter).</param>
    /// <param name="format">The format string (ignored because the typed value is bound directly as a database parameter).</param>
    public void AppendFormatted<T>(T value, int alignment, string? format)
    {
        _ = alignment;
        _ = format;
        AppendParameter(value);
    }

    private void AppendParameter<T>(T value)
    {
        string paramName = string.Create(CultureInfo.InvariantCulture, $"@p{_parameterIndex++}");
        _parameters[paramName] = value;
        _builder.Append(paramName);
    }

    internal (string Sql, Dictionary<string, object?> Parameters) Build()
    {
        return (_builder.ToString(), _parameters);
    }
}
