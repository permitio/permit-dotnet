# Design decisions

This page lists the design decisions of the .NET SDK 2.0, most of them with the reason. A change
that goes against one of them changes this page in the same pull request.

What the SDK covers is decided per operation, in [`api-specs/operations.json`][registry].

## Platform and package

- **.NET 10 and 11.** The SDK supports the versions of .NET that Microsoft supports. It has no .NET
  Standard build.
- **Names.** The package is `Permit`, the namespace is `PermitSDK` and the client is the class
  `Permit`. No namespace has a part that is called `Permit`, because it would hide the class.
- **Dependencies follow the runtime.** A `Microsoft.Extensions` package has the major version of
  the target framework, such as 10.0.x for .NET 10. A newer major version would force an app that
  is up to date to change its other packages.
- **System.Text.Json only.** It is part of .NET. The SDK calls its reader and its writer directly,
  without reflection, so it works with trimming and Native AOT. The SDK supports both, and tests
  them.
- **Own models, generated from the pinned specs.** A small generator in this repository writes them,
  with the code that reads and writes them, to the namespace `PermitSDK.Api`. So a model can keep an
  enum value that it does not know, hide a credential in `ToString()` and carry the corrected
  documentation. The generated code is committed, and a check compares it.

## Shape of the API

- **Services on the client.** `permit.Users.CreateAsync(...)`. Decisions such as `CheckAsync` are
  on the client itself.
- **Asynchronous only.** Every method that sends a request ends in `Async`, and its last argument
  is a `CancellationToken`. A blocking version would have to block a thread.
- **Two methods for a list.** `ListAsync` returns one page, and `ListAllAsync` an
  `IAsyncEnumerable<T>` that reads page after page until one is empty. Filters are named properties
  of an options object, never arguments by position.
- **Only an empty page ends a list.** The counts of the API have several meanings, and a page can be
  short before the end. A reply that equals the one before it is left out, and the second repeat in
  a row ends the list, because some route could ignore the page number. The cost: a list ends too
  early, without an error, if a full page of new items gets in front of the others twice in a row
  during the loop. In a list with a total count, new items change the reply, so the list goes on,
  and the items of a repeated page come twice, unless the same reply comes three times in a row.
  That is possible with many audit logs, because their count is then an estimate.
- **Only the loop over audit logs leaves out repeats by ID.** Every decision adds an audit log at
  the start of that list, so repeats are normal there. The loop keeps the IDs that it has returned,
  at most the 10,000 that the API lists. A page with only such IDs does not end it, unless the same
  reply comes three times in a row.
- **The API decides the page size.** Without `PerPage`, `ListAsync` sends no size and gets the 30
  items that the API returns by default, as in the Java and Go SDKs. `ListAllAsync` reads every
  item, so it asks for the largest page.
- **`IncludeTotalCount` stays.** The API marks its parameter as deprecated, but names no
  replacement, and seven lists give a total count only with it. `ListAllAsync` works without it.
- **A blank filter is refused.** A value that got lost would otherwise change the question.
- **Text for a key.** An argument that is one key is a `string`. A request with several keys of the
  same kind takes a model, so that they cannot change places.
- **Short forms of a check.** `CheckAsync("user", "read", "document:report-7")` works without a
  model. The text is split at the first colon.
- **Exceptions start with `Permit`.** Applications and .NET already use names such as
  `NotFoundException`. The status is an `int`, because a server can send one that .NET has no name
  for. The constructors are public, so that a test double can throw each exception.
- **An exception names the method that was called.** `Operation` and the log say
  `Users.GetAsync`, not the ID of the operation in the spec. This name, the path and the retry rule
  come from `operations.json` through one generated file, so no service repeats them.
- **Virtual methods, no interfaces.** A test double derives from the client or a service. An
  interface would make each new method a breaking change.
- **No method for other requests.** The operations that `operations.json` excludes have no method,
  and the client cannot send a request that you build yourself.
- **Options win over environment variables, and those over defaults.** An empty variable counts as
  not set. The client copies the options when it is created.
- **No extension for dependency injection.** One line registers the client, with the logging and
  the disposal of the container:

  ```csharp
  services.AddSingleton(sp => new Permit(options, sp.GetRequiredService<ILoggerFactory>()));
  ```

## Decisions of the PDP

- **An answer is `true` or `false`, and everything else throws.** No failure turns into `false`, an
  empty list or an empty map. The caller decides what to do when the PDP gives no answer.
- **Only status 200 answers a question.** The spec of the PDP has no other success status for its
  questions. A write of a fact and a call to the API can have each status from 200 to 299.
