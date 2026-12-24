using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using PermitSDK;
using PermitSDK.Internal;

namespace PermitTests;

public class ErrorTests
{
    private const string Key = "canary-canary-canary";
    private static readonly int[] Statuses = [302, 400, 401, 403, 404, 409, 422, 429, 500];
    private static readonly ApiKey ApiKey = new(Key);
    private static readonly Route Route = TestRoutes.GetUser;

    private static readonly Failures Api = new(
        Endpoint.Api(new Uri("https://api.example.com/base"), ApiKey)
    );

    private static readonly Failures Pdp = new(
        Endpoint.Pdp(new Uri("http://localhost:7766"), ApiKey)
    );

    [Theory]
    [InlineData(302, typeof(PermitApiException))]
    [InlineData(400, typeof(PermitApiException))]
    [InlineData(401, typeof(PermitUnauthorizedException))]
    [InlineData(403, typeof(PermitForbiddenException))]
    [InlineData(404, typeof(PermitNotFoundException))]
    [InlineData(408, typeof(PermitApiException))]
    [InlineData(409, typeof(PermitConflictException))]
    [InlineData(422, typeof(PermitValidationException))]
    [InlineData(429, typeof(PermitRateLimitedException))]
    [InlineData(499, typeof(PermitApiException))]
    [InlineData(500, typeof(PermitServerException))]
    [InlineData(599, typeof(PermitServerException))]
    [InlineData(600, typeof(PermitApiException))]
    public void The_status_decides_the_type(int status, Type type)
    {
        var error = Reply(status, "");
        Assert.IsType(type, error);
        Assert.Equal((status, "Users.GetAsync"), (error.StatusCode, error.Operation));
        Assert.Equal($"Users.GetAsync: status {status}", error.Message);
        Assert.Equal((null, null, null), (error.Code, error.Detail, error.RequestId));
        Assert.Null(error.AdditionalInfo);
    }

    [Theory]
    [InlineData(200)]
    [InlineData(299)]
    public async Task A_status_from_200_to_299_is_no_error(int status)
    {
        using var server = new RawServer(RawServer.Status(status));
        using var transport = Calls.To(server);
        Assert.Equal(status, (await transport.SendAsync(Calls.Read)).StatusCode);
    }

    [Fact]
    public void Reads_the_error_of_the_api()
    {
        var error = Reply(
            404,
            """
            {"id": "req-1", "title": "The title", "error_code": "NOT_FOUND",
             "message": "No user 'nobody'", "support_link": null,
             "additional_info": {"deep": [1]}}
            """
        );
        Assert.Equal("NOT_FOUND", error.Code);
        Assert.Equal("No user 'nobody'", error.Detail);
        Assert.Equal("req-1", error.RequestId);
        Assert.Equal(1, error.AdditionalInfo!.Value.GetProperty("deep")[0].GetInt32());
        Assert.Equal(
            "Users.GetAsync: status 404 NOT_FOUND: No user 'nobody' (request req-1)",
            error.Message
        );
    }

