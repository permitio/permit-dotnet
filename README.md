# Permit.io .NET SDK

Use [Permit.io][permit] to check permissions in C# before you return data or perform an action. The
client asks your policy decision point (PDP) for each decision. It can also save users, assign roles
and manage the rest of your environment through the Permit API.

[NuGet package][package] · [.NET guide][docs] · [API reference][reference] ·
[Example app][example] · [Changelog][changes] · [Upgrade from 1.x][migration]

## Install

The [`Permit` package][package] needs .NET 10 or later. CI tests it on .NET 10 and 11, also in a
trimmed application and with Native AOT.

```sh
dotnet add package Permit
```

**Version 1.x is deprecated** and gets no more fixes. To move from it, follow the
[migration guide][migration]. A coding agent can apply the guide with the [migration skill][skill],
which the package also contains, in the folder `skills/permit-dotnet-2-migration`.

## Check a permission

In the [Permit dashboard][dashboard], create a resource `document` with an action `read`, and a role
that may do it. Create a user with the key `john@permit.io`, and give this user the role in the
tenant `default`. Then [run a PDP][pdp] for the environment.

Set `PERMIT_API_KEY` to the API key of the environment, and keep the key on the server. The client
looks for the PDP at `http://localhost:7766`. Set `PERMIT_PDP_URL` if yours is somewhere else.

Create a project:

```sh
dotnet new console -n PermitDemo
cd PermitDemo
dotnet add package Permit
```

Replace `Program.cs` with this example, and start it with `dotnet run`:

```csharp
using PermitSDK;

using var permit = Permit.FromEnvironment();
var allowed = await permit.CheckAsync("john@permit.io", "read", "document");
Console.WriteLine(allowed ? "Allowed" : "Denied");
```

It prints `Allowed`. Remove the role from the user, and it prints `Denied` once the PDP has the
change.

### One client per application

Create one client for the whole application, and dispose it at the end. It holds the connections,
and many threads can use it at the same time. In ASP.NET Core, register it as a singleton. It then
writes to the logs of the application, and the container disposes it:

```csharp
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton(services =>
    Permit.FromEnvironment(services.GetRequiredService<ILoggerFactory>())
);
```

Do not create a client for each request. Each client opens connections of its own. With .NET 11.0.1,
each one that sent a request also leaves about 2 KB of memory behind, even after `Dispose`.

The [example app][example] is a small ASP.NET Core application with such a client. In a checkout of
the repository, start it with `dotnet run --project examples/PermitOnboardingApp` and open
<http://localhost:4000/>. It needs the .NET SDK version in `global.json` and the .NET 10 runtime,
see [Contributing][contributing]. In your own application, take the key of the user from the session
that you authenticated, not from the request.

### One object, a tenant and attributes

```csharp
var john = new User("john@permit.io")
{
    Attributes = new Dictionary<string, object?> { ["department"] = "finance" },
};
var report = new Resource("document") { Key = "report-7", Tenant = "acme" };
var allowed = await permit.CheckAsync(john, "read", report);
```

The text `"document:report-7"` is a short form of a resource, without a tenant and attributes.

A resource without `Tenant` is in the `DefaultTenant` of the client, which is `default` unless you
set another one. If your application has several tenants, set `DefaultTenant` to null. A check
without a tenant then throws `ArgumentException`, so you notice one that you forgot. Take the tenant
from your own data, not from the request. The PDP counts the roles that the user has in it.

Attributes in a check count for that check only. They don't change what Permit stores.

Permit uses the names `roles` and `tenants` itself. Don't use them for attributes of a user, and
pass on only those claims of a login that your rules need. Permit uses the name `type` itself. Don't
use it for an attribute of a resource.

### Many objects

`FilterObjectsAsync` returns the objects that the user may act on, with one request:

```csharp
string[] reports = ["report-7", "report-8"];
var readable = await permit.FilterObjectsAsync(
    "john@permit.io",
    "read",
    reports,
    report => new Resource("document") { Key = report, Tenant = "acme" }
);
```

