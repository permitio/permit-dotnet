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

Security fixes target `main` and ship in the current stable line of the
[Permit package](https://www.nuget.org/packages/Permit). Reproduce the problem with the
latest stable version when you can. Include older affected versions in your report.

The maintainers answer a report within 7 days. They confirm the impact with you privately, and
release a fix or publish an advisory within 90 days of the report. They coordinate the disclosure
date with you. Please keep the details private until the fix is available and the agreed disclosure
date has passed.

## Protecting authorization checks

Keep the environment key in a server-side secret store. The SDK sends credentials to the
configured services. Use trusted endpoints, use HTTPS for remote PDPs, and never let a caller
choose the PDP URL. Derive users and tenants from authenticated application state and deny
access if a permission check cannot complete.

[report]: https://github.com/permitio/permit-dotnet/security/advisories/new