- **A bulk check has one answer for each check.** Another number of answers throws. An empty list
  of checks sends nothing.
- **Three levels of context.** The context of a check wins over that of the bulk call, which wins
  over that of the client.
- **A check needs a tenant.** It comes from the resource, or from the default tenant of the client.
  Without either, the client refuses the check before it sends it. A check in all tenants needs
  none, and the client adds none to it.
- **A key of a check is never blank.** The client refuses a blank key, and also a `Key` or a
  `Tenant` that is set to null. A key that got lost would otherwise change the question.
- **A test double needs one method.** `FilterObjectsAsync` calls the virtual `BulkCheckAsync`, so
  a class that overrides the checks filters by them too.
- **AuthZEN gets no default tenant.** AuthZEN has no field for a tenant, so `Tenant` of an
  `AuthZenResource` is sent as its property `tenant`. The client refuses a property of that name,
  so that a resource has only one tenant. A stored attribute of that name is left out of the
  results of a search.
- **An AuthZEN search returns the results of all pages.** One time limit covers them. A page that
  names an earlier page as the next one throws.
- **Two parts of AuthZEN are left out, as in the Java SDK.** These are the options of a bulk
  evaluation and the properties of an action.

## Requests

- **HTTP/1.1.** The client keeps separate connections to the API and to the PDP.
- **No `HttpClient` option.** `ConfigureHandler` sets a proxy, TLS and the connection pool.
  Redirects, repeated requests and time limits belong to the SDK, and an `HttpClient` from outside
  would bring its own.
- **No option for headers of your own.** A proxy or a gateway has to add them to the requests. An
  option can come later without a breaking change.
- **Redirects are not followed.** The API key and the question go only to the configured addresses.
  Cookies are not kept. The `Credentials` of the handler are not used, because .NET would answer a
  401 with a second request. `ConfigureHandler` cannot change any of this.
- **No proxy for a server on the same machine.** The proxy variables of the environment do not apply
  to a loopback address, `localhost` and the names under it, such as `pdp.localhost`.
- **A key is one part of a path.** It is encoded, and the client refuses a key that cannot be one
  part: blank, `.`, `..`, or with a `/`, a control character or half of a surrogate pair. In a call
  to the PDP it also refuses a backslash, `?` or `#`, an escape such as `%2F`, and a `;` at the
  end. Tests with generated keys hold both rules.
- **One time limit for a call.** It covers every attempt, the waits between them and the body of
  the reply. If the next wait does not fit into it, the call ends at once with the failure that it
  has.
- **The project and the environment come from the API key.** The first call that needs them asks
  the API, and the client keeps the answer. Calls that come meanwhile wait for the same request.
  It has a time limit of its own, and a caller that cancels does not end it. `WithScope` chooses
  another environment. The PDP does not follow, because it only has the data of its own
  environment.
- **A lost reply about the scope does not hold up later calls.** If the request for the scope has
  no result after 5 seconds, the next call sends another one, and later calls wait for that. So
  while none of them ends, a client sends at most one in 5 seconds. The first scope that comes ends
  the wait of all calls, and the client keeps it. A failure ends only the calls that wait for the
  request that failed, and the next call asks again.
- **A project and an environment only together.** This holds for the options and `WithScope`. No
  call uses a project alone, so every call that needs the scope would throw.
- **A request is repeated only if that is safe.** `retry` in `operations.json` says when. A create
  that the API may have done is not sent again. To be cautious, that also holds for one whose
  connection never opened, as in the Java SDK.
- **Every status from 500 to 599 can be repeated.** A request that is safe to repeat is sent again
  after each of them, not only after 500, 502, 503 and 504, because gateways use 520 to 599 for
  short failures.
- **The status of an error counts without its body.** If the body cannot be read, the status still
  decides the type of the exception and whether the request is sent again. A success without its
  whole body is a lost reply.
- **Each failure of a request is a `PermitException`.** This holds for every exception that .NET
  throws while it sends a request or reads the reply, for example for a body that it cannot
  decompress. The exception of .NET is the inner one. Only your own cancellation and a disposed
  client have other exceptions. Of these failures, only a lost connection or reply is worth another
  attempt, and a body that cannot be decompressed counts as a lost reply. Any other exception ends
  the call at once. It comes from a setting that .NET does not support, such as the scheme of a
  proxy, or from your own code in `ConfigureHandler`. Two failures look like a lost reply although
  the API got no request, so a delete can return without having deleted anything. One is an
  `InvalidDataException` of that code, or an `HttpRequestException` that names no connection error,
  as after a failed token request. The other is a proxy for `https` that closes the connection
  before it has answered the `CONNECT` request.
