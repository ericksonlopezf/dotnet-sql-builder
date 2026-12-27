// Copyright © Erickson Lopez. MIT License.
namespace EricksonLopez.SqlBuilder.Abstractions.Nodes;

/// <summary>
/// Represents a composite keyset cursor node for multi-column keyset pagination.
/// </summary>
/// <param name="Keys">The ordered array of cursor keys defining the composite sort and anchor values.</param>
/// <param name="IsAfter"><see langword="true"/> to seek rows after the cursor anchor (forward pagination); <see langword="false"/> to seek rows before it.</param>
public sealed record CompositeCursorNode(
    CursorKey[] Keys,
    bool IsAfter = true
) : ISqlNode
{
    /// <inheritdoc />
    public void Accept(ISqlVisitor visitor) => visitor.Visit(this);
}
