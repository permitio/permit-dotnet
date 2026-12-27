# Add an API operation

Each operation that the SDK covers has a public method. This page shows how to write one, with
`ConditionSetsService` as the example. `GuideTests` checks that the code here is the code of that
service.

The path, the server, the retry rule and the page limit of an operation come from
[`operations.json`][specs], through the generated `Routes`. A service never repeats them. The names
come from there too: `ConditionSets` and `GetAsync` mean `permit.ConditionSets.GetAsync(...)`.

## The service

A service is a public class in the namespace `PermitSDK`. It isn't sealed, all its methods are
virtual, and it has a protected constructor, so that a customer can write a test double.

```csharp
private readonly Caller caller;

internal ConditionSetsService(Caller caller) => this.caller = caller;

/// <summary>
/// Creates a service for test doubles. A method that the double does not override throws
/// <see cref="InvalidOperationException"/>.
/// </summary>
protected ConditionSetsService()
    : this(Caller.OfTestDouble) { }
```

The client has a property for it, in `Permit.cs`:

```csharp
/// <summary>The user sets and resource sets of an environment.</summary>
public virtual ConditionSetsService ConditionSets => new(caller);
```

## Read, create, update and delete

`caller.SendAsync` sends a `Call`: the route, and a key for each placeholder of its path. The last
argument of every method is an optional `CancellationToken`.

```csharp
public virtual Task<ConditionSetRead> GetAsync(
    string conditionSet,
    CancellationToken cancellationToken = default
) =>
    caller.SendAsync(
        new Call(Routes.ConditionSets.Get, conditionSet),
        ConditionSetRead.ReadJson,
        cancellationToken
    );
```

`WithBody` adds a body, and refuses null:

```csharp
new Call(Routes.ConditionSets.Update, conditionSet).WithBody(
    update,
    ConditionSetUpdate.WriteJson
),
```

Without a reader, the call returns once the API has accepted it:

```csharp
public virtual Task DeleteAsync(
    string conditionSet,
    CancellationToken cancellationToken = default
) => caller.SendAsync(new Call(Routes.ConditionSets.Delete, conditionSet), cancellationToken);
```

If `reply` in `operations.json` is `list`, the API gives everything in one reply. The reader is then
`JsonInput.List(ConditionSetRead.ReadJson)`, and the method returns an `IReadOnlyList<T>`.

## Lists with pages

If `reply` is `page`, the operation gets two methods with the same options:

```csharp
caller.ListAsync(
    new Call(Routes.ConditionSets.List),
    options,
    ConditionSetRead.ReadJson,
    cancellationToken
);
```

```csharp
caller.ListAllAsync(
    new Call(Routes.ConditionSets.List),
    options,
    ConditionSetRead.ReadJson,
    cancellationToken: cancellationToken
);
```

A list without filters takes `ListOptions`. A list with filters has a record of its own:

```csharp
internal override void AddFilters(Query query) =>
    query
        .AddFilter("search", Search)
        .AddFilter("type", Type?.Value)
        .Add("include_total_count", IncludeTotalCount ? "true" : null);
```

`AddFilter` refuses a blank value. Use `Add` only for a parameter that isn't a filter.

Some lists filter by the values of attributes: see `attribute-filter` in
[`behaviour.json`](../api-specs/behaviour.json). Their options have a map of them, which
`AddAttributes` adds to the query.

Options with a list, a map or a filter for personal data override `ToString` with `ModelText`, as
`RoleListOptions` does. Hide with `Redact` what the model of the same objects hides.
`ListOptionsTests` finds a text that shows a type name in place of the values.

A loop over all pages ends at the first empty page. Some routes leave items out after they counted
them, so that one of their pages can be empty before the end. Pass `countsMissing: true` for those.
The loop then goes on until it has read as many pages as the total count needs.

## Writes that the PDP can wait for

With `FactsViaPdp`, the client sends an operation with a `pdpRoute` in `operations.json` to the
PDP. The method stays the same. Its service gets one more method, which returns the service with a
wait. Name the methods that can wait in its help text.

```csharp
public virtual UsersService WithWaitForSync(TimeSpan timeout, SyncPolicy? policy = null) =>
    new(caller.WithWaitForSync(timeout, policy));
```

The help text of each such method refers to it. `ServiceTests` checks that these methods wait, and
that such a service refuses all others. `Calls.ClientOf(server, factsViaPdp: true)` returns a
client for a test.

## Rules

- **Keys.** Pass a key as the customer gave it. The route encodes it, and refuses one that cannot
  be one part of a path.
