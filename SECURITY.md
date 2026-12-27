# Security policy

## Report a vulnerability

Use [Report a vulnerability][report] in GitHub's **Security** tab. If the form is
unavailable, contact <support@permit.io>. Keep reports out of public issues and pull requests.

Include the affected `Permit` package version or commit, .NET version, steps to reproduce,
and expected and actual behavior. Use synthetic users and resources. Redact API keys,
authorization headers, customer data and logs before sharing a report.

If a credential was exposed, contact its owner and arrange rotation immediately. Retain the
file name, commit and line number for investigation. Do not send the credential itself.

## Supported versions and disclosure

| Version of the [Permit package](https://www.nuget.org/packages/Permit) | Security fixes |
| --- | --- |
| 2.x | Yes, in a new version |
| 1.x and older | No. It is deprecated, so move to 2.x. |

The [migration guide](MIGRATION.md) describes the move from 1.x. Reproduce the problem with the
latest version when you can. Include older affected versions in your report.

The maintainers answer a report within 7 days. They confirm the impact with you privately, and
release a fix or publish an advisory within 90 days of the report. They coordinate the disclosure
date with you. Please keep the details private until the fix is available and the agreed disclosure
date has passed.

## Protecting authorization checks

Keep the API key in a server-side secret store. The client sends it to the API and to the PDP. Use
trusted endpoints, use HTTPS for a PDP on another machine, and never let a caller choose the PDP
URL. Take users and tenants from your authenticated application state, not from a request.

A call that fails throws, and never returns a decision. Keep access closed when a check throws, as
the [README](README.md#failures) shows.

The Cloud PDP does not evaluate attribute-based rules or custom policy code, and no call throws
because of that:

- **It allows what your code forbids**, if a role allows it.
- It denies what only such a rule or your code allows, and the lists of users and permissions leave
  it out.

Use the container PDP if your policy has such rules or code.

[report]: https://github.com/permitio/permit-dotnet/security/advisories/new
