# Changelog

See [NuGet](https://www.nuget.org/packages/Permit#versions-body-tab) for the complete
package history and [GitHub releases](https://github.com/permitio/permit-dotnet/releases)
for release notes.

## [2.0.0](https://github.com/permitio/permit-dotnet/compare/1.9.0...2.0.0)

Version 2.0 is a new client. The [migration guide](MIGRATION.md) lists each change with an ID, and
starts with those that the compiler does not find. The package contains the guide, and a skill with
which a coding agent can apply it.

Version 1.x is deprecated and gets no more fixes.

### Breaking changes

- The package needs .NET 10 or later.
- A call that fails throws a `PermitException`. `CheckAsync` returns only a decision of the PDP, and
  never `false` for a failure. The setting `raiseErrors` is gone.
- The client is `new Permit(PermitClientOptions)` or `Permit.FromEnvironment()`. It reads
  `PERMIT_API_KEY`, `PERMIT_API_URL` and `PERMIT_PDP_URL`, and is `IDisposable`.
- The methods end in `Async` and take a `CancellationToken`. `permit.Api` has become a service for
  each part of the API, such as `permit.Users`.
- The generated clients in `PermitSDK.OpenAPI`, `PermitSDK.PDP.OpenAPI` and `PermitSDK.NewAPI` are
  gone. The services have their operations, and [a table](docs/generated-clients.md) names the new
  method for each old one.
- Lists take their filters as named options. `ListAsync` returns one page, and `ListAllAsync` reads
  page after page.
- A call can take 30 seconds with all of its attempts. In 1.x, one request can take 100 seconds.
- `Newtonsoft.Json` no longer arrives with the package. The models have no attributes for a JSON
  serializer.

### Added

- `FilterObjectsAsync`, `CheckInAllTenantsAsync`, `CheckUrlAsync`, `GetUserTenantsAsync` and
  `GetAuthorizedUsersAsync`, and the AuthZEN API of the PDP as `permit.AuthZen`.
- Services for more of the Permit API, for example for groups, condition sets, projects,
  environments, API keys, audit logs and the configurations of PDPs.
- The client sends a request again after a failure, if that is safe.
- `FactsViaPdp` and `WaitForSync`, for a check that needs a change right after the write.
- `WithScope` for another project or environment, and `WithTimeout` for another time limit, on the
  same connections.
- Logs in the `ILoggerFactory` of the application, without keys, headers or bodies.
- Support for trimming and Native AOT.
- Constructors for test doubles of the client and its services.
- A [reference](https://permitio.github.io/permit-dotnet/) of all types and methods.

## [1.9.0](https://github.com/permitio/permit-dotnet/compare/1.8.0...1.9.0)

Version 1.9 is the last 1.x version. It adds .NET 10 and 11 and keeps .NET 8 and 9. Version 2.0
will need .NET 10 or later. It will not have the generated clients in `PermitSDK.OpenAPI`,
`PermitSDK.PDP.OpenAPI` and `PermitSDK.NewAPI`.

### Security

This version fixes three weaknesses of earlier versions, 1.9.0-rc.1 included. Each advisory has a
workaround for projects that can't update.

- [GHSA-jmrc-rmg3-5fg6]:
  Keys can change the target of a request.
- [GHSA-3rpv-mhpm-9h9m]:
  Bulk checks lose the context of a check, and return no decision when the PDP fails.
- [GHSA-mr85-ph2g-j8v4]:
  A server other than the configured PDP can answer permission checks, and the API key can leak.

[GHSA-jmrc-rmg3-5fg6]: https://github.com/permitio/permit-dotnet/security/advisories/GHSA-jmrc-rmg3-5fg6
[GHSA-3rpv-mhpm-9h9m]: https://github.com/permitio/permit-dotnet/security/advisories/GHSA-3rpv-mhpm-9h9m
[GHSA-mr85-ph2g-j8v4]: https://github.com/permitio/permit-dotnet/security/advisories/GHSA-mr85-ph2g-j8v4

### Before you update

- `BulkCheck` and `BulkCheckVerbose` now send the context of each check. It is added to the context
  of the call and wins where both have the same name. **Decisions can change if a policy reads the
  context.** Test such policies before you update.
- `BulkCheck` returns one `false` for each check when the PDP fails, and `BulkCheckVerbose` does the
  same. Before, `BulkCheck` returned an empty list and `BulkCheckVerbose` threw an
  `InvalidOperationException`. With `raiseErrors: true` both throw, also when the PDP sends more or
  fewer decisions than checks.
- A decision needs exactly one `allow` that is `true` or `false`. Any other reply denies the check,
  or throws a `JsonException` with `raiseErrors: true`.
- Calls of `Permit` to the PDP follow no redirects and keep no cookies. A redirect counts as an
  error of the PDP, so give the PDP's own address. A PDP on `localhost` or another loopback address
  is called without a proxy. For any other host, the proxy settings work as before.
- An API key that an HTTP header can't hold, for example with a line break, a quote or a comma,
  throws an `ArgumentException` instead of a `FormatException`. The message doesn't show the key.
- `ListAssignedRoles` now applies its role, tenant, resource and instance filters and returns the
  assignments of all pages. Before, it applied only the user filter and returned the first page.
  Its arguments are the user, the role and then the tenant. A call that passes the tenant second
  now asks for a role with that name and finds nothing.
- `GetAssignedRoles` now applies its resource filter. Its arguments are still the user, the tenant
  and then the role, and it still returns one page.
- `GetUserPermissions`, `permit.Elements.LoginAs` and the calls of `permit.Api` end after 100
  seconds also when the reply stops halfway. Before, they waited until the server closed the
  connection. They throw a `TaskCanceledException`, and `GetUserPermissions` does so also without
  `raiseErrors`.
- The calls of `permit.Api` and of the generated clients throw an `ArgumentException` for a key in
  the path of the request that is empty, `.` or `..`, or that has a slash. They send nothing then.
- The generated client of the PDP, `PermitSDK.PDP.OpenAPI.PermitClient`, also refuses a key in the
  path that has a backslash, `?`, `#`, a control character or a percent escape such as `%2F`, or a
  semicolon at its end. A single percent sign, as in `100%`, is fine.
- A reply whose connection breaks off is an `HttpRequestException`, even if its JSON was complete.
- If you pass your own `HttpClient` to a generated client, its `Timeout` and
  `MaxResponseContentBufferSize` now cover the whole reply and not only the headers.
- With `raiseErrors: true`, `Check` has new error texts.
  - For a status other than 200, the message of `PermitApiException` starts with
    `PDP returned HTTP 503. Check the PDP URL.` Use its `StatusCode` instead of the text.
  - If the PDP can't be reached, the message of `HttpRequestException` is
    `Cannot reach the PDP. Check its URL and that the service is running.` The original error is
    its `InnerException`.
  - If the PDP answers `null`, `Check` throws a `JsonException` instead of a
    `NullReferenceException`.
- The log lines of `Check`, `BulkCheck` and `GetUserPermissions` have new texts, without the user,
  the action and the resource. Update searches and alerts that use the old texts.
- `NewApiConfig.DefaultApiUrl` is `https://api.permit.io`. Before, it started with `http`.
- The dependencies on `Microsoft.Extensions.Logging` and `Microsoft.Extensions.Logging.Console`
  follow the .NET version of your project: 8.0.1, 9.0.23, 10.0.16 or 11.0.1. `Newtonsoft.Json` is
  now 13.0.4. If your project pins an older version, the restore fails with `NU1605`. Update the
  pin.
- The package no longer depends on `System.ComponentModel.Annotations`, which is part of .NET.

### Added

- Support for .NET 10 and 11.
- Group queries in the generated client: `List_direct_groupAsync`, `Get_direct_groupAsync`,
  `List_group_usersAsync`, `List_group_rolesAsync`, `List_group_parentsAsync` and
  `List_group_childrenAsync`.
- `List_elements_user_invitesAsync`, and the resource instance of an invite.
- Role removal in the generated PDP client:
  `Unassign_user_role_facts_users__user_id__roles_deleteAsync` and
  `Delete_role_assignment_facts_role_assignments_deleteAsync`.
- Help texts for the editor, symbols for the debugger and a README in the package.

### Fixed

- Code that blocks on a call, for example with `.Result`, no longer hangs in WPF and Windows Forms.
- Each new `Permit` client no longer keeps a thread for good.
- The addresses of the PDP and the API can end in a slash.
- Spaces at the end of a key or a filter arrive also on .NET 11 if it has a letter such as `é`.
- An `Enforcer` that was created without a logger no longer hides the error of a failed check behind
  an error of its own.
- `Unassign_role_from_userAsync` returns `null` when the API answers with status 204. Before, it
  threw a `PermitApiException` although the role was removed.
- `CreateRelationshipTuple` and `ListRelationshipTuples` accept a reply without an object ID.
  `Object_id` is then `Guid.Empty`.

## [1.8.0](https://github.com/permitio/permit-dotnet/compare/1.7.2...1.8.0)

- Removed the synchronous API request from client construction.
- Refreshed the generated OpenAPI client.

## [1.7.2](https://github.com/permitio/permit-dotnet/compare/1.7.1...1.7.2)

- Fixed deserialization when listing resources.
- Updated the OpenAPI schema.

## [1.7.1](https://github.com/permitio/permit-dotnet/compare/1.7.0...1.7.1)

- Added .NET 8 support alongside .NET 9.

## [1.7.0](https://github.com/permitio/permit-dotnet/compare/1.6.0...1.7.0)

- Added relationship tuple APIs and moved user synchronization to the replace endpoint.
- Updated the SDK to target .NET 9.

## [1.6.0](https://github.com/permitio/permit-dotnet/compare/1.5.0...1.6.0)

- Added project and environment identifiers to client configuration.

## [1.5.0](https://github.com/permitio/permit-dotnet/releases/tag/1.5.0)

- Fixed bulk permission checks and improved their API.
