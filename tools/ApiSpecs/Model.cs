namespace ApiSpecs;

/// <summary>A type to generate.</summary>
internal sealed record Model
{
    public required string Name { get; init; }

    /// <summary>What it is, as the paragraphs of its documentation.</summary>
    public required IReadOnlyList<string> Description { get; init; }

    /// <summary>Whether only early-access operations use it.</summary>
    public required bool IsEarlyAccess { get; init; }

    /// <summary>The values of an open enum, or null for a type with fields.</summary>
    public IReadOnlyList<string>? Values { get; init; }

    /// <summary>Whether a request can hold it.</summary>
    public bool IsRequest { get; init; }

    /// <summary>Whether a reply can hold it.</summary>
    public bool IsReply { get; init; }

    /// <summary>The fields, sorted by their JSON names.</summary>
    public IReadOnlyList<ModelField> Fields { get; init; } = [];

    /// <summary>
    /// Whether a caller must set the field, which the compiler then checks. A new one breaks the
    /// code of customers.
    /// </summary>
    public bool MustSet(ModelField field) => IsRequest && field.IsRequired;

    /// <summary>
    /// Whether the property always has a value, so that its type is not nullable.
    /// </summary>
    public bool HasValue(ModelField field) =>
        !field.IsNullable && (field.IsRequired || (IsReply && field.Fallback is not null));
}

/// <summary>A field of a type.</summary>
internal sealed record ModelField
{
    /// <summary>The name in JSON.</summary>
    public required string Json { get; init; }

    /// <summary>The name in .NET.</summary>
    public required string Name { get; init; }

    public required ModelType Type { get; init; }

    /// <summary>What models.json and the spec say about it, as paragraphs.</summary>
    public required IReadOnlyList<string> Description { get; init; }

    /// <summary>Whether it must be there.</summary>
    public required bool IsRequired { get; init; }

    /// <summary>Whether it can be null.</summary>
    public required bool IsNullable { get; init; }

    /// <summary>
    /// What null means to a caller who must set the field, or null if it cannot be null.
    /// </summary>
    public required string? NullText { get; init; }

    /// <summary>
    /// The documentation of the property that removes the value, or nothing without one. A field
    /// that a caller must set does not need one, because null says it.
    /// </summary>
    public required IReadOnlyList<string> ClearText { get; init; }

    /// <summary>
    /// A C# expression for the value when a reply leaves the field out, or null.
    /// </summary>
    public required string? Fallback { get; init; }

    /// <summary>
    /// Whether the text of the model shows only that the field has a value.
    /// </summary>
    public required bool IsRedacted { get; init; }

    /// <summary>Whether the type has a property that removes the value.</summary>
    public bool HasClear => ClearText.Count > 0;
}
