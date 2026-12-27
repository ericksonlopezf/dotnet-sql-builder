// Copyright © Erickson Lopez. MIT License.
using System;
using System.Threading;

namespace EricksonLopez.SqlBuilder.Builders.Bulk;

/// <summary>
/// Represents configuration options for native bulk insert operations.
/// </summary>
/// <remarks>
/// Because properties on this class are mutable, avoid modifying the shared <see cref="Default"/> instance;
/// instantiate a new <see cref="BulkOptions"/> object when customizing per-operation settings.
/// </remarks>
public sealed class BulkOptions
{
    /// <summary>
    /// Gets or sets a value indicating whether database-generated identity values
    /// should be read back and populated on the inserted entities.
    /// </summary>
    /// <value>
    /// <see langword="true"/> to execute an additional retrieval step and populate generated identities;
    /// otherwise, <see langword="false"/>. The default value is <see langword="false"/>.
    /// </value>
    public bool ReturnIdentities { get; set; }

    /// <summary>
    /// Gets or sets the maximum number of rows to process in a single batch.
    /// </summary>
    /// <value>
    /// The batch size in rows, or <c>0</c> to process all rows in a single server round-trip.
    /// The default value is <c>0</c>.
    /// </value>
    public int BatchSize { get; set; }

    /// <summary>
    /// Gets or sets the command timeout duration in seconds for the bulk operation.
    /// </summary>
    /// <value>
    /// The timeout duration in seconds, or <c>0</c> to disable the command timeout.
    /// The default value is <c>30</c>.
    /// </value>
    public int TimeoutSeconds { get; set; } = 30;

    /// <summary>
    /// Gets the shared <see cref="BulkOptions"/> instance initialized with default option values.
    /// </summary>
    public static BulkOptions Default { get; } = new BulkOptions();
}