    [Theory]
    [InlineData("""{"detail": "Task not found"}""", "Task not found")]
    [InlineData("""{"title": "The title"}""", "The title")]
    [InlineData("""{"message": 5, "title": "The title"}""", "The title")]
    [InlineData("""{"message": "why", "detail": "other"}""", "why")]
    [InlineData("""{"detail": {"error": "built-in", "token": "typed"}}""", "built-in")]
    [InlineData("""{"detail": {"token": "typed", "errors": "built-in"}}""", "built-in")]
    public void Reads_other_forms_of_an_error(string body, string detail)
    {
        var error = Reply(400, body);
        Assert.Equal(detail, error.Detail);
        Assert.DoesNotContain("typed", TextOf(error), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("<html>canary</html>")]
    [InlineData("canary")]
    [InlineData("null")]
    [InlineData("[\"canary\"]")]
    [InlineData("\"canary\"")]
    [InlineData("{\"message\": \"canary\"")]
    [InlineData("{\"message\": {\"a\": \"canary\"}}")]
    [InlineData("{\"message\": \"\\ud800canary\"}")]
    [InlineData("{\"\\ud800\": \"canary\"}")]
    [InlineData("{\"detail\": [null, 1, \"canary\", {\"loc\": \"canary\"}]}")]
    [InlineData("{\"detail\": {\"token\": \"canary\"}}")]
    public void Does_not_show_a_body_that_is_not_an_error(string body)
    {
        var error = Reply(500, body);
        Assert.Null(error.Detail);
        Assert.Equal("Users.GetAsync: status 500", error.Message);
    }

    [Fact]
    public void Survives_bytes_that_are_not_text()
    {
        byte[] body = [.. "{\"message\": \""u8, 0xff, 0xc0, .. "\", \"title\": \"why\"}"u8];
        Assert.Equal("why", Api.ErrorReply(Route, 500, body, null, null).Detail);
    }

    [Fact]
    public void Survives_a_body_with_deep_nesting()
    {
        var nested = new string('[', 100_000) + new string(']', 100_000);
        Assert.Null(Reply(500, $$"""{"message": "why", "x": {{nested}}}""").Detail);
        nested = new string('[', 200) + new string(']', 200);
        var error = Reply(500, $$"""{"message": "why", "additional_info": {{nested}}}""");
        Assert.Equal("why", error.Detail);
        Assert.StartsWith("[[[", $"{error.AdditionalInfo}", StringComparison.Ordinal);
    }

    [Fact]
    public void Keeps_the_text_of_a_422()
    {
        var error = Assert.IsType<PermitValidationException>(
            Reply(
                422,
                """
                {"detail": [
                  {"loc": ["body", 0, "email"], "msg": "invalid", "type": "value_error",
                   "input": "typed-by-the-caller"},
                  {"loc": "body", "msg": "too long"}]}
                """
            )
        );
        Assert.Equal("body.0.email: invalid; too long", error.Detail);
        Assert.Equal("Users.GetAsync: status 422: body.0.email: invalid; too long", error.Message);
        Assert.Collection(
            error.Errors,
            field =>
                Assert.Equal(
                    ("body.0.email", "invalid", "value_error"),
                    (field.Location, field.Message, field.Type)
                ),
            field =>
                Assert.Equal(("", "too long", null), (field.Location, field.Message, field.Type))
        );
        Assert.DoesNotContain("typed-by-the-caller", TextOf(error), StringComparison.Ordinal);
    }

    [Fact]
    public void Keeps_the_reason_why_a_header_is_refused()
    {
        var error = Reply(
            422,
            """
            {"detail": [
              {"loc": ["header", "authorization"], "msg": "Field required"},
              {"loc": ["header"], "msg": "bad Bearer canary-canary-canary"}]}
            """
        );
        Assert.Equal(
            "header.authorization: Field required; header: bad Bearer [REDACTED]",
            error.Detail
        );
    }

    [Fact]
    public void Keeps_the_reports_of_a_condition_set()
    {
        var error = Assert.IsType<PermitValidationException>(
            Reply(
                422,
                """
                {"error_code": "INVALID_INPUT", "message": "Fix each report.",
                 "additional_info": {"reports": [
                  {"code": "TYPE_ERROR", "message": "no matching overload",
                   "reference": "subject.name", "source_span": {"start": 0, "end": 12}},
                  {"code": "BAD_PARENT", "message": "bad parent", "reference": null}]}}
                """
            )
        );
        Assert.Equal(
            "Fix each report. subject.name: no matching overload; bad parent",
            error.Detail
        );
        Assert.Equal(["TYPE_ERROR", "BAD_PARENT"], error.Errors.Select(field => field.Type));
        var reports = error.AdditionalInfo!.Value.GetProperty("reports");
        Assert.Equal(12, reports[0].GetProperty("source_span").GetProperty("end").GetInt32());
    }

    [Fact]
    public void Reads_named_errors()
    {
        var error = Reply(
            400,
            """
            {"detail": {"other": 1, "errors": {
              "error-0": {"message": "Field required", "type": "missing",
                          "location": ["conditions", "allOf", 0, "user.age"]},
              "error-1": {"message": "bad Bearer canary-canary-canary",
                          "location": ["conditions"], "input": "typed-by-the-caller"},
              "error-2": null, "count": {"message": "typed-by-the-caller"}}}}
            """
        );
        Assert.Equal(
            "conditions.allOf.0.user.age: Field required; conditions: bad Bearer [REDACTED]",
            error.Detail
        );
        Assert.DoesNotContain("typed-by-the-caller", TextOf(error), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(10, "bad")]
    [InlineData(12, "; and 2 more")]
    public void Lists_the_first_errors_in_the_message(int count, string end)
    {
        var fields = Enumerable.Repeat("""{"loc": ["body"], "msg": "bad"}""", count);
        var error = Reply(422, $$"""{"detail": [{{string.Join(',', fields)}}]}""");
        Assert.Equal(count, Assert.IsType<PermitValidationException>(error).Errors.Count);
        Assert.EndsWith(end, error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Prefers_the_request_id_of_the_body()
    {
        var error = Api.ErrorReply(Route, 500, """{"id": "body-id"}"""u8, "header-id", null);
        Assert.Equal("body-id", error.RequestId);
        error = Api.ErrorReply(Route, 500, """{"id": 7}"""u8, "header-id", null);
        Assert.Equal("header-id", error.RequestId);
    }

    [Fact]
    public void A_429_has_the_wait()
    {
        var wait = TimeSpan.FromSeconds(7);
        var error = Api.ErrorReply(Route, 429, [], null, wait);
        Assert.Equal(wait, Assert.IsType<PermitRateLimitedException>(error).RetryAfter);
    }

    [Fact]
    public void Says_that_an_unknown_path_gives_the_same_404()
    {
        const string Hint = "If the object exists, check the API address";
        var body = """{"detail": "Not Found"}""";
        Assert.Equal(
            $"Users.GetAsync: status 404: Not Found. {Hint}: the API answers an unknown path"
                + " like this too.",
            Reply(404, body).Message
        );
        Assert.DoesNotContain(Hint, Reply(400, body).Message, StringComparison.Ordinal);
        var other = Reply(404, """{"error_code": "NOT_FOUND", "message": "Not Found"}""");
        Assert.DoesNotContain(Hint, other.Message, StringComparison.Ordinal);
        var pdp = Pdp.ErrorReply(Route, 404, Encoding.UTF8.GetBytes(body), null, null);
        Assert.DoesNotContain(Hint, pdp.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("http://localhost:7766", false)]
    [InlineData("https://pdp.example.com", false)]
    [InlineData("https://cloudpdp.api.permit.io", true)]
    public void Says_which_key_to_check_when_a_pdp_refuses_it(string url, bool isCloud)
    {
        var hint = isCloud
            ? "Check the API key."
            : "Check that the PDP runs with the same API key as this client.";
        var pdp = new Failures(Endpoint.Pdp(new Uri(url), ApiKey));
        Assert.Equal($"Users.GetAsync: status 401: why. {hint}", MessageOf(401));
        Assert.Equal($"Users.GetAsync: status 403: why. {hint}", MessageOf(403));
        Assert.Equal("Users.GetAsync: status 404: why.", MessageOf(404));

        string MessageOf(int status) =>
            pdp.ErrorReply(Route, status, """{"detail": "why."}"""u8, null, null).Message;
    }

    [Fact]
    public void Says_to_split_a_request_that_is_too_long()
    {
        const string Message =
            "Users.GetAsync: status 413. The request is too long. Split it into several calls.";
        Assert.Equal(Message, Api.ErrorReply(Route, 413, "<html>"u8, null, null).Message);
        Assert.Equal(Message, Pdp.ErrorReply(Route, 413, "length limit"u8, null, null).Message);
    }

    [Theory]
    [InlineData(404, "", true)]
    [InlineData(404, " \r\n", true)]
    [InlineData(404, "{}", false)]
    [InlineData(405, "{}", true)]
    [InlineData(501, "", true)]
    [InlineData(400, "", false)]
    public void Says_that_the_cloud_pdp_does_not_serve_a_call(
        int status,
        string body,
        bool expected
    )
    {
        const string Hint = "Only the PDP container serves this call. The cloud PDP does not.";
        const string Other =
            " There, GetUserPermissionsAsync without tenants returns the permissions of the user in"
            + " every tenant.";
        Assert.Equal(expected ? Hint : "", HintOf(Pdp, Routes.Client.CheckUrl));
        Assert.Equal(expected ? Hint : "", HintOf(Pdp, Routes.Users.Create.OnPdp!));
        Assert.Equal(expected ? Hint + Other : "", HintOf(Pdp, Routes.Client.CheckInAllTenants));
        Assert.Equal("", HintOf(Pdp, Routes.Client.Check));
        Assert.Equal("", HintOf(Api, Routes.Users.Create));

        string HintOf(Failures failures, Route route)
        {
            var error = failures.ErrorReply(
                route,
                status,
                Encoding.UTF8.GetBytes(body),
                null,
                null
            );
            var start = $"{route.Operation}: status {status}";
            Assert.StartsWith(start, error.Message, StringComparison.Ordinal);
            return error.Message[start.Length..].TrimStart('.', ':', ' ');
        }
    }

    /// <summary>
    /// Only a 404 that had no body at all says that the PDP does not serve a call.
    /// </summary>
    [Theory]
    [InlineData(401, " Check that the PDP runs with the same API key as this client.")]
    [InlineData(404, "")]
    [InlineData(500, "")]
    public void Says_that_the_body_of_an_error_is_lost(int status, string hint)
    {
        var route = Routes.Client.CheckUrl;
        var error = Pdp.ErrorReply(route, status, [], null, null, hasLostBody: true);
        Assert.Equal(
            $"{route.Operation}: status {status}. The body of the reply could not be read.{hint}",
            error.Message
        );
    }

    [Fact]
    public void Says_that_a_change_did_not_reach_the_pdp_in_time()
    {
        const string Hint = "Permit made the change, and it did not reach the PDP within the wait.";
        var route = Routes.Users.Create;
        var pdp = Pdp.ErrorReply(route.OnPdp!, 424, "{}"u8, null, null);
        Assert.EndsWith(Hint, pdp.Message, StringComparison.Ordinal);
        var api = Api.ErrorReply(route, 424, "{}"u8, null, null);
        Assert.DoesNotContain(Hint, api.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Names_a_pdp_that_does_not_answer_and_what_to_check()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        var endpoint = Endpoint.Pdp(new Uri($"http://127.0.0.1:{port}"), ApiKey);
        using var client = new HttpMessageInvoker(new SocketsHttpHandler { UseProxy = false });
        using var request = endpoint.Request(Route, new Query(), "anna");
        var failure = await Assert.ThrowsAsync<HttpRequestException>(() =>
            client.SendAsync(request, TestContext.Current.CancellationToken)
        );

        var error = new Failures(endpoint).NoReply(Route, failure);

        Assert.StartsWith(
            $"Users.GetAsync: no reply from the PDP at http://127.0.0.1:{port}"
                + " (HttpRequestException: ",
            error.Message,
            StringComparison.Ordinal
        );
        Assert.EndsWith(
            "). Check that the PDP is running, and that the PDP address is right."
                + " Inside a container, localhost is that container and not its host.",
            error.Message,
            StringComparison.Ordinal
        );
        Assert.DoesNotContain("anna", TextOf(error), StringComparison.Ordinal);
        Assert.Same(failure, error.InnerException);
    }

    [Theory]
    [InlineData(
        "http://localhost:7766",
        "Check that the PDP is running, and that the PDP address is right."
            + " Inside a container, localhost is that container and not its host."
    )]
    [InlineData(
        "http://pdp.localhost:7766",
        "Check that the PDP is running, and that the PDP address is right."
            + " Inside a container, localhost is that container and not its host."
    )]
    [InlineData(
        "https://pdp.example.com",
        "Check that the PDP is running, and that the PDP address is right."
    )]
    [InlineData(
        "https://cloudpdp.api.permit.io",
        "Check the PDP address, and that this machine can reach it."
    )]
    public void Says_what_to_check_when_a_pdp_does_not_answer(string url, string hint)
    {
        var pdp = new Failures(Endpoint.Pdp(new Uri(url), ApiKey));
        Assert.Equal(
            $"Users.GetAsync: no reply from the PDP at {url} (IOException: Connection reset). "
                + hint,
            pdp.NoReply(Route, new IOException("Connection reset")).Message
        );
        Assert.Equal(
            $"Users.GetAsync: no complete reply from the PDP at {url} within 30000 ms. {hint}",
            pdp.Timeout(Route, TimeSpan.FromSeconds(30)).Message
        );
    }

    [Fact]
    public void Names_an_api_that_does_not_answer()
    {
        var failure = new IOException("Connection reset");
        var error = Api.NoReply(Route, failure);
        Assert.Equal(
            "Users.GetAsync: no reply from the Permit API at https://api.example.com"
                + " (IOException: Connection reset)."
                + " Check the API address, and that this machine can reach it.",
            error.Message
        );
        Assert.Same(failure, error.InnerException);
    }

    [Fact]
    public void Adds_the_innermost_reason_unless_the_text_has_it()
    {
        const string Tls = "The SSL connection could not be established, see inner exception.";
        var reason = new IOException(
            "Authentication failed, see inner exception.",
            new FormatException($"unknown value Bearer {Key}")
        );
        var error = Api.NoReply(Route, new HttpRequestException(Tls, reason));
        Assert.Contains(
            $" (HttpRequestException: {Tls} FormatException: unknown value Bearer [REDACTED]). ",
            error.Message,
            StringComparison.Ordinal
        );
        Assert.Null(error.InnerException);

        const string Refused = "Connection refused (api.example.com:443)";
        reason = new IOException("Connection refused");
        error = Api.NoReply(Route, new HttpRequestException(Refused, reason));
        Assert.Contains(
            $" (HttpRequestException: {Refused}). ",
            error.Message,
            StringComparison.Ordinal
        );

        error = Api.NoReply(Route, new HttpRequestException(Tls));
        Assert.Contains(
            $" (HttpRequestException: {Tls}). ",
            error.Message,
            StringComparison.Ordinal
        );
    }

    [Fact]
    public void A_timeout_is_a_connection_failure()
    {
        var pdp = Endpoint.Pdp(new Uri("https://pdp.example.com:8443"), ApiKey);
        var error = new Failures(pdp).Timeout(Route, TimeSpan.FromMilliseconds(1500.4));
        Assert.IsAssignableFrom<PermitConnectionException>(error);
        Assert.Equal(
            "Users.GetAsync: no complete reply from the PDP at https://pdp.example.com:8443"
                + " within 1500 ms."
                + " Check that the PDP is running, and that the PDP address is right.",
            error.Message
        );
    }

    [Fact]
    public void Names_the_problem_of_an_unexpected_reply()
    {
        var error = Pdp.UnexpectedReply(Route, 200, "req-1", "the decision is missing");
        Assert.Equal((200, "req-1"), (error.StatusCode, error.RequestId));
        Assert.Equal(
            "Users.GetAsync: unexpected reply with status 200 from the PDP at"
                + " http://localhost:7766: the decision is missing",
            error.Message
        );
    }

    /// <summary>.NET puts the value of a header that it refuses into its own exception.</summary>
    [Fact]
    public void Leaves_out_an_exception_of_dotnet_that_holds_the_key()
    {
        using var request = new HttpRequestMessage();
        var failure = Assert.Throws<FormatException>(() =>
            request.Headers.Add("Authorization", $"Bearer {Key}\n")
        );
        Assert.Contains(Key, failure.Message, StringComparison.Ordinal);

        var error = Api.NoReply(Route, new HttpRequestException("failed", failure));

        Assert.Null(error.InnerException);
        Assert.DoesNotContain(Key, TextOf(error), StringComparison.Ordinal);
        error = Api.NoReply(Route, failure);
        Assert.Null(error.InnerException);
        Assert.DoesNotContain(Key, TextOf(error), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(Key)]
    [InlineData("canary\"canary\\canary")]
    [InlineData("canary'<canary>&+/%")]
    public void No_exception_holds_the_key(string key)
    {
        var json = System.Text.Json.JsonSerializer.Serialize($"x {key} y")[1..^1];
        string[] bodies =
        [
            """
            {"id": "K", "title": "K", "error_code": "K", "message": "K",
             "additional_info": {"K": ["K", {"a": "K"}]}}
            """,
            """{"detail": [{"loc": ["K", "a"], "msg": "K", "type": "K", "input": "K"}]}""",
            """{"detail": {"errors": {"error-K": {"message": "K", "location": ["K"]}}}}""",
            """{"message": "{\"nested\": \"K\"}"}""",
            """{"title": "K"}""",
            "K",
        ];
        var endpoint = Endpoint.Pdp(new Uri("http://localhost:7766"), new ApiKey(key));
        var failures = new Failures(endpoint);
        var errors = new List<PermitException>
        {
            failures.UnexpectedReply(Route, 200, key, $"unknown member {key}"),
            failures.NoReply(Route, new IOException($"Bearer {key}")),
            failures.NoReply(Route, new IOException("a", new IOException(key))),
            failures.Timeout(Route, TimeSpan.FromSeconds(1)),
        };
        foreach (var body in bodies.Select(body => body.Replace("K", json)))
        {
            var bytes = Encoding.UTF8.GetBytes(body);
            errors.AddRange(
                Statuses.Select(status => failures.ErrorReply(Route, status, bytes, key, null))
            );
        }
        foreach (var error in errors)
        {
            Assert.DoesNotContain("canary", TextOf(error), StringComparison.Ordinal);
        }
    }

    /// <summary>A test double of an application throws the exceptions of the SDK.</summary>
    [Fact]
    public void An_application_can_create_the_error_of_each_status()
    {
        const string Operation = "Users.GetAsync";
        PermitApiException[] errors =
        [
            new PermitApiException(Operation, 400),
            new PermitUnauthorizedException(Operation),
            new PermitForbiddenException(Operation),
            new PermitNotFoundException(Operation),
            new PermitConflictException(Operation),
            new PermitValidationException(Operation),
            new PermitRateLimitedException(Operation),
            new PermitServerException(Operation),
            new PermitServerException(Operation, 503),
        ];
        Assert.Equal(
            [400, 401, 403, 404, 409, 422, 429, 500, 503],
            errors.Select(error => error.StatusCode)
        );
        Assert.All(errors, error =>
            Assert.Equal($"{Operation}: status {error.StatusCode}", error.Message)
        );
    }

    [Fact]
    public void An_error_of_an_application_reads_like_a_real_one()
    {
        var error = new PermitNotFoundException("get_user")
        {
            Code = "NOT_FOUND",
            Detail = "No user 'nobody'",
            RequestId = "req-1",
        };
        Assert.Equal(
            "get_user: status 404 NOT_FOUND: No user 'nobody' (request req-1)",
            error.Message
        );
        Assert.Contains(error.Message, error.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void An_application_can_fill_the_other_errors()
    {
        var cause = new IOException("Connection reset");
        var lost = new PermitConnectionException("check", "no reply", cause);
        Assert.Equal(("check: no reply", cause), (lost.Message, lost.InnerException));
        Assert.Equal("check: too late", new PermitTimeoutException("check", "too late").Message);

        var unexpected = new PermitUnexpectedResponseException("check", "no decision", 200)
        {
            RequestId = "req-1",
        };
        Assert.Equal((200, "req-1"), (unexpected.StatusCode, unexpected.RequestId));

        var field = new PermitFieldError("body.key", "is missing") { Type = "missing" };
        var invalid = new PermitValidationException("create_user") { Errors = [field] };
        Assert.Equal("body.key: is missing", $"{Assert.Single(invalid.Errors)}");
        Assert.Empty(new PermitValidationException("create_user").Errors);

        var wait = TimeSpan.FromSeconds(7);
        var limited = new PermitRateLimitedException("check") { RetryAfter = wait };
        Assert.Equal(wait, limited.RetryAfter);
    }

    [Fact]
    public void Every_exception_is_a_permit_exception()
    {
        var types = typeof(Permit)
            .Assembly.GetExportedTypes()
            .Where(type => type.IsAssignableTo(typeof(Exception)));
        Assert.All(types, type => Assert.True(type.IsAssignableTo(typeof(PermitException))));
        Assert.Equal(12, types.Count());
    }

    private static PermitApiException Reply(int status, string body) =>
        Api.ErrorReply(Route, status, Encoding.UTF8.GetBytes(body), null, null);

    /// <summary>Returns the text of the exception and of each of its properties.</summary>
    private static string TextOf(PermitException error)
    {
        var values = error
            .GetType()
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Select(property => property.GetValue(error));
        var fields = (error as PermitValidationException)?.Errors ?? [];
        var parts = fields.Select(field => $"{field.Location} {field.Message} {field.Type}");
        return $"{error} {string.Join(' ', values)} {string.Join(' ', parts)}";
    }
}
