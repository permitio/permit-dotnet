# Changelog

See [NuGet](https://www.nuget.org/packages/Permit#versions-body-tab) for the complete
package history and [GitHub releases](https://github.com/permitio/permit-dotnet/releases)
for release notes.

## [1.9.0](https://github.com/permitio/permit-dotnet/compare/1.8.0...1.9.0)

Version 1.9 is the last 1.x version. It adds .NET 10 and 11 and keeps .NET 8 and 9. Version 2.0
will need .NET 10 or later. It will not have the generated clients in `PermitSDK.OpenAPI`,
`PermitSDK.PDP.OpenAPI` and `PermitSDK.NewAPI`.

### Before you update

- `ListAssignedRoles` now applies its role, tenant, resource and instance filters and returns the
  assignments of all pages. Before, it applied only the user filter and returned the first page.
  Its arguments are the user, the role and then the tenant. A call that passes the tenant second
  now asks for a role with that name and finds nothing.
- `GetAssignedRoles` now applies its resource filter. Its arguments are still the user, the tenant
  and then the role, and it still returns one page.
- `GetUserPermissions` and the calls of `permit.Api` end after 100 seconds also when the reply stops
  halfway. Before, they never ended. They throw a `TaskCanceledException`, and
  `GetUserPermissions` does so also without `raiseErrors`.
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
