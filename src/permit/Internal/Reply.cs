using System.Text.Json;

namespace PermitSDK.Internal;

/// <summary>The reply to a call that worked.</summary>
/// <param name="call">The call.</param>
/// <param name="answer">What the server sent.</param>
/// <param name="failures">Creates the exception for a body that cannot be read.</param>
internal sealed class Reply(Call call, Answer answer, Failures failures)
{
    public int StatusCode => answer.StatusCode;

    /// <summary>
    /// The body as it came, to compare it with another one. It can hold a secret.
    /// </summary>
    public ReadOnlyMemory<byte> Body => answer.Body;

    /// <summary>Reads the body.</summary>
    /// <param name="read">Returns the value.</param>
    /// <exception cref="PermitUnexpectedResponseException">The body cannot be read.</exception>
    public T Read<T>(JsonRead<T> read)
    {
        if (answer.Body.Length == 0)
        {
            throw Unexpected("the body is empty");
        }
        try
        {
            return PermitJson.Read(answer.Body, read);
        }
        catch (JsonException e)
        {
            throw Unexpected(e.Message);
        }
    }

    private PermitUnexpectedResponseException Unexpected(string problem) =>
        failures
            .Without(call.Hidden())
            .UnexpectedReply(call.Route, answer.StatusCode, answer.RequestId, problem);
}

/// <summary>What a server sent for one request.</summary>
/// <param name="StatusCode">The HTTP status.</param>
/// <param name="Body">The body. It is empty if it is lost.</param>
/// <param name="HasLostBody">
/// Whether the body was longer than the limit, or that of an error and could not be read.
/// </param>
/// <param name="IsTooLong">Whether the body was longer than the limit.</param>
/// <param name="RequestId">The X-Request-ID header.</param>
/// <param name="RetryAfter">The wait that the server asks for.</param>
internal sealed record Answer(
    int StatusCode,
    byte[] Body,
    bool HasLostBody,
    bool IsTooLong,
    string? RequestId,
    TimeSpan? RetryAfter
)
{
    public bool IsSuccess => StatusCode is >= 200 and <= 299;
}
