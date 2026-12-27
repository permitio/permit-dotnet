# Publishing the .NET SDK

The [release workflow](.github/workflows/dotnet-sdk-publish.yml) publishes the package
[Permit](https://www.nuget.org/packages/Permit) and its symbols to nuget.org. It runs when a
GitHub release is published. Pull requests and merges run checks without publishing.

**A release needs a person's approval click.** The `publish` job waits until a member of the
R&D team opens the run on GitHub, chooses **Review deployments** and approves `release`.
Scripts, bots and coding agents never give this approval. Whoever starts a release may also
approve it. Before you approve, check that the commit of the run is the one on `main` that you want
to release, and that `validate`, `build` and `test-package` of this run are green.

## Prepare a release

1. Set `VersionPrefix` in `src/permit/PermitSDK.csproj` to the new version, such as `2.0.0`.
   Release candidates use the version of the final release, without a suffix. Set
   `PackageValidationBaselineVersion` in the same file to the latest final release on nuget.org.
2. Add notes to the [changelog](CHANGELOG.md) under a heading such as
   `## [2.0.0](https://github.com/permitio/permit-dotnet/compare/1.9.0...2.0.0)`.
3. Merge to `main` and wait until `CI` passes there.
4. Run a [rehearsal](#rehearse-a-release).
5. Publish a GitHub release for that commit. Name the tag exactly after the version, with no
   leading `v`.

| Release           | Tag          | Set as a pre-release |
| ----------------- | ------------ | -------------------- |
| Release candidate | `2.0.0-rc.1` | Yes                  |
| Final release     | `2.0.0`      | No                   |

A candidate and its final release can come from the same commit. NuGet installs a candidate only
when a project asks for a pre-release.

A version number is used up by its first upload. nuget.org never replaces or deletes a version.

## What the workflow does

| Job            | Purpose                                                                       |
| -------------- | ----------------------------------------------------------------------------- |
| `validate`     | Checks the tag, commit, changelog, `CI` and the protection of `release`       |
| `build`        | Builds and tests once, checks the public API, and records a hash of each file |
| `test-package` | Installs and runs the package on Linux, macOS and Windows, on .NET 10 and 11 |
| Approval       | A person allows publishing, which cannot be undone                            |
| `publish`      | Attests the files, then pushes the package and its symbols                    |
| `verify`       | Waits for nuget.org, compares the contents and installs from there on Linux   |
| `reference`    | Deploys the [reference][site] of a final release                              |
| `notify`       | Posts the outcome to Slack, also after a failure                              |

[site]: https://permitio.github.io/permit-dotnet/

`validate` refuses a release if

- the tag is not `X.Y.Z` or `X.Y.Z-rc.N`, or its version is not the one in the project file,
- the pre-release setting does not agree with the tag,
- the commit is not on `main`, or `CI` has not passed on it,
- the changelog has no notes for the version, or
- the `release` environment is missing, has no required reviewers, lets administrators skip them
  or accepts every branch and tag. GitHub creates a missing environment without protection, so
  `publish` checks this again before it does anything else.

`build` also compares the public API with the release that `PackageValidationBaselineVersion` names,
and fails for a break. It compares it with the last 1.x release too, and fails for a break that
[api/breaks.txt](api/breaks.txt) does not name. It cannot see a change in behavior.

Pull requests build, check and install the package in the same way. Their live tests use it too.

`test-package` runs code that NuGet downloads, so it has no credentials. `publish` restores and
builds nothing, and uses only files with the hashes that `build` recorded. It gets a key from
nuget.org that is valid for one hour. No publishing key is stored.

## Rehearse a release

Start the workflow by hand on `main`.

```sh
gh workflow run dotnet-sdk-publish.yml --ref main
```

A manual run is always a rehearsal. It checks, builds, tests and installs a version of its own,
such as `2.0.0-rehearsal.<run ID>`, and ends there. It needs no approval, publishes nothing and
posts nothing. The script that publishes also refuses a rehearsal version.

Rehearse before each release and after each change of the workflow. GitHub offers a manual start
only for a workflow on the default branch, and `validate` refuses a commit that is not on `main`.
So a changed workflow gets its first rehearsal right after the merge.

A rehearsal does not cover the approval, the login at nuget.org, the attestations, the push or the
Slack message. A release candidate does. Only a final release deploys the reference.

## Rerun a failed release

Look at the failed job first, then choose **Re-run failed jobs** on the same run. `publish` asks for
the approval again. GitHub allows this for 30 days, and the saved package expires then too.

| What nuget.org has                           | What `publish` does                               |
| -------------------------------------------- | ------------------------------------------------- |
| Nothing                                      | Pushes the package and the symbols                |
| The package without its symbols              | Pushes the symbols                                |
| Both, with the same contents                 | Pushes nothing and passes                         |
| The version, but not in the version list yet | Waits up to 30 minutes, then compares             |
| The version with other contents              | Fails. Release a new version                      |
| No clear answer                              | Fails without a push. Rerun when nuget.org is up |

nuget.org adds its own signature to each package, so the workflow compares the files in the
package and not the bytes of the archive.

- `verify` gives up when nuget.org needs more than 30 minutes. Look at the
  [package page](https://www.nuget.org/packages/Permit#versions-body-tab) and at the email of
  the package owners, which says when validation has failed. Rerun `verify` once the version is
  there.
- Releases run one at a time. A release that waits for an approval holds up the next one, so reject
  the approval of a release that you will not finish.
- A failure in `reference` leaves the package as it is, and Slack still reports the release, with a
  warning. Rerun the job, or run
  [reference.yml](.github/workflows/reference.yml) for the tag of the latest release.
- A failure in `validate`, `build` or `test-package` published nothing. If the fix needs a commit,
  the tag cannot move, because releases here are immutable. Use the next version or candidate.

To withdraw a bad version, publish a fixed one. Then deprecate the bad one on nuget.org and mark it
in its release notes and in the changelog. Unlisting alone does not help projects with a floating
version, which can still select it.

## Check the result

After a rehearsal, check that `validate`, `build` and `test-package` passed, that `publish`,
`verify`, `reference` and `notify` were skipped, and that each log of `test-package` names both .NET
versions.

After a release, check that

1. every job is green and Slack has the message,
2. the [package page](https://www.nuget.org/packages/Permit) shows the version, its README and the
   link **Download symbols**,
3. a new project installs it with `dotnet add package Permit --version <version>`, and
4. the attestation is valid for the package that customers download. Removing the signature that
   nuget.org added restores the attested file.

```sh
zip -d permit.2.0.0.nupkg .signature.p7s
gh attestation verify permit.2.0.0.nupkg --repo permitio/permit-dotnet
```

nuget.org does not promise that the other bytes stay the same, so `verify` compares the files in the
package instead.

A final release also starts the [mutation tests](CONTRIBUTING.md#test-the-tests). The release does
not wait for them, and Slack gets a message only if they fail.

## Maintainer setup

1. On nuget.org, an administrator of the organization `permitio` adds a trusted publishing policy
   with these values.

   | Setting           | Value                                       |
   | ----------------- | ------------------------------------------- |
   | Package owner     | `permitio`                                  |
   | Repository owner  | `permitio`                                  |
   | Repository        | `permit-dotnet`                             |
   | Workflow file     | `dotnet-sdk-publish.yml`                    |
   | Environment       | `release`                                   |
   | Scope and package | New versions of existing packages, `Permit` |

2. Set the variable `NUGET_USER` in the `release` environment to the nuget.org user name of the
   person who created the policy. The name of the organization does not work. The policy stops
   working when that person leaves the organization.
3. Keep the protection of the `release` environment. It needs required reviewers, no administrator
   bypass, and deployments from version tags only (`[0-9]*`).
4. Keep the tag rule `Release tags`. It lets only administrators create, move or delete a version
   tag.
5. For the reference, turn on GitHub Pages with GitHub Actions as the source. Let only version tags
   deploy to the environment `github-pages`.

The policy names the workflow file. Do not rename it, and keep the login step in it, since the login
fails inside a reusable workflow.
