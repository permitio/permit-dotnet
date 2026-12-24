# Permit.io .NET SDK

Use [Permit.io][permit] to check permissions in C# before you return data or perform an
action. The SDK sends authorization checks to your policy decision point (PDP). You can
also use its management API to sync users and assign roles.

[NuGet package][package] · [.NET guide][docs] · [Example app][example] · [Changelog][changes]

## Install

From your .NET project directory, install the [`Permit` package][package].

```sh
dotnet add package Permit --version "1.*"
```

Version 1.9 runs on .NET 8, 9, 10 and 11. It is the last 1.x version, and 1.x gets no fixes after
2.0 is out. Version 2.0 will need .NET 10 or later.

Use `PermitSDK` for the client and `PermitSDK.Models` for typed users and resources.
For a new project, run `dotnet new console -n PermitDemo` and `cd PermitDemo` before installing.

## Check a permission

Suppose your app needs to know whether `tester@example.com` can read documents in the
`default` tenant.

1. In your [Permit dashboard][dashboard], create a `document` resource with a `read` action.
   Give a role that permission and assign the role to the test user in `default`.
2. Follow the [.NET guide][docs] to run a PDP for that environment. Set `PERMIT_API_KEY`
   in the app's environment through your secret manager. Keep it on the server.
3. If the PDP is outside your machine, set `PDP_URL` to its trusted HTTPS endpoint.
   The local default is `http://localhost:7766`.

Replace `Program.cs` with this example.

```csharp
using PermitSDK;
using PermitSDK.Models;

var key = Environment.GetEnvironmentVariable("PERMIT_API_KEY");
if (string.IsNullOrWhiteSpace(key))
{
    throw new InvalidOperationException("Set PERMIT_API_KEY before running the app.");
}

var pdp = Environment.GetEnvironmentVariable("PDP_URL") ?? Permit.DEFAULT_PDP_URL;
var permit = new Permit(token: key, pdp: pdp, raiseErrors: true);
var user = new UserKey("tester@example.com");
var document = new ResourceInput(type: "document", tenant: "default");

bool allowed = await permit.Check(user, "read", document);
Console.WriteLine(allowed ? "Allowed" : "Denied");
```

```sh
dotnet run
```

Expect `Allowed` for the role above. Remove the assignment in your test environment and
run the check again after the PDP syncs. Expect `Denied` unless another rule grants access.
With `raiseErrors: true`, handle a failed check as an error and keep the resource protected.

In an application, reuse the client and take the user key from your authenticated session.
For a check in the default tenant, the string overload also accepts a resource type or a
specific instance, such as `"document:report-7"`.

```csharp
bool canRead = await permit.Check("tester@example.com", "read", "document");
```

## Try the example app

From a [source checkout][source] with the same environment variables, start the
[ASP.NET Core example][example]. In a second terminal, request the local route.

```sh
dotnet run --project examples/PermitOnboardingApp
```

```sh
curl -i http://localhost:4000/
```

The example checks a fixed test user and returns HTTP 200 for an allowed request or 403 for a
denial. It demonstrates authorization only. Add authentication before using this pattern in a
service.

## Run the SDK tests

Install the SDK in [global.json][sdk] and the runtimes of .NET 8, 9 and 10. From the repository
root, run the offline tests on all four versions. They use local fixtures and require no Permit
key.

```sh
dotnet restore Permit.sln --locked-mode
dotnet build Permit.sln -c Release --no-restore -warnaserror
dotnet test --project tests/PermitTests/PermitTests.csproj -c Release --no-build \
  --filter-not-trait 'Category=Integration'
```

See [Contributing][contributing] for formatting, integration tests and client generation.
Use the [security policy][security] to report a vulnerability privately.
The SDK is licensed under [Apache 2.0][license].

[permit]: https://www.permit.io/
[package]: https://www.nuget.org/packages/Permit
[docs]: https://docs.permit.io/sdk/dotnet/quickstart-dotnet/
[dashboard]: https://app.permit.io/
[source]: https://github.com/permitio/permit-dotnet
[sdk]: https://github.com/permitio/permit-dotnet/blob/main/global.json
[example]: https://github.com/permitio/permit-dotnet/tree/main/examples/PermitOnboardingApp
[contributing]: https://github.com/permitio/permit-dotnet/blob/main/CONTRIBUTING.md
[changes]: https://github.com/permitio/permit-dotnet/blob/main/CHANGELOG.md
[security]: https://github.com/permitio/permit-dotnet/blob/main/SECURITY.md
[license]: https://github.com/permitio/permit-dotnet/blob/main/LICENSE
