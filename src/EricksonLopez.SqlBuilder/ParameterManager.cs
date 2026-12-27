// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Linq;

namespace EricksonLopez.SqlBuilder;

internal sealed class ParameterManager : EricksonLopez.SqlBuilder.Abstractions.IParameterManager
{
    private readonly Dictionary<string, object?> _parameters = new(StringComparer.Ordinal);
    private int _counter;
    private readonly string _prefix;
    private readonly int _maxParameters;

    /// <summary>
    /// Initializes a new instance of the <see cref="ParameterManager"/> class.
    /// </summary>
    /// <param name="prefix">The prefix applied to parameter names (e.g., '@', ':', or '$').</param>
    /// <param name="maxParameters">The maximum number of parameters allowed before throwing an exception.</param>
    public ParameterManager(string prefix = "@", int maxParameters = int.MaxValue)
    {
        _prefix = prefix;
        _maxParameters = maxParameters;
    }

    /// <summary>
    /// Adds a parameter with the specified value and auto-generates its name.
    /// </summary>
    /// <param name="value">The value to bind to the parameter.</param>
    /// <returns>The generated parameter name including the prefix.</returns>
    /// <exception cref="InvalidOperationException">The maximum number of parameters is exceeded.</exception>
    public string Add(object? value)
    {
        if (_parameters.Count >= _maxParameters || _counter >= _maxParameters)
        {
            throw new System.InvalidOperationException($"Maximum number of parameters ({_maxParameters}) exceeded.");
        }
        string name;
        do
        {
            if (_counter >= _maxParameters)
            {
                throw new System.InvalidOperationException($"Maximum number of parameters ({_maxParameters}) exceeded.");
            }
            name = $"p{_counter++}";
        } while (_parameters.ContainsKey(name));

        _parameters[name] = ProcessValue(value);
        return string.Concat(_prefix, name);
    }

    /// <summary>
    /// Adds a named parameter with the specified value.
    /// </summary>
    /// <param name="name">The name of the parameter without the prefix.</param>
    /// <param name="value">The value to bind to the parameter.</param>
    /// <returns>The parameter name including the prefix.</returns>
    /// <exception cref="ArgumentException"><paramref name="name"/> is null or whitespace.</exception>
    /// <exception cref="InvalidOperationException">Parameter is already registered with a different value.</exception>
    public string AddNamed(string name, object? value)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Parameter name cannot be null or whitespace.", nameof(name));
        }

        ReadOnlySpan<char> cleanSpan = name.AsSpan().TrimStart("@:$");
        if (cleanSpan.IsWhiteSpace())
        {
            throw new ArgumentException("Parameter name cannot consist solely of prefix characters or whitespace.", nameof(name));
        }

        SqlNamingHelper.ValidateIdentifier(cleanSpan, nameof(name));
        var processed = ProcessValue(value);

        var lookup = _parameters.GetAlternateLookup<ReadOnlySpan<char>>();
        if (lookup.TryGetValue(cleanSpan, out var existingValue))
        {
            if (!ValuesEqual(existingValue, processed))
            {
                throw new InvalidOperationException($"Parameter collision detected: Parameter '{cleanSpan}' is already bound to a different value.");
            }
            return string.Concat(_prefix, cleanSpan);
        }

        if (_parameters.Count >= _maxParameters)
        {
            throw new InvalidOperationException($"Maximum number of parameters ({_maxParameters}) exceeded.");
        }

        string cleanName = cleanSpan.Length == name.Length ? name : cleanSpan.ToString();
        _parameters[cleanName] = processed;
        return string.Concat(_prefix, cleanSpan);
    }

    private static bool ValuesEqual(object? left, object? right)
    {
        if (Equals(left, right))
        {
            return true;
        }

        if (left is Array leftArr && right is Array rightArr && leftArr.GetType() == rightArr.GetType() && leftArr.Rank == 1 && rightArr.Rank == 1)
        {
            if (leftArr.Length != rightArr.Length)
            {
                return false;
            }

            for (int i = 0; i < leftArr.Length; i++)
            {
                if (!ValuesEqual(leftArr.GetValue(i), rightArr.GetValue(i)))
                {
                    return false;
                }
            }

            return true;
        }

        return false;
    }

    private static object? ProcessValue(object? value)
    {
        if (value == null)
        {
            return null;
        }

        var type = value.GetType();

        if (Sql.TypeHandlers.TryGetValue(type, out var handler))
        {
            return handler.Parse(type, value);
        }

        return value;
    }

    /// <summary>
    /// Gets the bound parameter value for a prefix-free parameter name span without heap allocation.
    /// </summary>
    /// <param name="cleanName">The prefix-free parameter name span.</param>
    /// <returns>The bound parameter value.</returns>
    internal object? GetValue(ReadOnlySpan<char> cleanName) => _parameters.GetAlternateLookup<ReadOnlySpan<char>>()[cleanName];

    /// <summary>
    /// Gets the read-only dictionary containing all bound parameters.
    /// </summary>
    /// <returns>A dictionary of parameter names and their associated values.</returns>
    public IReadOnlyDictionary<string, object?> GetParameters() => _parameters;
}


