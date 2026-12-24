using System.Text.Json;

namespace PermitSDK.Internal;

/// <summary>What a public exception keeps of an error reply, without credentials.</summary>
/// <param name="Operation">The name of the operation.</param>
/// <param name="StatusCode">The HTTP status.</param>
/// <param name="Code">The error code of the API.</param>
/// <param name="Detail">What went wrong.</param>
/// <param name="RequestId">The ID of the request.</param>
/// <param name="Errors">The fields that failed validation.</param>
/// <param name="AdditionalInfo">The details that the API adds to some errors.</param>
/// <param name="Hint">What the application can check, in the SDK's own words.</param>
internal sealed record ErrorReply(
    string Operation,
    int StatusCode,
    string? Code,
    string? Detail,
    string? RequestId,
    IReadOnlyList<PermitFieldError> Errors,
    JsonElement? AdditionalInfo,
    string? Hint
);