| Method | Answer |
| --- | --- |
| `CheckAsync` | Whether the user may do an action on a resource |
| `BulkCheckAsync` | The same for several checks, with one request |
| `FilterObjectsAsync` | The objects that the user may do an action on |
| `CheckInAllTenantsAsync` | The tenants where the user may do an action |
| `CheckUrlAsync` | Whether the user may send an HTTP request to a URL |
| `GetUserPermissionsAsync` | The permissions and roles of a user |
| `GetUserTenantsAsync` | The tenants where the user has a role. The Cloud PDP can also list a tenant where the user is only a member. |
| `GetAuthorizedUsersAsync` | The users who may do an action on a resource |
| `AuthZen` | The same kinds of questions in the terms of the AuthZEN standard |

## Failures

**Every call that fails throws.** `false` always means that the PDP denied the action. If the PDP
can't be reached, or its reply is not a decision, `CheckAsync` throws and does not return `false`.

Keep the data protected when a check throws. `PermitConnectionException` is only a connection that
failed, and not every failure of the PDP. So to treat a failed check as a denial, catch
`PermitException`:

```csharp
bool allowed;
try
{
    allowed = await permit.CheckAsync("john@permit.io", "read", "document:report-7");
}
catch (PermitException error)
{
    Console.Error.WriteLine($"Access denied, because the check failed: {error.Message}");
    allowed = false;
}
```

| Exception | Meaning |
| --- | --- |
| `PermitException` | Any failed call. All exceptions below derive from it. |
| `PermitApiException` | An error status. `StatusCode`, `Code`, `Detail` and `RequestId` describe it. |
| `PermitUnauthorizedException`, `PermitForbiddenException`, `PermitNotFoundException`, `PermitConflictException`, `PermitValidationException`, `PermitRateLimitedException` | A `PermitApiException` with status 401, 403, 404, 409, 422 or 429 |
| `PermitServerException` | A `PermitApiException` with a status from 500 |
| `PermitConnectionException` | No complete reply. The server may still have carried out the request. |
| `PermitTimeoutException` | A `PermitConnectionException`, because the call took longer than its time limit |
| `PermitUnexpectedResponseException` | A reply that the client can't read, or a reply to a question with a success status other than 200 |

A mistake in the call itself throws `ArgumentException` or `InvalidOperationException`, for example
for a blank key. If you cancel a call, it throws `OperationCanceledException`. These are no
`PermitException`.

Before it throws, the client sends a request again up to 3 times if that is safe. A check, a read, a
delete, `Users.SyncAsync` and the assignment of a role are safe to repeat, also after a server error
or a lost reply. Most other creates and updates are repeated only after status 429, when the server
refused them. `ApiKeys.RotateSecretAsync` is never repeated. The time limit is for the whole call,
with all of its attempts.

If a request to delete an object fails without a clear answer, and the next one finds no such
object, the delete succeeds. Some deletes that take a model, such as
`Users.UnassignRoleAsync`, throw a `PermitNotFoundException` then, as their help text says.

## Users and roles

Save a user when they log in, and give them a role in a tenant:

```csharp
using PermitSDK.Api;

var john = new UserCreate { Key = "john@permit.io", Email = "john@permit.io" };
await permit.Users.SyncAsync(john);
await permit.Users.AssignRoleAsync(
    "john@permit.io",
    new UserRoleCreate { Role = "viewer", Tenant = "acme" }
);
```

`SyncAsync` creates the user or updates the one with the same key. It never removes a role. The
models that the calls take and return are in the namespace `PermitSDK.Api`.

`ListAsync` returns one page of a list. If you don't set `PerPage`, the API returns 30 items per
page. `ListAllAsync` returns the items of all pages, and reads the next page when the loop gets
there:

```csharp
await foreach (var user in permit.Users.ListAllAsync())
{
    Console.WriteLine(user.Key);
}
```

If the list changes during the loop, an item can be missing or come twice. If the loop itself adds
or deletes items, collect them first:

