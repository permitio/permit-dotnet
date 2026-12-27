namespace PermitSDK;

/// <summary>A field of a request that failed validation.</summary>
/// <param name="location">Where the field is in the request. Can be empty.</param>
/// <param name="message">Why the field failed.</param>
public sealed class PermitFieldError(string location, string message)
{
    /// <summary>Where the field is, such as <c>body.email</c>. Can be empty.</summary>
    public string Location { get; } = location;

    /// <summary>Why the field failed.</summary>
    public string Message { get; } = message;

    /// <summary>The kind of failure, such as <c>missing</c>, if the reply has one.</summary>
    public string? Type { get; init; }

    /// <summary>Returns the location, if there is one, and the message.</summary>
    public override string ToString() => Location.Length == 0 ? Message : $"{Location}: {Message}";
}
