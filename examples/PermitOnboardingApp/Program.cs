using PermitSDK;

var builder = WebApplication.CreateBuilder(args);

// One client for the whole application. It reads PERMIT_API_KEY and PERMIT_PDP_URL.
builder.Services.AddSingleton(services =>
    Permit.FromEnvironment(services.GetRequiredService<ILoggerFactory>())
);
var app = builder.Build();

// Without this, a missing setting would show only at the first request.
app.Services.GetRequiredService<Permit>();

app.MapGet(
    "/",
    async (Permit permit, ILogger<Program> logger, CancellationToken cancellationToken) =>
    {
        // A fixed user, for the example. Take yours from the session that you authenticated.
        const string User = "john@permit.io";
        try
        {
            var allowed = await permit.CheckAsync(
                User,
                "read",
                "document",
                cancellationToken: cancellationToken
            );
            return allowed
                ? Results.Text("Allowed\n")
                : Results.Text("Denied\n", statusCode: StatusCodes.Status403Forbidden);
        }
        catch (PermitException error)
        {
            // There is no decision, so the document stays protected.
            logger.LogError(error, "The permission check failed");
            return Results.Text(
                "The permission check failed\n",
                statusCode: StatusCodes.Status503ServiceUnavailable
            );
        }
    }
);

app.Run("http://localhost:4000");
