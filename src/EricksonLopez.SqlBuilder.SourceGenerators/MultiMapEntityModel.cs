// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.SqlBuilder.SourceGenerators;

[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
internal sealed record MultiMapEntityModel(
    string ClassName,
    string NamespaceName,
    bool IsRecord,
    bool IsStruct,
    bool IsPartial) : IEquatable<MultiMapEntityModel>;