- **Only a GET has no content object.** When a connection ends without a reply, the handler of .NET
  sends a request without a content object up to three times more by itself. So the server gets such
  a GET up to 16 times with 3 retries, and up to 4 times with none. A GET changes nothing, and
  [RFC 9110][length] advises against a `Content-Length` in it. Every other request has a content
  object, even an empty one with `Content-Length: 0`, so only the SDK decides whether to repeat it.
- **Deleting something that is not there throws.** The exception is a call whose earlier attempt
  ended without a clear answer: it may have deleted the object itself, so a 404 of the API then
  counts as done. A delete with a body throws also then, because the 404 can be about another
  object that the body names. For a relationship tuple and the members of a group the API gives no
  404, so deleting one twice succeeds.
- **Disposing the client ends its calls.** A call in progress throws `ObjectDisposedException`, as
  a later one does. A view of the client shares its connections, and disposing the view ends only
  the calls of the view and of the views that were made from it.
- **Null in an update is not sent.** An update sends only the properties that are set. A
  property of its own, such as `ClearEmail`, clears a value. It exists only where the API clears it.
  `behaviour.json` has the evidence. `JwksConfig` has none for `Ttl`: a null TTL is not offered,
  because nobody needs it. `UserInviteUpdate` replaces the whole invite, so its nulls are sent.
- **An attribute has a value that JSON has.** It can be text, a number, `true`, `false`, null,
  a list or a map. A time is a `DateTimeOffset`: the client refuses a `DateTime`, which does not
  always say its time zone. It also refuses a collection that would lose its keys as a list, such as
  a lookup, and the empty one too, so that the first test finds it. A value of .NET in a `JsonNode`
  has the same rules, and the client writes it itself, without a converter that the node can have.
- **A write takes no number of 2^64 or more.** The client also refuses one below -2^63, and asks for
  a text. This holds for attributes, settings and conditions.
- **Facts through the PDP are a choice.** With `FactsViaPdp`, the writes with a `pdpRoute` go to
  the PDP, which can wait until it has the change. Reads and all other operations go to the API.
  Those writes have the time limit of the API, which does their work, and the wait comes on top.
- **The client refuses a wait that nothing would do.** That is `WaitForSync` without
  `FactsViaPdp`, and a method that cannot wait on a service from `WithWaitForSync`. The customer
  would otherwise rely on a wait that did not happen.
- **Facts through the PDP belong to its own environment.** The client refuses `FactsViaPdp`
  together with `Project`, and such a write on a client from `WithScope`.

## Replies

- **Unknown is allowed, missing is not.** An unknown field is ignored, and an unknown enum value
  keeps its text, because the API adds both without a new version. A missing required field throws
  and names the field.
- **JSON is read strictly.** A reply with the same field twice is refused.
- **Values stay as sent.** A 64-bit integer keeps every digit, a time without a zone is in UTC, and
  an ID is text.
- **Credentials stay out of texts.** The API key, tokens and secrets appear in no log line,
  exception or `ToString()`. This includes a secret in a request that the server repeats in its
  error, also if the server encodes some of its characters for JSON, a URL or HTML. Of a URL that
  can hold a credential, the login, the path, the query and the fragment are hidden by themselves
  too. So is what follows the first word of a header, because that word can be a scheme such as
  `ApiKey`. The client looks for whole secrets, so the rest of one that the server cuts stays in
  the message. It decodes a text once, so a secret that the server encodes twice stays too, and so
  does a query in which the server reads a `+` as a space. A setting, a header or a URL that a
  caller stores can hold a credential, but most hold ordinary text. So they are hidden in an error
  only if they have 8 characters or more. The setting `resource` of an Elements configuration is a
  key, and an error shows it. The error in the result of a copy, `ErrorDetails`, shows its message
  as the API wrote it, because a log needs it.
- **The conditions of a condition set are shown.** They are rules, and a log needs them. But a
  condition can compare with the email of a person, and `ToString()` then shows that email.

## Tests and releases

- **The published specs are pinned.** A build never depends on a server. A weekly job reports what
  changed, and a refresh is a reviewed pull request. See [`api-specs/README.md`][specs].
- **Version 1.x ends with 2.0.** Fixes go into the newest major version.

[length]: https://www.rfc-editor.org/rfc/rfc9110.html#section-8.6
[registry]: ../api-specs/operations.json
[specs]: ../api-specs/README.md
