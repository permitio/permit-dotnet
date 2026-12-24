# Pinned API specs

This folder holds the published specs of the Permit API and the PDP, and what the SDK decides about
each of their operations. The tool in `tools/ApiSpecs` checks that they agree. Neither is part of
the NuGet package.

| File | Contents |
| --- | --- |
| `control-plane.json`, `pdp-container.json`, `pdp-cloud.json` | Specs as published, in normal form. Do not edit them. |
| `sources.json` | Where each spec came from: URL or image, date, SHA-256 as fetched and as pinned, operations |
| `corrections.json` | Reviewed corrections, for where a spec is wrong |
| `operations.json` | The SDK's decision for each operation |
| `methods.json` | The public methods of the SDK, and the operation that each one sends |
| `behaviour.json` | What the API and the PDP do where a spec does not say, with the evidence |

Run the commands at the repository root.

## Check the files

```sh
dotnet run --project tools/ApiSpecs -- check
```

It prints the number of operations and methods, or each problem, and then exits with 1. It finds:

- an operation of a spec without a row, a row without an operation, and a row without a status
- a row that differs from the spec, or names a method that is not in `methods.json`
- a method that sends an operation without a covered row
- a correction that the spec no longer needs
- a nullable field of a request without a recorded behaviour
- a spec that was edited by hand

`check` does not stop at these changes of a spec. Look for them in the diff of a
refresh:

- a parameter that becomes deprecated, or gets another default or limit
- a request body that becomes optional
- a field with a note that becomes deprecated
- a new default inside a form of `anyOf`, or of a field whose `Clear` property has a note
- whether a field is required, for an omitted field and for a schema that is a `page` or `client`
- the type of the items of a `page`, while something else uses the old type
- a request body that only one of the two PDP specs drops

## Refresh a spec

```sh
dotnet run --project tools/ApiSpecs -- refresh control-plane
dotnet run --project tools/ApiSpecs -- refresh pdp-cloud
dotnet run --project tools/ApiSpecs -- refresh pdp-container \
  --image permitio/pdp-v2:TAG@sha256:DIGEST
dotnet run --project tools/ApiSpecs -- check
```

No refresh needs an API key. The container PDP publishes its spec only from its image, so that
refresh runs the image with Docker, without a network. Without `--image` it uses the recorded
image.

Normal form sorts the keys and leaves out `example` and `examples`, because the API invents new IDs
for its examples each time a server starts. When nothing else changed, a refresh changes no file.

## See what changed

```sh
dotnet run --project tools/ApiSpecs -- compare
```

This compares the two published specs with the pinned ones, and the pinned PDP image with the tag
`latest` on Docker Hub. It changes no file. It fails only if it could not compare one.

`spec-drift.yml` runs it each Monday. It posts a difference or a failure to the Slack channel of
the weekly security scan, and nothing when all are the same. The job summary names each operation
and schema that changed. The workflow opens no pull request, because a new operation needs a
decision and usually code. Refresh the spec in the pull request that makes them.

## Correct a spec

A correction has an `id`, the `spec`, a `ticket`, a `reason` and its `changes`. Each change has a
`path` (a JSON pointer) and:

- `expect` and `value` to replace a value
- `expect` alone to remove it
- `value` alone to add it

`expect` must equal what the spec holds, and an added path must not exist. So a correction fails
once upstream fixes the spec, and can then be removed. Corrections apply in memory, in the order
listed. The key `x-any-method` stands for a path that takes every HTTP method.

## Decide about an operation

`operations.json` has one row per operation on one line, under `api` or `pdp`, sorted by path.

| Key | Meaning |
| --- | --- |
| `route`, `id`, `stage`, `servedBy` | From the spec, and compared with it. `stage` is `stable`, `early-access` or `deprecated`. `servedBy` tells which PDP has a route: `container`, `cloud` or `container+cloud`. |
| `reply` | The form of a successful reply, compared with the spec: `none`, `one`, `list` or `page`. `none` also when only some successful replies have a body, and `page` when the API returns a list or a page. Left out where the spec does not say, and on an excluded row. |
| `pageLimit` | The largest `per_page`, compared with the spec. Left out when the operation has no pages, and on an excluded row. |
| `requires` | The required parameters outside the path, compared with the spec, such as `header X-Request-ID`. For a route of both PDPs, those of either. Left out when there are none, and on an excluded row. |
| `parameters` | Every parameter outside the path with the form of its value, compared with the spec. Left out when there are none, and on an excluded row. |
| `sends`, `returns` | The form of the request body and of the body of a successful reply, compared with the spec. A body that is not JSON has its content type before it. Left out when there is none, and on an excluded row. |
| `status` | `covered`: the SDK sends it. `excluded`: the SDK does not. |
| `service`, `method` | The .NET method. `Users` and `ListAsync` mean `permit.Users.ListAsync(...)`. The service `Permit` means a method of the client itself. |
| `noMethod` | In place of `service` and `method`: why a covered route has no method of its own |
| `retry` | When the SDK repeats the request, as the next table says |
| `pdpRoute` | The route of the PDP that takes the same request. A row that has it can go through the PDP. |
| `reason` | For an excluded row, a key of `reasons` at the top of the file |
| `note` | What to know before implementing it |

| `retry` | The SDK repeats the request after |
| --- | --- |
| `after-failure` | 429, a 5xx status or a lost connection. After a 5xx or a lost reply also 409, because the API can still be at work on the earlier attempt. |
| `after-refusal` | 429 only, because the API may have done the work after another failure. It cannot have done it if the connection never opened, but the SDK is cautious and does not repeat the request then either. |
| `after-failure-or-conflict` | The same as `after-failure`, and every 409 |
| `never` | Nothing |

A row names the method that sends the operation. Its iterator, such as `ListAllAsync`, and a helper
such as `FilterObjectsAsync` send the same operation. They are only in `methods.json`.

## Decide about a method

`methods.json` lists every public method of the services and the client, with one row for all its
overloads. `route` is the operation that it sends, and is left out for a method that sends none
itself, such as `WithTimeout`. Every method with a route ends in `Async`.

## Record a behaviour

`behaviour.json` has three parts, one entry per line:

- `sources`: where the evidence comes from, with its `date` and `how`: `measured` against a running
  service, `reported` by another SDK, or `read` in the source code
- `facts`: a `finding` with its `sources`. `liveCheck` says what is still to be checked against the
  hosted service, and is required when no source is a measurement. `correction` names the
  correction that the fact led to.
- `nulls`: what `null` does to each nullable field of a request

| `null` | Meaning |
| --- | --- |
| `clears` | It removes the value, or turns a default off. Leaving the field out does not. |
| `ignored` | It has the effect of leaving the field out |
| `rejected` | The API answers 422, although the spec allows it |

A model gets a way to send `null` only for `clears`.
