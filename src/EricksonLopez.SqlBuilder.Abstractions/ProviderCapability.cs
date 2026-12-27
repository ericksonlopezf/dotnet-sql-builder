// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.SqlBuilder.Abstractions
{
    /// <summary>
    /// Specifies specific capabilities that a SQL provider might or might not support.
    /// </summary>
    /// <remarks>
    /// This enumeration carries <see cref="FlagsAttribute"/>; values may be combined using bitwise OR
    /// operations to express multiple capability requirements. <see cref="None"/> indicates no required capabilities.
    /// </remarks>
    [Flags]
    public enum ProviderCapability
    {
        /// <summary>Specifies that no special provider capabilities are required.</summary>
        None = 0,

        /// <summary>Specifies support for <c>CROSS APPLY</c> and <c>OUTER APPLY</c> lateral table expressions.</summary>
        Apply = 1 << 0,

        /// <summary>Specifies support for <c>INNER JOIN LATERAL</c> and <c>LEFT JOIN LATERAL</c> joins.</summary>
        Lateral = 1 << 1,

        /// <summary>Specifies support for <c>RETURNING</c> or <c>OUTPUT</c> clauses on DML statements.</summary>
        Returning = 1 << 2,

        /// <summary>Specifies support for the <c>MERGE</c> (upsert) statement.</summary>
        Merge = 1 << 3,

        /// <summary>Specifies support for SQL window functions (<c>OVER</c>, <c>PARTITION BY</c>, and frame clauses).</summary>
        WindowFunctions = 1 << 4,

        /// <summary>Specifies support for Common Table Expressions (<c>WITH</c>).</summary>
        Cte = 1 << 5
    }
}