```csharp
var users = await permit.Users.ListAllAsync().ToListAsync();
```

An update sends only the properties that you set, so null does not clear a value. Where the API can
clear one, the model has a property for it, such as `ClearEmail`. Only `UserInviteUpdate` differs:
it replaces the whole invite, so the compiler asks for every property, and null removes a value.

### Store or return a model

The models are for the calls of this client. They have no attributes for a JSON serializer, and a
credential comes out empty or hidden. To store a model or return it from your own API, copy what you
need into a type of your own, and serialize that:

```csharp
var user = await permit.Users.GetAsync("john@permit.io");
var reply = Results.Ok(new { id = user.Key, name = user.FirstName });
```

`ToString()` of a model is made for a log. It hides credentials, attributes and personal data.
Models are records, and `==` compares a list or a map in them by reference, so two equal copies of a
user are not equal.

### See a change in the next check

A PDP gets each change from Permit a moment after the call returns, so a check right after a write
can still use the old data. If your application needs the change at once, send facts through a
container PDP and let it wait:

```csharp
var options = new PermitClientOptions
{
    FactsViaPdp = true,
    WaitForSync = TimeSpan.FromSeconds(5),
    SyncPolicy = SyncPolicy.Fail,
};
```

- **What goes through the PDP and waits:** creating, updating or syncing a user, assigning or
  unassigning a role, creating a tenant, creating or updating a resource instance, and creating a
  relationship tuple. All other calls go to the API.
- **If the change takes longer:** with `SyncPolicy.Fail` the call throws a `PermitApiException` with
  status 424, although Permit has made the change. With `SyncPolicy.Ignore` it returns as usual.
- **Which PDP:** a container PDP. The Cloud PDP does not take facts. Other PDPs of the environment
  can use the old data for longer if their configuration is not the same. If you have such PDPs,
  leave `FactsViaPdp` off.

### Another project or environment

The client acts on the project and environment of its API key. If the key can reach others,
`WithScope` returns a client for one of them, on the same connections:

```csharp
var staging = permit.WithScope("my-project", "staging");
var user = await staging.Users.GetAsync("john@permit.io");
```

**The scope is only for calls to the Permit API.** `staging.CheckAsync(...)` asks the same PDP,
which decides with the data of its own environment. To check permissions in another environment,
create a client with the URL of a PDP for it.

## Services

The client has a service for each part of the API. The [reference][reference] describes the methods
of each one, with an example.

| | Services |
| --- | --- |
| People | `Users`, `Tenants`, `RoleAssignments`, `Groups`, `UserInvites`, `UserAttributes` |
| Objects | `ResourceInstances`, `RelationshipTuples` |
| Policy | `Resources`, `ResourceActions`, `ResourceActionGroups`, `ResourceAttributes`, `ResourceRelations`, `Roles`, `ResourceRoles`, `ConditionSets`, `ConditionSetRules`, `PolicyGuards` |
| Account | `Projects`, `Environments`, `ApiKeys` |
| PDPs | `AuthZen`, `AuditLogs`, `Pdps`, `ProxyConfigs` |
| Permit Elements | `Elements`, `ElementsConfigs`, `AccessRequests` |

Some parts are early access: the API may change, and this client with it, also in a minor release.
These are `PolicyGuards`, `AccessRequests`, `ElementsConfigs`, `Elements` apart from
`LoginAsUserAsync`, and the methods of `Groups` that list the users, roles, parents or children of a
group.

## Choose a PDP

The container PDP runs next to your application. The [Cloud PDP][cloud], at
`https://cloudpdp.api.permit.io`, needs no setup and does less:

- It does not evaluate attribute-based rules (ABAC) or custom policy code, **and no call throws
  because of that.** A check denies what only they allow, **and allows what only your code
  forbids.**
- `CheckInAllTenantsAsync`, `CheckUrlAsync` and the lists of local role assignments throw
  `PermitNotFoundException`.
- `GetUserTenantsAsync` can also return a tenant where the user is only a member. Ask `CheckAsync`
  before you allow anything.
