namespace PermitSDK;

/// <summary>The project and the environment that calls to the Permit API act on.</summary>
public sealed record Scope
{
    /// <summary>The key or ID of the project, or null for the API key of an organization.</summary>
    public string? Project { get; init; }

    /// <summary>
    /// The key or ID of the environment, or null for the API key of an organization or a project.
    /// </summary>
    public string? Environment { get; init; }

    /// <summary>Returns the keys for the path of a call that acts on an environment.</summary>
    /// <exception cref="InvalidOperationException">The scope has no environment.</exception>
    internal (string Project, string Environment) Keys(string operation) =>
        (
            Project ?? throw Missing(operation, "a project"),
            Environment ?? throw Missing(operation, "an environment")
        );

    private static InvalidOperationException Missing(string operation, string what) =>
        new(
            $"{operation} needs {what}, and neither the API key nor the client names one."
                + " Use WithScope to choose it."
        );
}
