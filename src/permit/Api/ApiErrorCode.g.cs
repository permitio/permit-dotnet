// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>A part of <see cref="ErrorDetails"/>.</summary>
/// <remarks>
/// The properties are the values that this version knows. The API can add values, and a new one
/// keeps its text.
/// </remarks>
public readonly record struct ApiErrorCode
{
    private readonly string? value;

    /// <summary>Wraps a value, also one that this version does not know.</summary>
    /// <param name="value">The value as the API writes it.</param>
    public ApiErrorCode(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        this.value = value;
    }

    /// <summary>The value <c>INVALID_INPUT</c>.</summary>
    public static ApiErrorCode InvalidInput { get; } = new("INVALID_INPUT");

    /// <summary>The value <c>INVALID_JWKS_CONFIGURATION</c>.</summary>
    public static ApiErrorCode InvalidJwksConfiguration { get; } =
        new("INVALID_JWKS_CONFIGURATION");

    /// <summary>The value <c>UNEXPECTED_ERROR</c>.</summary>
    public static ApiErrorCode UnexpectedError { get; } = new("UNEXPECTED_ERROR");

    /// <summary>The value <c>NOT_FOUND</c>.</summary>
    public static ApiErrorCode NotFound { get; } = new("NOT_FOUND");

    /// <summary>The value <c>DUPLICATE_ENTITY</c>.</summary>
    public static ApiErrorCode DuplicateEntity { get; } = new("DUPLICATE_ENTITY");

    /// <summary>The value <c>EMPTY_DECISION_LOGS</c>.</summary>
    public static ApiErrorCode EmptyDecisionLogs { get; } = new("EMPTY_DECISION_LOGS");

    /// <summary>The value <c>MISSING_REQUEST_ATTRIBUTE</c>.</summary>
    public static ApiErrorCode MissingRequestAttribute { get; } = new("MISSING_REQUEST_ATTRIBUTE");

    /// <summary>The value <c>FORBIDDEN_ACCESS</c>.</summary>
    public static ApiErrorCode ForbiddenAccess { get; } = new("FORBIDDEN_ACCESS");

    /// <summary>The value <c>INVALID_PERMISSION_FORMAT</c>.</summary>
    public static ApiErrorCode InvalidPermissionFormat { get; } = new("INVALID_PERMISSION_FORMAT");

    /// <summary>The value <c>MISSING_PERMISSIONS</c>.</summary>
    public static ApiErrorCode MissingPermissions { get; } = new("MISSING_PERMISSIONS");

    /// <summary>The value <c>UNSUPPORTED_ATTRIBUTE_TYPE</c>.</summary>
    public static ApiErrorCode UnsupportedAttributeType { get; } =
        new("UNSUPPORTED_ATTRIBUTE_TYPE");

    /// <summary>The value <c>MISSING_RESOURCE_ATTRIBUTE</c>.</summary>
    public static ApiErrorCode MissingResourceAttribute { get; } =
        new("MISSING_RESOURCE_ATTRIBUTE");

    /// <summary>The value <c>MISMATCH_ATTRIBUTES_TYPES</c>.</summary>
    public static ApiErrorCode MismatchAttributesTypes { get; } = new("MISMATCH_ATTRIBUTES_TYPES");

    /// <summary>The value <c>INVALID_POLICY_REPO_STATUS</c>.</summary>
    public static ApiErrorCode InvalidPolicyRepoStatus { get; } = new("INVALID_POLICY_REPO_STATUS");

    /// <summary>The value <c>INVALID_SMTP_CONFIGURATION</c>.</summary>
    public static ApiErrorCode InvalidSmtpConfiguration { get; } =
        new("INVALID_SMTP_CONFIGURATION");

    /// <summary>The value <c>MISMATCH_RESOURCE_INSTANCES_TENANTS</c>.</summary>
    public static ApiErrorCode MismatchResourceInstancesTenants { get; } =
        new("MISMATCH_RESOURCE_INSTANCES_TENANTS");

    /// <summary>The value <c>PAGINATION_SIZE_OVERREACHED</c>.</summary>
    public static ApiErrorCode PaginationSizeOverreached { get; } =
        new("PAGINATION_SIZE_OVERREACHED");

    /// <summary>The value <c>MISMATCH_RELATION_TYPE</c>.</summary>
    public static ApiErrorCode MismatchRelationType { get; } = new("MISMATCH_RELATION_TYPE");

    /// <summary>The value <c>CONCURRENT_OPERATION_DISALLOWED</c>.</summary>
    public static ApiErrorCode ConcurrentOperationDisallowed { get; } =
        new("CONCURRENT_OPERATION_DISALLOWED");

    /// <summary>The value <c>UNAUTHORIZED</c>.</summary>
    public static ApiErrorCode Unauthorized { get; } = new("UNAUTHORIZED");

    /// <summary>The value <c>CONDITION_SET_OVER_DEPTH</c>.</summary>
    public static ApiErrorCode ConditionSetOverDepth { get; } = new("CONDITION_SET_OVER_DEPTH");

    /// <summary>The value <c>POLICY_GUARD_PROTECTED</c>.</summary>
    public static ApiErrorCode PolicyGuardProtected { get; } = new("POLICY_GUARD_PROTECTED");

    /// <summary>The value <c>KEY_SCOPE</c>.</summary>
    public static ApiErrorCode KeyScope { get; } = new("KEY_SCOPE");

    /// <summary>The value <c>NOT_PROVISIONED</c>.</summary>
    public static ApiErrorCode NotProvisioned { get; } = new("NOT_PROVISIONED");

    /// <summary>The value <c>POLICY_BUILD_NOT_RECORDED</c>.</summary>
    public static ApiErrorCode PolicyBuildNotRecorded { get; } = new("POLICY_BUILD_NOT_RECORDED");

    /// <summary>The value <c>ATTRIBUTE_USED_BY_FLAGS</c>.</summary>
    public static ApiErrorCode AttributeUsedByFlags { get; } = new("ATTRIBUTE_USED_BY_FLAGS");

    /// <summary>The value <c>FLAGS_EXIST</c>.</summary>
    public static ApiErrorCode FlagsExist { get; } = new("FLAGS_EXIST");

    /// <summary>The value <c>ATTRIBUTE_USED_BY_CONDITION_SETS</c>.</summary>
    public static ApiErrorCode AttributeUsedByConditionSets { get; } =
        new("ATTRIBUTE_USED_BY_CONDITION_SETS");

    /// <summary>The value <c>CONDITION_SETS_WITHOUT_CEL</c>.</summary>
    public static ApiErrorCode ConditionSetsWithoutCel { get; } = new("CONDITION_SETS_WITHOUT_CEL");

    /// <summary>The value <c>FLAGS_DECIDE_USE</c>.</summary>
    public static ApiErrorCode FlagsDecideUse { get; } = new("FLAGS_DECIDE_USE");

    /// <summary>The value <c>USE_THE_FLAGS_API</c>.</summary>
    public static ApiErrorCode UseTheFlagsApi { get; } = new("USE_THE_FLAGS_API");

    /// <summary>The value <c>FLAGS_NOT_COPIED</c>.</summary>
    public static ApiErrorCode FlagsNotCopied { get; } = new("FLAGS_NOT_COPIED");

    /// <summary>The value as the API writes it.</summary>
    public string Value => value ?? "";

    /// <summary>Returns the value as the API writes it.</summary>
    public override string ToString() => Value;

    internal static ApiErrorCode ReadJson(JsonInput json) => new(JsonInput.Text(json));

    internal static void WriteJson(JsonOutput json, ApiErrorCode value) =>
        JsonOutput.Text(json, value.Value);
}