- `GetUserPermissionsAsync` and the search for objects of `AuthZen` do not return the attributes of
  an object.
- It takes no facts, so `FactsViaPdp` needs a container PDP.

Use HTTPS for a PDP on another machine, because each request holds the API key.

## Settings

Set these in `PermitClientOptions` and pass them to `new Permit(options)`. An API key or an address
that you leave out comes from its environment variable. `Permit.FromEnvironment()` uses only the
variables and the defaults.

| Setting | Environment variable | Default |
| --- | --- | --- |
| `ApiKey` | `PERMIT_API_KEY` | None, required |
| `ApiUrl` | `PERMIT_API_URL` | `https://api.permit.io` |
| `PdpUrl` | `PERMIT_PDP_URL` | `http://localhost:7766` |
| `Timeout`, or `ApiTimeout` and `PdpTimeout` | | 30 seconds for a whole call |
| `MaxRetries` | | 3. Zero turns it off. |
| `Project` and `Environment` | | Those of the API key |
| `DefaultTenant` | | `default` |
| `Context` | | None. Every decision sends it, for custom policy code. |
| `FactsViaPdp`, `WaitForSync`, `SyncPolicy` | | Off |
| `ConfigureHandler` | | None. It changes the proxy, TLS and the connection pool. |

If a PDP accepts a request and does not answer, the check waits for the whole time limit. Set a
shorter `PdpTimeout` where a user waits for the check. `permit.WithTimeout(...)` returns a client
with another limit, on the same connections.

**Logs.** Pass an `ILoggerFactory` as the second argument of the constructor. The category is
`PermitSDK`. At the level `Debug` the client logs the operation, the status and the duration of each
attempt. It never logs keys, headers or bodies.

**Proxy and certificates.** The client uses the default proxy of .NET, for example from the
variables `HTTPS_PROXY` and `NO_PROXY`, except for a PDP on the same machine. To set a proxy or TLS
in code, use `ConfigureHandler`:

```csharp
using System.Net;

var options = new PermitClientOptions
{
    ConfigureHandler = handler => handler.Proxy = new WebProxy("http://proxy.example.com:8080"),
};
```

The login for a proxy belongs in the `Credentials` of the `WebProxy`. Whatever `ConfigureHandler`
sets, the client never follows redirects, keeps cookies or uses the `Credentials` of the handler.

## Test your application

Derive a test double from `Permit` or from a service, and override the methods that your code calls.
Both have a constructor without settings for this, and a method that the double does not override
throws. The exceptions have public constructors, so a double can throw each of them.

## Help

Read the [Permit documentation][docs], or [report a bug][issues]. Report a security issue
[privately][security]. To change the SDK, see [Contributing][contributing].

Licensed under [Apache 2.0][license].

[permit]: https://www.permit.io/
[package]: https://www.nuget.org/packages/Permit
[docs]: https://docs.permit.io/sdk/dotnet/quickstart-dotnet/
[dashboard]: https://app.permit.io/
[pdp]: https://docs.permit.io/how-to/deploy/deploy-to-production/
[cloud]: https://docs.permit.io/concepts/pdp/cloud-pdp-capabilities/
[reference]: https://permitio.github.io/permit-dotnet/
[migration]: https://github.com/permitio/permit-dotnet/blob/main/MIGRATION.md
[skill]: https://github.com/permitio/permit-dotnet/blob/main/skills/permit-dotnet-2-migration/SKILL.md
[example]: https://github.com/permitio/permit-dotnet/tree/main/examples/PermitOnboardingApp
[changes]: https://github.com/permitio/permit-dotnet/blob/main/CHANGELOG.md
[issues]: https://github.com/permitio/permit-dotnet/issues
[security]: https://github.com/permitio/permit-dotnet/blob/main/SECURITY.md
[contributing]: https://github.com/permitio/permit-dotnet/blob/main/CONTRIBUTING.md
[license]: https://github.com/permitio/permit-dotnet/blob/main/LICENSE
