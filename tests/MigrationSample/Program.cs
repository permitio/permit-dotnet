using Documents;
using Microsoft.Extensions.Http.Resilience;
using PermitSDK;
using PermitSDK.OpenAPI;
using Polly; // DOTNET-2-11

var builder = WebApplication.CreateBuilder(args);
var token = builder.Configuration["Permit:ApiKey"];
var pdpUrl = Environment.GetEnvironmentVariable("PDP_URL"); // DOTNET-2-10
var apiUrl = Environment.GetEnvironmentVariable("PERMIT_API_URL"); // DOTNET-2-10

builder.Services.AddScoped(_ => CreateClient()); // DOTNET-2-15
builder.Services.AddTransient<Decisions>(); // DOTNET-2-15
builder.Services.AddTransient<Users>(); // DOTNET-2-15
builder
    .Services.AddHttpClient("permit", SendKey)
    .AddTypedClient(client => new PermitClient(apiUrl ?? Permit.DEFAULT_API_URL, client))
    .AddResilienceHandler("retry", Retry); // DOTNET-2-11

var app = builder.Build();
app.MapGet("/users/{key}", ReadUser);
app.MapGet("/documents/{key}", ReadDocument);
app.Run();

Permit CreateClient()
{
    return new Permit( // DOTNET-2-15
        token,
        pdpUrl ?? Permit.DEFAULT_PDP_URL,
        defaultTenant: "acme", // DOTNET-2-08
        useDefaultTenantIfEmpty: false, // DOTNET-2-08
        debugMode: true, // DOTNET-2-16
        logAsJson: true, // DOTNET-2-16
        projectId: builder.Configuration["Permit:Project"], // DOTNET-2-10
        envId: builder.Configuration["Permit:Environment"], // DOTNET-2-10
        raiseErrors: false // DOTNET-2-02
    );
}

void SendKey(HttpClient client)
{
    client.DefaultRequestHeaders.Authorization = new("Bearer", token);
}

static void Retry(ResiliencePipelineBuilder<HttpResponseMessage> pipeline)
{
    pipeline.AddRetry(new HttpRetryStrategyOptions());
}

static async Task<IResult> ReadUser(string key, Permit permit)
{
    return Results.Ok(await permit.Api.GetUser(key)); // DOTNET-2-13
}

static async Task<IResult> ReadDocument(string key, string user, Decisions decisions)
{
    return await decisions.CanRead(user, key) ? Results.Text(key) : Results.StatusCode(403);
}
