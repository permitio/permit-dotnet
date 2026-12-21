using System;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using PermitSDK;

var token = Environment.GetEnvironmentVariable("PERMIT_API_KEY");
if (string.IsNullOrWhiteSpace(token))
{
    throw new InvalidOperationException("Set PERMIT_API_KEY before starting the example.");
}

var pdp = Environment.GetEnvironmentVariable("PDP_URL") ?? Permit.DEFAULT_PDP_URL;
var permit = new Permit(token, pdp);
var app = WebApplication.CreateBuilder(args).Build();

app.MapGet("/", async () =>
{
    var allowed = await permit.Check("tester@example.com", "read", "document");
    return allowed ? Results.Ok("Allowed") : Results.StatusCode(StatusCodes.Status403Forbidden);
});

app.Run("http://localhost:4000");
