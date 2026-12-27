# Upgrade from 1.x to 2.0

Version 2.0 is a new client with new names, so most files that use the SDK change. Each change has
an ID that stays the same, such as `DOTNET-2-02`. The IDs have gaps.

- [Before you start](#before-you-start)
- [Changes that the compiler does not find](#changes-that-the-compiler-does-not-find)
- [Changes that the compiler finds](#changes-that-the-compiler-finds)
- [Verify the upgrade](#dotnet-2-40--verify-the-upgrade)

## Before you start

1. Update to 1.9.0, the last 1.x version. It [fixes three weaknesses](CHANGELOG.md#security) of
   earlier versions. Follow "Before you update" in the [changelog](CHANGELOG.md), and run your
   tests.
2. Move the application to .NET 10 or later.
3. Read [the changes that the compiler does not find](#changes-that-the-compiler-does-not-find)
   first. Then change the package version, and let the compiler list the rest.

Both versions are the package `Permit`, so an application moves in one step. It cannot use both.

The examples for 2.0 are for a project with nullable reference types. In another project, write
`object` where they have `object?`.

A coding agent can apply this guide with the skill in
[skills/permit-dotnet-2-migration](skills/permit-dotnet-2-migration/SKILL.md). The package has it
too, in the folder `skills`.

### Stay on 1.9

An application that cannot move yet can stay on 1.9.0, which runs on .NET 8 to 11. This range keeps
an update tool from installing 2.0:

```xml
<PackageReference Include="Permit" Version="[1.9.0,2.0.0)" />
```

With 2.0.0, version 1.x is deprecated and gets no more fixes.

## Changes that the compiler does not find

After you rename the calls, this code compiles and acts differently. Go through every entry. "Search
for" lists texts to look for in your code before the upgrade.

### Decisions

#### DOTNET-2-02 · A failed check throws

In 1.x `Check` returns `false` when the PDP gives no decision, unless the client has
`raiseErrors: true`. In 2.0 there is no such setting. `CheckAsync` returns only a decision of the
PDP, and throws for everything else: no connection, no reply in time, an error status, or a reply
without a decision.

Access stays closed if nothing catches the exception, but the user then gets a server error and not
a denial. Decide for each place what a failed check does, and never let it allow the action. Log the
exception too: 1.x printed an error for a failed check, and 2.0 prints none.

**Search for:** `.Check(`, `raiseErrors`

1.x:

```csharp 1.x
var allowed = await permit.Check("user", "read", "document");
```

2.0:

```csharp 2.0
bool allowed;
try
{
    allowed = await permit.CheckAsync("user", "read", "document");
}
catch (PermitException)
{
    // The PDP gave no decision. Log the exception, and keep the resource protected.
    allowed = false;
}
```

#### DOTNET-2-03 · A failed bulk check throws

In 1.9.0 `BulkCheck` and `BulkCheckVerbose` return `false` for each check when the PDP gives no
decisions, unless the client has `raiseErrors: true`. Before 1.9.0, `BulkCheck` returns an empty
list then. In 2.0 `BulkCheckAsync` returns one decision of the PDP for each check, in the same
order, or throws. An empty list of checks returns an empty list and sends nothing.

Remove code that recognizes a failure by the content or the length of the list. Handle the new
exception as in [DOTNET-2-02](#dotnet-2-02--a-failed-check-throws).

**Search for:** `.BulkCheck(`, `.BulkCheckVerbose(`

#### DOTNET-2-04 · Each check of a bulk check sends its own context

In 2.0 a bulk check sends the context that you set on a check, together with the context of the
call. If both have a name, the value of the check counts. 1.9.0 does the same. Versions before 1.9.0
leave out the context of a check, so if you come from one of them, a decision can change.

Custom policy code can read the context, and a rule that you make in Permit cannot. If you have
custom policy code that uses a context, test it.

**Search for:** `CheckQuery(`, `<CheckQuery>`, `CheckQueryObj(`, `<CheckQueryObj>`

#### DOTNET-2-06 · A failed question for permissions throws

In 1.x `GetUserPermissions` returns an empty map when the PDP answers with an error status, unless
the client has `raiseErrors: true`. In 2.0 `GetUserPermissionsAsync` throws. An empty map means that
the query found no permissions. Its filters can be the reason, as
[DOTNET-2-24](#dotnet-2-24--permissions-of-a-user) says.

**Search for:** `.GetUserPermissions(`

#### DOTNET-2-08 · A check needs a tenant

In 1.x a client with `useDefaultTenantIfEmpty: false` sends a check without a tenant. In 2.0 the
tenant comes from the resource or from the default tenant of the client. Without either, the client
throws `ArgumentException` before it sends the check.

Name the tenant that the object belongs to in the resource. The decision can differ from the one
that 1.x got without a tenant, so test it.

**Search for:** `useDefaultTenantIfEmpty`, `defaultTenant`

#### DOTNET-2-09 · Custom policy code can read the name of a user

In 1.x a check sends the name of the user as `firstName` and `lastName`, and the PDP does not read
these fields. In 2.0 it sends `first_name` and `last_name`, which the PDP reads, and leaves out a
name that is not set. An email address that is not set is left out too. 1.x sends it as an empty
text.

If you have custom policy code that uses the name, it can now match. Test it, or do not set
`FirstName` and `LastName`. For a user without an email address, such code sees `""` from 1.x and no
value from 2.0. To send the empty text as before, set `Email = ""`.

A rule that you make in Permit does not read the name or the email address of a check. It reads the
attributes that Permit stores and the `Attributes` that you send.

**Search for:** `firstName`, `lastName`

#### DOTNET-2-50 · A question with an empty key throws

In 2.0 a key that is empty or has only spaces throws `ArgumentException` before the client sends
anything. This holds for the user, the action, the tenant, and the type and the key of a resource.
So a text such as `document:` throws too, and so does a user whose key is null. 1.x sent these
questions to the PDP as they were, also with an empty tenant. To ask about the type, write
`document`. A text with two colons, such as `document:a:b`, throws in 1.x. In 2.0 the first colon
ends the type, and the key is `a:b`.

The type of a `Resource` has no colon, so `new Resource("document:draft")` throws. In 1.x
`new ResourceInput("document:draft")` sent the whole text as the type. To name an object, set `Key`.

A `Key` or a `Tenant` that you set to null also throws. In 1.x a null key asked about the type in
place of the object, and a null tenant became the default tenant. These are other questions, and
the answer can be another one. So if a value can be missing, such as an optional argument or a claim
of a token, decide what that means. Set the property only if there is a value, and leave it out only
if you want to ask the other question.

An empty list as a filter of `GetUserPermissionsAsync` throws too. Leave a filter out only to list
the permissions for everything. If your list of tenants is empty because the user may see none, do
not make the call.

Look for keys that can be missing, for example in `$"document:{id}"`. If a key comes from a request,
refuse a blank one before the check.

`ArgumentException` is no `PermitException`, so the `catch` of
[DOTNET-2-02](#dotnet-2-02--a-failed-check-throws) does not catch it. But a `catch (Exception)` that
returns `false` hides it: the check then always denies and sends nothing, and nobody sees why unless
the `catch` logs the exception. Create the resource before the `try`, and catch `PermitException`.
If the method must not throw for a blank key, look for one first, as the example does.

**Search for:** `.Check(`, `CheckQuery(`, `<CheckQuery>`, `UserKey(`, `ResourceInput(`,
`.GetUserPermissions(`

1.x:

```csharp 1.x
using PermitSDK.Models;

async Task<bool> CanRead(string user, string key, string tenant)
{
    try
    {
        var document = new ResourceInput("document", key: key, tenant: tenant);
        return await permit.Check(new UserKey(user), "read", document);
    }
    catch (Exception)
    {
        return false;
    }
}
```

2.0:

```csharp 2.0
async Task<bool> CanRead(string user, string? key, string? tenant)
{
    if (string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(tenant) || key?.Trim() == "")
    {
        // A blank key would throw, and without a tenant the check would ask about the default one.
        return false;
    }
    // Here no key means the question about documents in general. If the key can only be missing
    // by mistake, return false for it too.
    var document = new Resource("document") { Tenant = tenant };
    if (key is not null)
    {
        document = document with { Key = key };
    }
    try
    {
        return await permit.CheckAsync(user, "read", document);
    }
    catch (PermitException error)
    {
        Console.Error.WriteLine(error);
        return false;
    }
}
```

#### DOTNET-2-51 · What a check sends as context

A resource sends its tenant in its context, as `tenant`. In 1.x it does so only if you set no
context on the resource, and in 2.0 always.

Custom policy code can read these values, and a rule that you make in Permit cannot. If you have
custom policy code that uses a context, test it.

**Search for:** `ResourceInput(`, `CheckQueryObj(`, `<CheckQueryObj>`

### Errors

#### DOTNET-2-05 · All failures have one base type

In 1.x a failed call throws `HttpRequestException`, `TaskCanceledException`, `JsonException` or one
of three types with the name `PermitApiException`. In 2.0 it throws a `PermitException`. A `catch`
for one of the old .NET types still compiles, but it does not catch the failure.

| 1.x | 2.0 |
| --- | --- |
| `PermitApiException`, for an error status | `PermitApiException`, or its type for the status |
| `PermitApiException<HTTPValidationError>` | `PermitValidationException` with `Errors` |
| `PermitApiException`, for a reply that cannot be read | `PermitUnexpectedResponseException` |
| `JsonException` | `PermitUnexpectedResponseException` |
| `HttpRequestException` | `PermitConnectionException` |
| `TaskCanceledException`, after the time limit | `PermitTimeoutException` |

`PermitTimeoutException` is a `PermitConnectionException`. `PermitConnectionException` and
`PermitUnexpectedResponseException` are no `PermitApiException`, because they have no error status.

In 1.x `GetUserPermissions` accepts each status from 200 to 299 if it can read the reply. In 2.0
only status 200 answers a question to the PDP, and another one throws
`PermitUnexpectedResponseException`.

The types for a status are `PermitUnauthorizedException` (401), `PermitForbiddenException` (403),
`PermitNotFoundException` (404), `PermitConflictException` (409), `PermitValidationException` (422),
`PermitRateLimitedException` (429) and `PermitServerException` (5xx).

`PermitApiException` no longer has the members `Response`, `Result` and `Headers`:

| 1.x | 2.0 |
| --- | --- |
| `Response`, the text of the reply | `Code`, `Detail`, `RequestId` and `AdditionalInfo` |
| `Result`, for status 422 | `Errors` of `PermitValidationException` |
| `Headers` | `RequestId`, and `RetryAfter` of `PermitRateLimitedException` |

Each of them can be null, and `Errors` can be empty. The raw text of the reply and the headers are
not available. What a program needs of them is in these properties. The compiler reports the old
members.

In 1.x only some replies with status 422 throw `PermitApiException<HTTPValidationError>`. So the
code in a `catch` for it may run for the first time with 2.0.

If you log the exception, your log changes too, and the compiler does not report that. It has the
operation, the status, `Code`, `Detail` and `RequestId`, but not `AdditionalInfo`.

- The texts of all messages are new. Use the type, `StatusCode` or `Code`, never the text. A text
  can name the address of the PDP or the API, so do not return it to a user.
- `catch (Exception)` and an empty `catch` also hide that the PDP or the API cannot be reached. Log
  the exception there. 1.x printed an error for a failed check, but 2.0 prints none, see
  [DOTNET-2-16][logs].
- Code that creates an object if it does not exist must catch only `PermitNotFoundException`.
- These are no `PermitException`: `ArgumentException` for a wrong argument,
  `InvalidOperationException` for a call that needs a project or an environment that the client
  does not have, `ObjectDisposedException` after `Dispose`, and `OperationCanceledException` if you
  cancel the call yourself.

**Search for:** `catch`, `.Message.Contains(`

1.x:

```csharp 1.x
using System.Net.Http;
using PermitSDK.OpenAPI.Models;

try
{
    await permit.Api.GetRole("editor");
}
catch (PermitApiException error) when (error.StatusCode == 404)
{
    Console.WriteLine("There is no such role.");
}
catch (PermitApiException error)
{
    Console.WriteLine(error.Response);
}
catch (HttpRequestException)
{
    Console.WriteLine("The API cannot be reached.");
}
```

2.0:

```csharp 2.0
try
{
    await permit.Roles.GetAsync("editor");
}
catch (PermitNotFoundException)
{
    Console.WriteLine("There is no such role.");
}
catch (PermitApiException error)
{
    Console.WriteLine($"{error.StatusCode} {error.Code}: {error.Detail} ({error.RequestId})");
}
catch (PermitConnectionException)
{
    Console.WriteLine("The API cannot be reached.");
}
```

### The client

#### DOTNET-2-10 · Environment variables count

In 1.x the client reads no environment variable. In 2.0 an option that is null comes from its
variable: `ApiKey` from `PERMIT_API_KEY`, `ApiUrl` from `PERMIT_API_URL` and `PdpUrl` from
`PERMIT_PDP_URL`. That includes an option that is null because a setting of your application is
missing. An empty variable counts as not set. Without option and variable, the client uses the
default addresses of 1.x. In 1.x itself, a null for `pdp` or `apiUrl` throws when you create the
client.

Check the environment of each deployment for these names. The client does not read `PDP_URL`, a name
that examples for 1.x use in their own code. Rename it, or pass its value as `PdpUrl`.

An option with an empty text is not null, so it does not take the variable. In these cases 2.0
throws `ArgumentException` when you create the client, and 1.x did not:

- There is no API key, or it is blank.
- Only one of `Project` and `Environment` is set, or one of them is blank. If one of the two was
  null or empty, 1.x used the project and the environment of the API key. To do the same, leave out
  both.
- An address does not start with `http://` or `https://`, such as `pdp:7766`. In 1.x each check of
  such a client failed.
- An address has a user name, a query or a fragment.

A service container creates the client when something first needs it, and not at the start. Get the
client once at the start, for example with `app.Services.GetRequiredService<Permit>()`, so that a
wrong setting shows there.

**Search for:** `PDP_URL`, `PERMIT_API_URL`, `PERMIT_PDP_URL`, `projectId:`, `envId:`

#### DOTNET-2-11 · Shorter time limit, and retries

In 1.x a request can take 100 seconds and is sent once. In 2.0 a whole call can take 30 seconds,
with all attempts, the waits between them and the reply. Set another limit with `Timeout`,
`ApiTimeout` or `PdpTimeout`, or for some calls with `permit.WithTimeout(...)`.

In 2.0 the client sends a request again up to 3 times. After status 429 it does so for every call
except `RotateSecretAsync`. After a server error or a lost connection it does so only if sending
twice is safe: for a check, a read, a delete, `Users.SyncAsync` and the assignment of a role, but
not for most other calls that create or update something. Expect repeated requests in the logs of a
proxy. `MaxRetries = 0` turns retries off. Remove your own retries around the client, or turn off
those of the client. As in 1.x, .NET itself also sends a GET request again if the server closes the
connection without a reply, up to 3 times for each attempt.

The waits between the attempts add up to 1.4 seconds at most, unless the server asks for a longer
one. So with a PDP that is stopped, a check can fail about a second later than in 1.x.

A delete whose first attempt got no clear answer succeeds if the second attempt finds nothing.
Some deletes that take a model, such as `Users.UnassignRoleAsync`, throw a
`PermitNotFoundException` then, as their help text says.

**Search for:** `Polly`, `AddResilienceHandler`, `Task.Delay(`

#### DOTNET-2-15 · One client for the application

In 1.x `Permit` cannot be disposed, and some applications create one for each request. In 2.0 it is
`IDisposable` and holds the connections. Create one client for the whole application and dispose it
at the end. After that, its calls throw `ObjectDisposedException`. `WithScope` and `WithTimeout`
return clients that share the connections. With .NET 11.0.1, each client that sent a request
also leaves about 2 KB of memory behind, even after `Dispose`.

The client follows no redirects and keeps no cookies. Set `ApiUrl` and `PdpUrl` to the final
addresses.

In 2.0 a PDP or an API on the same machine is called without a proxy: `localhost`, a name that ends
in `.localhost`, or another loopback address. To use a proxy there, set `UseProxy` and `Proxy` in
`ConfigureHandler`.

Look for every place that creates a client. It can also be `new PermitSDK.Permit(...)`, a `new(...)`
without the name of the type, or a name from `using Sdk = PermitSDK.Permit;`.

**Search for:** `new Permit(`, `<Permit>`, `PermitSDK.Permit;`, `AddScoped`, `AddTransient`

2.0:

```csharp 2.0
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

var options = new PermitClientOptions { PdpUrl = new Uri("http://localhost:7766") };
var services = new ServiceCollection().AddLogging();
services.AddSingleton(provider => new Permit(
    options,
    provider.GetRequiredService<ILoggerFactory>()
));
```

#### DOTNET-2-16 · Logs go to the application's logger

In 1.x the client always writes its own logs to the console. In 2.0 it writes to the
`ILoggerFactory` that you pass, in the category `PermitSDK`, and without one it writes nothing. The
texts and levels are new, so an alert on an old text stops working. In place of `debugMode: true`,
set the category `PermitSDK` to the level `Debug`. This concerns every client, also one without any
of the old options for logs.

In 1.x a failed check also prints an error, such as `PDP check returned HTTP 500`. In 2.0 a failed
call throws, and the client logs its attempts only at the level `Debug`. At any other level an
outage leaves no line if a `catch` returns `false` and logs nothing. So log the exception where you
handle it.

**Search for:** `debugMode`, `logAsJson`, `PDP check failed`, `PDP check returned`

### Requests

#### DOTNET-2-14 · Null in an update still changes nothing

This is not a change, but the models look as if it were one. In 1.x and in 2.0 an update sends only
the properties that are not null, so null does not clear a value. In 2.0 a property of its own
clears one, where the API can do that. Setting a value and its `Clear` property together throws.

Code that sets a property to null to clear it has no effect in 1.x. If the value should go, use the
`Clear` property.

Two models are different:

- `ElementsConfigUpdate`: without a value for `Email_notifications`, 1.x sends `false`, and 2.0
  leaves the setting of the configuration as it is.
- `ElementsUserInviteUpdate`, now `UserInviteUpdate`: 1.x leaves out a null. In 2.0 the update
  replaces the whole invite. The compiler asks for every property, and null removes a value.

**Search for:** `.Update`

2.0:

```csharp 2.0
using PermitSDK.Api;

var update = new UserUpdate { FirstName = "Ada", ClearEmail = true };
```

#### DOTNET-2-17 · Some keys are refused

In 2.0 a call throws `ArgumentException` before it sends anything if a key that belongs in the
address of the request is blank, is `.` or `..`, or has a slash, a control character or invalid
Unicode. For a call that goes to the PDP, the key must also have no backslash, `?`, `#` or percent
escape such as `%2F`, and no semicolon at its end.

1.9.0 refuses most of these keys too. New in 2.0 are a key of only spaces and one with invalid
Unicode, and for a call to the API one with a control character, or with `.` or `..` next to a
backslash.

The client escapes a key itself, as in 1.x. If your code escapes it too, the request names another
key, so remove that.

Look at keys that come from a user or from another system. A blank filter of a list is refused too.
Leave a filter null only to read everything. If a blank value means that there is nothing to find,
do not make the call. As in 1.x, the client does not check a key in the body of a request, such as
`User` of a `RoleAssignmentCreate`. If it can be blank, check it yourself.

**Search for:** `Uri.EscapeDataString(`, `UrlEncode(`

#### DOTNET-2-35 · Attributes take only values that JSON has

In 1.x an attribute can be any object, and a JSON library chooses its form. In 2.0 it is text, a
number, `true`, `false`, null, a list or a dictionary with text as keys. `Guid`, `DateTimeOffset`,
`JsonElement` and `JsonNode` work too. Everything else throws `ArgumentException`:

- `DateTime`, because it does not always say its time zone. Use `DateTimeOffset`. A time in UTC then
  ends with `+00:00`, where 1.x wrote `Z`. If a policy compares the texts, send
  `DateTime.UtcNow.ToString("O")`.
- `byte[]`, an enum value, an anonymous object or a class of your own. Convert it first.
- `JObject` and the other types of Newtonsoft.Json. Convert them with
  `JsonNode.Parse(value.ToString(Formatting.None))`.
- An `ILookup`, the result of a `GroupBy`, a list of `KeyValuePair`, and a map that has no
  `IDictionary`, such as the headers of a request. As a list, it would lose its keys. Copy it into a
  `Dictionary<string, object?>`.
- A number of 2^64 or more, or below -2^63, in a call that creates or changes something, such as
  `permit.Users.SyncAsync`. Send it as a text.

The same rules hold for the values in a `JsonNode`: `new JsonObject { ["hired"] = DateTime.UtcNow }`
throws too. The client writes these values itself, so a JSON converter of your own has no effect.

An attribute with the value null is sent as null. Leave it out if the API must not get it.

**Search for:** `Attributes =`, `attributes:`, `DateTime.`, `dynamic`, `JObject`

1.x:

```csharp 1.x
using PermitSDK.OpenAPI.Models;

var user = new UserCreate
{
    Key = "user",
    Attributes = new { hired = DateTime.UtcNow, level = 3 },
};
```

2.0:

```csharp 2.0
using PermitSDK.Api;

var user = new UserCreate
{
    Key = "user",
    Attributes = new Dictionary<string, object?>
    {
        ["hired"] = DateTimeOffset.UtcNow,
        ["level"] = 3,
    },
};
```

### Replies

#### DOTNET-2-12 · Attributes in a reply have another type

In 1.x `Attributes` of a reply is an `object` that holds a `JObject` of Newtonsoft.Json. In 2.0 it
is an `IReadOnlyDictionary<string, JsonElement>` of System.Text.Json. A cast to `JObject` still
compiles, and throws `InvalidCastException`. Code with `dynamic` fails when it runs.
`Attributes.ToString()` no longer returns JSON.

1.x sends a whole `double`, `float` or `decimal` as `3.0`, and the API returns it like that. For
`3.0`, `GetInt32()` and `GetInt64()` throw `FormatException`, and a class with an `int` property
throws `JsonException`. `GetDecimal()` reads both `3.0` and `3`, and `Convert.ToInt32` then rounds
as the cast of 1.x does.

2.0 sends such a number as `3`. 1.x reads that too, but the stored text changes. To keep it, send a
`decimal` that is written with its fraction, such as `3.0m`. A list with a filter by attributes
compares the text: `3.0m` finds a role, a tenant or a resource that 1.x saved with the `double` 3.0,
and `3` finds it after 2.0 has saved it as `3`.

**Search for:** `JObject`, `JToken`, `dynamic`, `Attributes.ToString()`, `JsonConvert`

1.x:

```csharp 1.x
using Newtonsoft.Json.Linq;

var role = await permit.Api.GetRole("editor");
var attributes = (JObject)role.Attributes;
var level = (int)attributes["level"];
```

2.0:

```csharp 2.0
var role = await permit.Roles.GetAsync("editor");
int? level = null;
if (role.Attributes is not null && role.Attributes.TryGetValue("level", out var value))
{
    level = Convert.ToInt32(value.GetDecimal());
}
```

#### DOTNET-2-13 · Models are not for a JSON serializer

In 1.x Newtonsoft.Json writes a model with the names of the API, such as `first_name`. In 2.0 the
models have no attributes for a serializer. Each serializer writes the names of the properties, such
as `FirstName`, and a credential comes out empty or hidden. Data that you stored from a 1.x model
does not read back into a 2.0 model. Copy what you need into a class or an object of your own before
you store it or return it from an API.

With System.Text.Json, as in `Results.Ok(user)` or the `Ok(user)` of a controller, 1.x writes an
enum value as a number, and empty lists in place of the values of the attributes. Decide which form
the readers of that JSON need. The values of the attributes can be personal data.

`ToString()` of a model is made for a log. It hides credentials, attributes, and the names and email
addresses of people.

**Search for:** `JsonConvert.SerializeObject(`, `JsonSerializer.Serialize(`, `Results.Ok(`

1.x:

```csharp 1.x
using Newtonsoft.Json;

var user = await permit.Api.GetUser("user");
var json = JsonConvert.SerializeObject(user);
```

2.0:

```csharp 2.0
using System.Text.Json;

var user = await permit.Users.GetAsync("user");
var json = JsonSerializer.Serialize(
    new
    {
        key = user.Key,
        first_name = user.FirstName,
        created_at = user.CreatedAt,
        attributes = user.Attributes,
    }
);
```

#### DOTNET-2-18 · An enum value can be unknown

In 1.x a reply with an enum value that the SDK does not know fails. In 2.0 the call succeeds, and
the value keeps its text in `Value`. An `else` or a `default` branch now also runs for such a value.
Compare with the values that you know, and treat every other one as unknown.

The types are no C# enums any more, so a `switch` with their values as cases does not compile. Use
`==`.

**Search for:** `switch`, `Status ==`, `Status !=`

1.x:

```csharp 1.x
using PermitSDK.OpenAPI.Models;

static string Describe(UserStatus status) =>
    status switch
    {
        UserStatus.Active => "active",
        _ => "pending",
    };
```

2.0:

```csharp 2.0
using PermitSDK.Api;

static string Describe(UserStatus status)
{
    if (status == UserStatus.Active)
    {
        return "active";
    }
    return status == UserStatus.Pending ? "pending" : $"unknown: {status.Value}";
}
```

#### DOTNET-2-19 · Times are exact, and texts stay texts

- A time in a reply without a time zone is in UTC. In 1.x it was read in the time zone of the
  machine.
- A text in attributes that looks like a time stays a text. In 1.x it became a `DateTime`, and its
  text could change. `value.GetDateTime()` reads the same time as `(DateTime)` in 1.x.
  `GetDateTimeOffset()` uses the time zone of the machine if the text has none.

**Search for:** `(DateTime)`, `.Value<DateTime>(`, `.LocalDateTime`

#### DOTNET-2-34 · An ID is text

In 1.x an ID is a `Guid`, and its `ToString()` has dashes. In 2.0 it is the text that the API sent,
which can be without dashes. If you compare an ID with one that you stored, compare them as `Guid`,
or store the new form. The addresses of the requests have the project and the environment in that
form too, which a test or a proxy may see.

**Search for:** `.Id.ToString()`, `.Id}`, `_id.ToString()`

2.0:

```csharp 2.0
var stored = "7f3f0a3e-6a5c-4b8e-9d0c-2b1a4c5d6e7f";
var received = "7f3f0a3e6a5c4b8e9d0c2b1a4c5d6e7f";
var same = Guid.Parse(stored) == Guid.Parse(received);
```

#### DOTNET-2-33 · ListAsync reads one page

In 1.x `ListAssignedRoles` reads all pages. In 2.0 every `ListAsync` reads one page, and every
`ListAllAsync` reads all of them. The other lists of 1.x read one page too, by default of 30 items,
as `ListAsync` does.

`Data` is now `Items`, and `Total_count` is `TotalCount`. It is null if the API does not say the
number for that list, so `items.Count < page.TotalCount` is then `false`. `Page_count` and
`Pagination_count` are gone. Do not write a loop over pages yourself.

**Search for:** `.ListAssignedRoles(`, `Total_count`, `Page_count`, `perPage`

1.x:

```csharp 1.x
var page = await permit.Api.ListRoles(page: 1, perPage: 100);
foreach (var role in page.Data)
{
    Console.WriteLine(role.Key);
}
```

2.0:

```csharp 2.0
await foreach (var role in permit.Roles.ListAllAsync())
{
    Console.WriteLine(role.Key);
}
```

### Changes in single services

#### DOTNET-2-66 · The secret of an API key is hidden in texts and in JSON

In 1.x only the generated `PermitClient` has the calls for API keys, and the `Secret` of a key is a
text. In 2.0 it is a `Secret`, which is `[REDACTED]` in a text and an empty object in JSON. So a
file, a message or a command that a program builds from the key gets no key.

Call `Reveal()` where you store the key or pass it on, and nowhere else.

**Search for:** `_api_key`, `.Secret`

1.x:

```csharp 1.x
using PermitSDK.OpenAPI;

static async Task<string> SettingsOfPdp(PermitClient api)
{
    var key = await api.Get_environment_api_keyAsync("main", "live");
    return $"PDP_API_KEY={key.Secret}";
}
```

2.0:

```csharp 2.0
static async Task<string> SettingsOfPdp(Permit permit)
{
    var key = await permit.ApiKeys.GetEnvironmentKeyAsync("main", "live");
    return $"PDP_API_KEY={key.Secret?.Reveal()}";
}
```

#### DOTNET-2-67 · The credential of a proxy config is hidden in JSON

In 1.x only the generated `PermitClient` has the calls for proxy configs. The `Secret` of a proxy
config is an object with the headers, and JSON of it has their values. In 2.0 it is a
`ProxyConfigSecret`, which is an empty object in JSON and `[REDACTED]` in a text. So a file or a
request that a program builds from it gets no credential.

Call `RevealHeaders()` where you store the headers or pass them on, and nowhere else.

2.0 reads every proxy config, whatever its credential is. `RevealText()` returns a token, or a user
name and a password. `Secret` is null if there is no credential.

The project and the environment now come from the API key or from `WithScope`, see
[DOTNET-2-29](#dotnet-2-29--generated-clients).

**Search for:** `_proxy_config`, `.Secret`

1.x:

```csharp 1.x
using Newtonsoft.Json;
using PermitSDK.OpenAPI;

static async Task<string> HeadersOfProxy(PermitClient api)
{
    var config = await api.Get_proxy_configAsync("stripe", "main", "live");
    return JsonConvert.SerializeObject(config.Secret);
}
```

2.0:

```csharp 2.0
using System.Text.Json;

static async Task<string> HeadersOfProxy(Permit permit)
{
    var config = await permit.ProxyConfigs.GetAsync("stripe");
    return JsonSerializer.Serialize(config.Secret?.RevealHeaders());
}
```

#### DOTNET-2-68 · A successful Elements login has no error code

In 1.x `ErrorCode` is `0` after a successful login. In 2.0 it is null, so `login.ErrorCode != 0` is
then `true`, and a server with that check refuses every login.

Check `login.Error is not null`. As in 1.x, a login that the API refuses does not throw.

**Search for:** `.ErrorCode`

1.x:

```csharp 1.x
var login = await permit.Elements.LoginAs("user", "acme");
var refused = login.ErrorCode != 0;
```

2.0:

```csharp 2.0
var login = await permit.Elements.LoginAsUserAsync("user", "acme");
var refused = login.Error is not null;
```

#### DOTNET-2-69 · JSON of an Elements login has no URL and no token

In 1.x a server can return the login, or an object with its `RedirectUrl`, to the browser as JSON.
In 2.0 the URL and the tokens are a `Secret`. That is an empty object in JSON and `[REDACTED]` in a
text, so the browser gets no URL.

Call `Reveal()` where you return the URL, and nowhere else.

**Search for:** `.LoginAs(`, `.RedirectUrl`

1.x:

```csharp 1.x
var login = await permit.Elements.LoginAs("user", "acme");
var reply = new { url = login.RedirectUrl };
```

2.0:

```csharp 2.0
var login = await permit.Elements.LoginAsUserAsync("user", "acme");
var reply = new { url = login.RedirectUrl.Reveal() };
```

#### DOTNET-2-70 · Access requests take their keys in another order

In 1.x only the generated `PermitClient` has the calls for access requests and operation approvals.
Most of them take the ID of the request first and the configuration last. In 2.0 the configuration
comes first and the ID of the request last. All of them are texts, so a call with the old order
still compiles. The project and the environment come from the API key or from `WithScope`, see
[DOTNET-2-29](#dotnet-2-29--generated-clients).

Two other calls of that client take their keys in another order too:

| 1.x call and its keys | 2.0 method and its keys |
|---|---|
| `Delete_implicit_grantAsync`: role, resource | `permit.ResourceRoles.DeleteRoleDerivationAsync`: resource, role |
| `Get_copy_environment_async_resultAsync`: task, project, environment | `permit.Environments.GetCopyResultAsync`: project, environment, task |

Name the arguments when you replace such a call.

In `permit.Elements` the token of the user stands in place of the user and the tenant. It is the
`ElementsToken` of the user's login. Operation approvals are only there.

In 2.0 an approval throws an `ArgumentException` if its review has a `Role`. The user gets the role
of the request. To give another role, first change the request with
`permit.Elements.UpdateAccessRequestReviewerAsync`.

**Search for:** `_access_request`, `_operation_approval`, `_implicit_grant`,
`_copy_environment_async_result`

1.x:

```csharp 1.x
using PermitSDK.OpenAPI;
using PermitSDK.OpenAPI.Models;

static Task Deny(PermitClient api, string id)
{
    var review = new AccessRequestReviewDeny { Reviewer_comment = "no" };
    return api.Deny_access_requestAsync(id, "acme", "boss", "main", "live", "requests", review);
}
```

2.0:

```csharp 2.0
using PermitSDK.Api;

static Task Deny(Permit permit, string id)
{
    var review = new AccessRequestReviewDeny { ReviewerComment = "no" };
    return permit.AccessRequests.DenyAsync(
        config: "requests",
        user: "boss",
        tenant: "acme",
        request: id,
        review: review
    );
}
```

## Changes that the compiler finds

### Project and client

#### DOTNET-2-01 · .NET 10 or later

Version 2.0 runs on .NET 10 and 11. A project for .NET 8 or 9 fails to restore with `NU1202`. Set
its `TargetFramework` to `net10.0` or later, or [stay on 1.9](#stay-on-19).

A project for .NET 10 also gets warnings such as `NU1903` for packages that it uses only indirectly.
They name the package and can be there without this SDK.

#### DOTNET-2-20 · Namespaces and removed models

| 1.x | 2.0 |
| --- | --- |
| `PermitSDK` | `PermitSDK`: the client, its options, lists and exceptions |
| `PermitSDK.Models` | Gone. The types for checks are in `PermitSDK` |
| `PermitSDK.OpenAPI.Models` | `PermitSDK.Api` |
| `PermitSDK.PDP.OpenAPI`, `PermitSDK.NewAPI` | Gone |

`Role`, `Tenant`, `RoleAssignment` and `SyncedRole` of `PermitSDK.Models` are gone, with their
interfaces. Use the models of `PermitSDK.Api`, such as `RoleRead`. `CreateResourceException` is gone
too, see [DOTNET-2-50](#dotnet-2-50--a-question-with-an-empty-key-throws).

`Autogenerated` of a condition set is gone. It was `false` in every reply, and the API refuses a
create with `true`.

`PermitSDK.Api` was the class behind `permit.Api` and is a namespace now. A field or an argument of
that type gives `CS0118` or `CS0246`. Take the client itself instead.

#### DOTNET-2-21 · Options in place of constructor arguments

`new Permit(...)` takes a `PermitClientOptions`. `Permit.FromEnvironment()` takes all settings from
the environment variables of [DOTNET-2-10](#dotnet-2-10--environment-variables-count).

| 1.x argument | 2.0 option |
| --- | --- |
| `token` | `ApiKey` |
| `pdp` | `PdpUrl`, a `Uri` |
| `apiUrl` | `ApiUrl`, a `Uri` |
| `projectId`, `envId` | `Project`, `Environment`, as key or ID, only together |
| `defaultTenant` | `DefaultTenant` |
| `useDefaultTenantIfEmpty: false` | `DefaultTenant = null` |
| `raiseErrors` | Gone, see [DOTNET-2-02](#dotnet-2-02--a-failed-check-throws) |
| `debugMode`, `level`, `label`, `logAsJson` | Gone, see [DOTNET-2-16][logs] |

`Permit.DEFAULT_PDP_URL` and `Permit.DEFAULT_API_URL` are gone. Leave the option null to get the
default. An empty API key and half a pair of project and environment throw when the application
runs, see [DOTNET-2-10](#dotnet-2-10--environment-variables-count).

If your application has a namespace that begins with `Permit`, such as `Permit.Reports`, the
examples of this guide give `CS0118` there. Write `new PermitSDK.Permit(...)`.

1.x:

```csharp 1.x
var client = new Permit(
    token: Environment.GetEnvironmentVariable("PERMIT_API_KEY"),
    pdp: "http://pdp.internal:7766",
    raiseErrors: true
);
```

2.0:

```csharp 2.0
using var client = new Permit(
    new PermitClientOptions
    {
        ApiKey = Environment.GetEnvironmentVariable("PERMIT_API_KEY"),
        PdpUrl = new Uri("http://pdp.internal:7766"),
    }
);
```

#### DOTNET-2-30 · Config, Enforcer and LoggerConfig are gone

`permit.Config` and `permit.Enforcer` are gone, with their types. The checks are on the client. Code
that created an `Enforcer` or an `Api` from a `Config` creates a `Permit` client. A `Config` had
other defaults than the client: no default tenant. For such code set `DefaultTenant = null`, and
name the tenant in each resource, as in [DOTNET-2-08](#dotnet-2-08--a-check-needs-a-tenant).

#### DOTNET-2-32 · Newtonsoft.Json no longer arrives with the package

The package has no dependency on Newtonsoft.Json, `Microsoft.Extensions.Logging` or
`Microsoft.Extensions.Logging.Console` any more. If your own code uses one of them, add it to your
project:

```sh
dotnet add package Newtonsoft.Json
```

#### DOTNET-2-27 · Names of models and properties

Models and properties have .NET names. Most follow a pattern. The table also has the properties that
do not, and [a second table](docs/generated-clients.md#models-with-another-name) has the models:

| 1.x | 2.0 |
| --- | --- |
| `First_name`, `Created_at` | `FirstName`, `CreatedAt` |
| `Project_id`, `Environment_id` | `ProjectId`, `EnvironmentId` |
| `PaginatedResult_RoleRead_` | `Page<RoleRead>` |
| `Data`, `Total_count` | `Items`, `TotalCount` |
| `Extends` of a role | `ExtendedRoles` |
| `When` of a derived role | `Settings` |
| `Object` of a relationship tuple | `ObjectKey` |
| `Org_id`, `Env_id` of an audit log | `OrganizationId`, `EnvironmentId` |
| `Env` of an API key | `Environment` |
| `Target_env`, `New` of a copy of an environment | `TargetEnvironment`, `NewEnvironment` |
| `Access_request_details` | `Details` |
| `Element_config_id` | `ElementsConfigId` |
| `V1compat_...` | Gone |
| `ICollection<T>` | `IReadOnlyList<T>` |
| `IDictionary<string, T>` | `IReadOnlyDictionary<string, T>` |
| `object` for attributes | `IReadOnlyDictionary<string, object?>` in a request |
| `APIKeyRead`, `PDPConfigRead` | `ApiKeyRead`, `PdpConfigRead` |
| `BulkRoleUnAssignmentReport` | `BulkRoleUnassignmentReport` |
| `GroupReadSchema`, `GroupRead` | `GroupRead`, `GroupWithMembers` |
| `ElementsUserInviteRead` | `UserInviteRead` |
| `AuditLogModel`, `DetailedAuditLogModel` | `AuditLogRead`, `AuditLogDetailedRead` |
| `EmbeddedLoginRequestOutput` | `ElementsLogin` |

- Required properties of a request are `required`. The compiler names each one that is missing.
- A model cannot change after it is created. Set its properties in the initializer, or copy it with
  `with`.
- A credential in a model is a `Secret`. `Reveal()` returns its text, and `ToString()` hides it.

1.x:

```csharp 1.x
using PermitSDK.OpenAPI.Models;

var user = new UserCreate { Key = "user" };
user.First_name = "Ada";
```

2.0:

```csharp 2.0
using PermitSDK.Api;

var user = new UserCreate { Key = "user", FirstName = "Ada" };
```

### Checks and permissions

#### DOTNET-2-22 · Checks

`Check` is `CheckAsync`. The short form with texts stays as it is. `UserKey` is `User`, and
`ResourceInput` is `Resource`. Text and object can be mixed. The values of a context can have any
JSON type, so a `Dictionary<string, string>` becomes a `Dictionary<string, object?>`. Write the
attributes as such a dictionary too, because `Dictionary<string, dynamic>` gives the warning
`CS8619`.

The members have .NET names: `key`, `email`, `firstName`, `lastName` and `attributes` of a `UserKey`
are `Key`, `Email`, `FirstName`, `LastName` and `Attributes`. Those of a resource changed in the
same way. The constructor takes the key of a user and the type of a resource, and the initializer
sets the rest.

`customId` and `Roles` of a `UserKey` are gone. The PDP does not read them.

The first argument of the old `PermitSDK.Models.User` was the email address. The first argument of
the new `PermitSDK.User` is the key. Do not only change the `using` line.

1.x:

```csharp 1.x
using PermitSDK.Models;

var user = new UserKey("user", email: "user@example.com");
var document = new ResourceInput("document", key: "report-7", tenant: "acme");
var context = new Dictionary<string, string> { ["channel"] = "web" };
var allowed = await permit.Check(user, "read", document, context);
```

2.0:

```csharp 2.0
var user = new User("user") { Email = "user@example.com" };
var document = new Resource("document") { Key = "report-7", Tenant = "acme" };
var context = new Dictionary<string, object?> { ["channel"] = "web" };
var allowed = await permit.CheckAsync(user, "read", document, context);
```

#### DOTNET-2-23 · Bulk checks

`BulkCheck` and `BulkCheckVerbose` are `BulkCheckAsync`, and `CheckQuery` and `CheckQueryObj` are
one type, `CheckRequest`. Set its `Context` for values that only one check needs. The decisions
have the order of the checks. In place of `BulkCheckVerbose`, `checks.Zip(decisions)` pairs them.

To keep only the items that a user may see, use `FilterObjectsAsync`.

1.x:

```csharp 1.x
using PermitSDK.Models;

var checks = new List<CheckQuery>
{
    new CheckQuery("user", "read", "document:report-7", null),
    new CheckQuery("user", "edit", "document:report-7", null),
};
List<bool> decisions = await permit.BulkCheck(checks);
```

2.0:

```csharp 2.0
var checks = new List<CheckRequest>
{
    new("user", "read", "document:report-7"),
    new("user", "edit", "document:report-7"),
};
IReadOnlyList<bool> decisions = await permit.BulkCheckAsync(checks);
```

#### DOTNET-2-24 · Permissions of a user

`permit.Enforcer.GetUserPermissions(...)` is `permit.GetUserPermissionsAsync(...)`. The filters have
names now. An entry of the result is an `ObjectPermissions`.

1.x:

```csharp 1.x
var permissions = await permit.Enforcer.GetUserPermissions(
    "user",
    tenants: new[] { "acme" },
    resourceTypes: new[] { "__tenant", "document" }
);
```

2.0:

```csharp 2.0
var permissions = await permit.GetUserPermissionsAsync(
    new UserPermissionsQuery("user")
    {
        Tenants = ["acme"],
        ResourceTypes = ["__tenant", "document"],
    }
);
```

The filters select the same as in 1.x. To keep what the roles in a tenant allow, add the type
`__tenant` to a filter by type, and the tenant, such as `__tenant:acme`, to a filter by object.

### Management of users, tenants, roles and resources

#### DOTNET-2-25 · Services in place of permit.Api

Each kind of object has a service on the client, such as `permit.Users` or `permit.Roles`. The 38
methods of `permit.Api` are in the tables of the next sections. Every method that sends a request
ends in `Async` and takes a `CancellationToken` as its last argument. A method that returned nothing
still returns nothing.

#### DOTNET-2-26 · Role assignments

| 1.x `permit.Api` | 2.0 |
| --- | --- |
| `AssignRole` | `permit.RoleAssignments.AssignAsync` |
| `UnassignRole` | `permit.RoleAssignments.UnassignAsync`, with a `RoleAssignmentRemove` |
| `GetAssignedRoles` | `permit.RoleAssignments.ListAsync` |
| `ListAssignedRoles` | `permit.RoleAssignments.ListAllAsync` |

`permit.Users.ListAllAssignedRolesAsync` reads all assignments of one user.

The keys have names in place of an order. In 1.x the order of tenant and role differs between
`GetAssignedRoles` and `ListAssignedRoles`, so read each argument by its name in 1.x. The resource
instance is one text, `type:key`, in place of two arguments.

The filters are properties of `RoleAssignmentListOptions`. Those for users, roles and tenants take
several values. `GetAssignedRoles` always asks for the total count. In 2.0 `TotalCount` is null
unless you set `IncludeTotalCount`.

1.x:

```csharp 1.x
await permit.Api.AssignRole("user", "editor", "acme", "report-7", "document");
var page = await permit.Api.GetAssignedRoles("user", tenantKey: "acme");
Console.WriteLine(page.Total_count);
```

2.0:

```csharp 2.0
using PermitSDK.Api;

await permit.RoleAssignments.AssignAsync(
    new RoleAssignmentCreate
    {
        User = "user",
        Role = "editor",
        Tenant = "acme",
        ResourceInstance = "document:report-7",
    }
);
var page = await permit.RoleAssignments.ListAsync(
    new RoleAssignmentListOptions
    {
        Users = ["user"],
        Tenants = ["acme"],
        IncludeTotalCount = true,
    }
);
Console.WriteLine(page.TotalCount);
```

#### DOTNET-2-43 · Users

| 1.x `permit.Api` | 2.0 |
| --- | --- |
| `CreateUser` | `permit.Users.CreateAsync` |
| `GetUser` | `permit.Users.GetAsync` |
| `SyncUser` | `permit.Users.SyncAsync` |
| `DeleteUser` | `permit.Users.DeleteAsync` |

`SyncAsync` returns a `UserSyncResult`. Its `User` is what `SyncUser` returned, and `Created` tells
whether the user is new.

1.x:

```csharp 1.x
using PermitSDK.OpenAPI.Models;

UserRead user = await permit.Api.SyncUser(new UserCreate { Key = "user", First_name = "Ada" });
```

2.0:

```csharp 2.0
using PermitSDK.Api;

var result = await permit.Users.SyncAsync(new UserCreate { Key = "user", FirstName = "Ada" });
UserRead user = result.User;
```

#### DOTNET-2-44 · Tenants

| 1.x `permit.Api` | 2.0 |
| --- | --- |
| `CreateTenant` | `permit.Tenants.CreateAsync` |
| `GetTenant` | `permit.Tenants.GetAsync` |
| `ListTenants` | `permit.Tenants.ListAsync` or `ListAllAsync` |
| `UpdateTenant` | `permit.Tenants.UpdateAsync` |
| `DeleteTenant` | `permit.Tenants.DeleteAsync` |

`ListTenants(search, page, perPage)` takes its arguments as `TenantListOptions` now. It always asked
for the total count. In 2.0 `TotalCount` is null unless you set `IncludeTotalCount` to true.

1.x:

```csharp 1.x
using PermitSDK.OpenAPI.Models;

await permit.Api.UpdateTenant("acme", new TenantUpdate { Name = "Acme" });
```

2.0:

```csharp 2.0
using PermitSDK.Api;

await permit.Tenants.UpdateAsync("acme", new TenantUpdate { Name = "Acme" });
```

#### DOTNET-2-42 · Roles and resource roles

| 1.x `permit.Api` | 2.0 |
| --- | --- |
| `CreateRole` | `permit.Roles.CreateAsync` |
| `GetRole` | `permit.Roles.GetAsync` |
| `ListRoles` | `permit.Roles.ListAsync` or `ListAllAsync` |
| `UpdateRole` | `permit.Roles.UpdateAsync` |
| `DeleteRole` | `permit.Roles.DeleteAsync` |
| `CreateResourceRole` | `permit.ResourceRoles.CreateAsync` |
| `GetResourceRole` | `permit.ResourceRoles.GetAsync` |
| `UpdateResourceRole` | `permit.ResourceRoles.UpdateAsync` |
| `DeleteResourceRole` | `permit.ResourceRoles.DeleteAsync` |

`ListRoles(search, page, perPage)` takes its arguments as `RoleListOptions` now. It always asked for
the total count. In 2.0 `TotalCount` is null unless you set `IncludeTotalCount` to true.

`Extends` of a role is `ExtendedRoles`, and `Granted_to` is `GrantedTo`.

1.x:

```csharp 1.x
using PermitSDK.OpenAPI.Models;

var role = new RoleCreate
{
    Key = "editor",
    Name = "Editor",
    Permissions = new List<string> { "document:edit" },
    Extends = new List<string> { "viewer" },
};
await permit.Api.CreateRole(role);
```

2.0:

```csharp 2.0
using PermitSDK.Api;

var role = new RoleCreate
{
    Key = "editor",
    Name = "Editor",
    Permissions = ["document:edit"],
    ExtendedRoles = ["viewer"],
};
await permit.Roles.CreateAsync(role);
```

#### DOTNET-2-41 · Resources and actions

| 1.x `permit.Api` | 2.0 |
| --- | --- |
| `CreateResource` | `permit.Resources.CreateAsync` |
| `GetResource` | `permit.Resources.GetAsync` |
| `UpdateResource` | `permit.Resources.UpdateAsync` |
| `DeleteResource` | `permit.Resources.DeleteAsync` |
| `CreateResourceAction` | `permit.ResourceActions.CreateAsync` |
| `GetResourceAction` | `permit.ResourceActions.GetAsync` |
| `UpdateResourceAction` | `permit.ResourceActions.UpdateAsync` |
| `DeleteResourceAction` | `permit.ResourceActions.DeleteAsync` |

The arguments are the same. `Roles` and `Relations` of a resource are dictionaries, so a call can
now define roles and relations. In 1.x their types, `RolesBlock` and `RelationsBlock`, are empty. An
attribute in a request is an `AttributeBlockEditable`, and no longer an `AttributeBlock`.

1.x:

```csharp 1.x
using PermitSDK.OpenAPI.Models;

var resource = new ResourceCreate
{
    Key = "document",
    Name = "Document",
    Actions = new Dictionary<string, ActionBlockEditable> { ["read"] = new() },
};
await permit.Api.CreateResource(resource);
```

2.0:

```csharp 2.0
using PermitSDK.Api;

var resource = new ResourceCreate
{
    Key = "document",
    Name = "Document",
    Actions = new Dictionary<string, ActionBlockEditable> { ["read"] = new() },
};
await permit.Resources.CreateAsync(resource);
```

#### DOTNET-2-45 · Resource instances and relationship tuples

| 1.x `permit.Api` | 2.0 |
| --- | --- |
| `CreateResourceInstance` | `permit.ResourceInstances.CreateAsync` |
| `GetResourceInstance` | `permit.ResourceInstances.GetAsync` |
| `ListResourceInstances` | `permit.ResourceInstances.ListAsync` or `ListAllAsync` |
| `UpdateResourceInstance` | `permit.ResourceInstances.UpdateAsync` |
| `DeleteResourceInstance` | `permit.ResourceInstances.DeleteAsync` |
| `CreateRelationshipTuple` | `permit.RelationshipTuples.CreateAsync` |
| `ListRelationshipTuples` | `permit.RelationshipTuples.ListAsync` or `ListAllAsync` |
| `DeleteRelationshipTuple` | `permit.RelationshipTuples.DeleteAsync` |

`ListResourceInstances(resourceId, page, perPage)` takes its arguments as
`ResourceInstanceListOptions` now, and can list the instances of all resources.
`ListRelationshipTuples` takes its filters as `RelationshipTupleListOptions`, so their order no
longer matters. Both always asked for the total count. In 2.0 `TotalCount` is null unless you set
`IncludeTotalCount` to true.

| 1.x argument of `ListRelationshipTuples` | 2.0 option |
| --- | --- |
| `tenantId` | `Tenant` |
| `subjectId` | `Subject` |
| `relationId` | `Relation` |
| `objectId` | `ObjectKey` |
| `objectTypeId` | `ObjectType` |
| `subjectTypeId` | `SubjectType` |

`Object` of a tuple is `ObjectKey`.

1.x:

```csharp 1.x
using PermitSDK.OpenAPI.Models;

var tuple = new RelationshipTupleCreate
{
    Subject = "folder:finance",
    Relation = "parent",
    Object = "document:report-7",
};
await permit.Api.CreateRelationshipTuple(tuple);
```

2.0:

```csharp 2.0
using PermitSDK.Api;

var tuple = new RelationshipTupleCreate
{
    Subject = "folder:finance",
    Relation = "parent",
    ObjectKey = "document:report-7",
};
await permit.RelationshipTuples.CreateAsync(tuple);
```

### Elements and generated clients

#### DOTNET-2-28 · Elements login

`permit.Elements.LoginAs` is `permit.Elements.LoginAsUserAsync`, and its result is an
`ElementsLogin`. `RedirectUrl` and `Token` are a `Secret`. `Content["url"]` is gone, because it was
the same as `RedirectUrl`. `ErrorCode` is a `long?`.

`ElementsToken` is new. Return it to the browser in place of the URL if the login method there is
`supportsPrivateBrowser`.

1.x:

```csharp 1.x
var login = await permit.Elements.LoginAs("user", "acme");
string url = login.RedirectUrl;
```

2.0:

```csharp 2.0
var login = await permit.Elements.LoginAsUserAsync("user", "acme");
string url = login.RedirectUrl.Reveal();
```

#### DOTNET-2-29 · Generated clients

`PermitClient` of `PermitSDK.OpenAPI`, `PermitSDK.PDP.OpenAPI` and `PermitSDK.NewAPI` is gone.
[The list of all calls](docs/generated-clients.md) names the 2.0 method for each call of the first
two. The third is an older copy of the API client, with many routes that the API spec no longer has.
Use the 2.0 method for the same task.

- An old call names its project and its environment. In 2.0 they come from the API key. If they are
  not those of the key, use `permit.WithScope("main", "live")`. Without it, the call acts on the
  environment of the key.
- An old client sends only the headers of its `HttpClient`. The new one always sends its `ApiKey`.
  For calls with another key, create a second `Permit` client.

82 of the calls have no method in 2.0, for example those that manage the members of an organization.
The list has the REST call for each. Send it with your own `HttpClient`:

```csharp 2.0
using System.Net.Http;
using System.Net.Http.Headers;

var apiKey = Environment.GetEnvironmentVariable("PERMIT_API_KEY");
using var http = new HttpClient();
using var request = new HttpRequestMessage(HttpMethod.Get, "https://api.permit.io/v2/members");
request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
using var response = await http.SendAsync(request);
response.EnsureSuccessStatusCode();
var members = await response.Content.ReadAsStringAsync();
```

These properties of the old clients are gone too. If nothing replaces one that you need, send the
request in the same way.

| 1.x | 2.0 |
| --- | --- |
| `Debug`, `Query` in the result of a check | Nothing. A check returns only the decision |
| `Created_by_member` of an API key | Nothing |
| `Members` of `EnvironmentStatistics` | Nothing |
| `Client_secret` of a PDP config | `permit.ApiKeys.GetEnvironmentKeyAsync`, or `permit.ApiKeys.GetAsync` for a key that you added |
| `Organization_id` of `APIKeyScopeRead` | `OrganizationId` of any object that the key can read, such as a project or a role |
| `Relationships` of a resource instance | `permit.ResourceInstances.ListDetailedAsync` |
| `Subject_details`, `Relation_details`, `Object_details`, `Tenant_details` of a relationship tuple | `permit.RelationshipTuples.ListDetailedAsync` |
| `Type` of `WebhookCreateWithElements` | Nothing. It had only one value |
| `AdditionalProperties` | Nothing. A model leaves out the fields of a reply that it does not know |

`Get_resource_instance` with `detailed: true` is `permit.ResourceInstances.ListDetailedAsync` too.
For `document:report-7`, set `Resource` to `document` and `Search` to a list with `report-7`. If
there is no such instance, the page is empty, and nothing throws.

No reply fills these properties, and they are gone as well:

- `Raw_data` of `AuditLogModel`. `permit.AuditLogs.GetAsync` returns `RawData`.
- `Created_at` and `Reason` of an audit log. `Timestamp` is the time of the decision.
- `Id` and `Created_at` of `AuditLogObjectsModel`, and `Roles` of its user. `AssignedRoles` has the
  keys of the roles.
- `Avp_policy_store_id` of an environment and `Opal_server_access_token` of a PDP config.
- `Relation_name` and `Description` of a relation in a `ResourceRead`. `permit.ResourceRelations`
  returns the name and the description.

#### DOTNET-2-31 · Types without a use

These types had no use in any call and are gone without a replacement: `ActionProperties`,
`ISyncedUser`, `Permissions`, `PermitCheckQuery`, `ResourceType` and `SyncedUser` of
`PermitSDK.Models`, and `PermissionCheckException`.

## DOTNET-2-40 · Verify the upgrade

Run these against a test environment:

1. One check that is allowed and one that is denied, with the user, tenant and context of a real
   request.
2. The same request with the PDP stopped. Access stays closed, and the user gets the answer that you
   chose in [DOTNET-2-02](#dotnet-2-02--a-failed-check-throws).
3. One bulk check with both decisions in it.
4. One list with a filter and more than 30 items.
5. One user with attributes, written and read back.

[logs]: #dotnet-2-16--logs-go-to-the-applications-logger