- **Project and environment.** Leave them out if the path starts with them. The client adds those of
  its scope. The operations of `Projects`, `Environments` and `ApiKeys` name them as ordinary keys.
- **Several keys of the same kind.** Take a model with named properties, not two texts that can
  change places.
- **A body with a single list.** Take the list and not a model, and write it with `ListBodies`.
  For a bulk call use `WithItems` in place of `WithBody`. It refuses an empty list.
- **Parameters that aren't filters.** Set them with `Query = new Query().Add(name, value)`. A list
  keeps them on every page.
- **Tasks.** If an operation has the parameter `wait`, take a `TimeSpan` and pass it to
  `WithTaskWait`. A task that failed or isn't done doesn't throw, so the help text says to check its
  `Status`.
- **Errors.** Throw nothing yourself. The transport turns each failure into a `PermitException` that
  names the method.
- **Credentials.** No exception and no log can show one, even if the server sends it back. Set
  `Token` for a token that replaces the API key, `Secrets` for a credential in the body, a header or
  the query, and `PossibleSecrets` for values that are mostly ordinary text. Test it with an error
  that repeats the credential.
- **Another retry rule.** Change the rule in `operations.json`. Only if it depends on the values of
  one call, write `call with { Route = route with { Retry = Retry.AfterRefusal } }`. The `note` of
  the operation says when. The case today is `RoleAssignments.AssignAsync` and
  `Users.AssignRoleAsync`, when the assignment also adds the user to the tenant.
- **Help texts.** Describe the method, its arguments, and the exceptions that a customer can act on.
  Say what the API does that a customer wouldn't expect. The text of the service has an example of
  what customers do with it, see [Build the reference][reference].
- **A missing object after a repeated DELETE.** An earlier attempt may have deleted the object. The
  client then counts status 404 as done, but only if the call has no body. So the text of
  `PermitNotFoundException` says "unless an earlier attempt of this call may have deleted it" for a
  DELETE without a body, and never for one with a body. `ServiceTests` checks this.

## Tests

`ServiceTests` finds every method of every service. It checks that the method sends its own
operation, and sends nothing once it is cancelled. `PagingTests`, `CallerTests` and the tests of the
transport cover pages, the scope, time limits and repeated requests.

`CompletenessTests` checks every public method of the compiled SDK. It must be virtual, end with an
optional `CancellationToken`, be in `methods.json` and have a test of its own. For that, a test
calls the method, and a client of `Calls.ClientOf` gets a good reply to the operation of the
method. For a method that reads all pages, the client gets more than one. That check needs what all
other tests sent, so it fails if you run it alone.

So a test of a service checks what is its own: the path with its keys in the right order, the query,
the body and what the method returns.

```csharp
[Fact]
public async Task Reads_a_condition_set()
{
    using var server = new RawServer(RawServer.Status(200, Set));
    using var permit = Calls.ClientOf(server);
    var set = await permit.ConditionSets.GetAsync("a b", Stop);
    Assert.Equal("text", set.Key);
    Assert.Equal($"GET {Sets}/a%20b HTTP/1.1", Assert.Single(server.Requests).Line);
}
```

`Calls.SampleOf("ConditionSetRead")` returns the JSON of a model with a value in each field. Give
each key of a path another value, so that the test sees when two change places.

## Before you commit

1. Create each new options type in [`tests/CustomerApp`][customer], and call each new method in the
   file of its service in the folder `Calls`. Pass all arguments, and name the type of the result.
2. For a new service, add one call to [`tests/TrimmedApp/ServiceCalls.cs`][trimmed], preferably a
   write with a body and a reply. CI makes it after trimming and with Native AOT. A test fails for a
   service without a call.
3. Update `api/Permit.txt` and `api/Behaviour.txt` and review their diffs, see
   [Change the public API][api].
4. If a method acts differently from its 1.x method and the compiler does not say so, add an entry
   to `MIGRATION.md` and its lines to [`tests/MigrationSample`][sample].
5. Break the new code on purpose, and check that a test fails.
6. Run the checks of [Contributing](../CONTRIBUTING.md#build-and-test-locally).

[api]: ../CONTRIBUTING.md#change-the-public-api
[customer]: ../tests/CustomerApp
[reference]: ../CONTRIBUTING.md#build-the-reference
[sample]: ../tests/MigrationSample/README.md
[specs]: ../api-specs/README.md#decide-about-an-operation
[trimmed]: ../tests/TrimmedApp/ServiceCalls.cs
