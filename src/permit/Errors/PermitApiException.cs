using System.Text;
using System.Text.Json;
using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>
/// An error reply of the Permit API or a PDP. Common statuses have their own type, such as
/// <see cref="PermitNotFoundException"/>.
/// </summary>
public class PermitApiException : PermitException
{
    private readonly string? hint;

    /// <summary>Creates the exception. Its message holds the properties that are set.</summary>
    /// <param name="operation">The operation that failed.</param>
    /// <param name="statusCode">The HTTP status.</param>
    public PermitApiException(string operation, int statusCode)
        : base(operation, "", null) => StatusCode = statusCode;

    internal PermitApiException(ErrorReply reply)
        : this(reply.Operation, reply.StatusCode)
    {
        Code = reply.Code;
        Detail = reply.Detail;
        RequestId = reply.RequestId;
        AdditionalInfo = reply.AdditionalInfo;
        hint = reply.Hint;
    }

    /// <summary>The HTTP status, such as 404.</summary>
    public int StatusCode { get; }

    /// <summary>The error code of the API, such as <c>NOT_FOUND</c>, if there is one.</summary>
    public string? Code { get; init; }

    /// <summary>
    /// The API's description of the error, if the reply has one. It is safe for a log: credentials
    /// are removed, line breaks become spaces, and a long text is cut after 1,024 characters.
    /// </summary>
    public string? Detail { get; init; }

    /// <summary>The ID that Permit support can find the request by, if the reply has one.</summary>
    public string? RequestId { get; init; }

    /// <summary>
    /// The details that the API adds to some errors, if the reply has them. The form depends on the
    /// error and can change. Each text in it is as safe as <see cref="Detail"/>. The end of a value
    /// with more than about 64,000 characters is left out.
    /// </summary>
    public JsonElement? AdditionalInfo { get; init; }

    /// <summary>
    /// The operation, the status, the code, the detail and the ID of the request.
    /// </summary>
    public override string Message
    {
        get
        {
            var text = new StringBuilder($"{Operation}: status {StatusCode}");
            text.Append(Code is null ? "" : $" {Code}");
            text.Append(Detail is null ? "" : $": {Detail}");
            text.Append(RequestId is null ? "" : $" (request {RequestId})");
            if (hint is not null)
            {
                text.Append(text[^1] == '.' ? " " : ". ").Append(hint);
            }
            return text.ToString();
        }
    }
}
