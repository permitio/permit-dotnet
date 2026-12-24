# A sample of 1.x code

This is an application that uses version 1.9.0 of the SDK. It has each change of the
[migration guide](../../MIGRATION.md) that the compiler does not find. A test checks that the scan
of the [migration skill](../../skills/permit-dotnet-2-migration/SKILL.md) finds them all. Do not
copy the code of this application: 2.0 changes what it does.

A line that a change affects ends with the ID of the change. This prints the list of files, lines
and IDs:

```sh
grep -rnE '(//|#) DOTNET-2-' tests/MigrationSample --include='*.cs' --include='*.yaml'
```

## Add a change

1. Add a file for the service, such as `Groups.cs`, with 1.x code that the change affects. Use each
   text of "Search for" in the entry of the guide once.
2. End each of these lines with the ID, such as `// DOTNET-2-02`. Two IDs are separated by a comma
   and a space.
3. Run the tests of `MigrationSampleTests` and `MigrationSkillTests`. They fail for an entry without
   "Search for", for a text without a line, and for an ID that the guide does not have.
4. Run `bash scripts/check-guide.sh`. It compiles the sample with version 1.9.0.

The project file has the name `Documents.csproj.fixture`, so that tools do not read its packages as
dependencies of this repository. `check-guide.sh` builds a copy with the real name.
