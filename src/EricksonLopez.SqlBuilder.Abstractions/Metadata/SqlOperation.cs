// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.SqlBuilder.Abstractions.Metadata;

/// <summary>
/// Specifies the type of SQL operation being constructed or executed.
/// </summary>
public enum SqlOperation
{
    /// <summary>
    /// Specifies a data retrieval operation (SELECT).
    /// </summary>
    Select = 0,

    /// <summary>
    /// Specifies a data insertion operation (INSERT).
    /// </summary>
    Insert = 1,

    /// <summary>
    /// Specifies a data modification operation (UPDATE).
    /// </summary>
    Update = 2,

    /// <summary>
    /// Specifies a data deletion operation (DELETE).
    /// </summary>
    Delete = 3,

    /// <summary>
    /// Specifies a data merge or upsert operation (MERGE).
    /// </summary>
    Merge = 4
}


