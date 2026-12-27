import assert from 'node:assert/strict';
import { execFileSync, spawnSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { mkdirSync, readdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { test, type TestContext } from 'node:test';
import { parse } from 'yaml';
import {
  API_KEY,
  type Files,
  pack,
  PACKAGE,
  runScript,
  startNuGet,
  stub,
  SYMBOLS,
  tempDirectory,
  VERSION,
} from '#ci/nuget-testing.ts';

const SCRIPTS = import.meta.dirname;
const PASSED = { app: { slug: 'github-actions' }, conclusion: 'success' };
const CHANGELOG = `# Changelog

## [1.10.0](https://example.com)

- Later.

## [1.9.0](https://example.com)

- Notes.
`;

const WORKFLOW = 'example/sdk/.github/workflows/publish.yml';

/** A repository with a commit on main and a later one that is only on a feature branch. */
function releaseRepository(context: TestContext) {
  const folder = tempDirectory(context);
  const git = (...args: string[]) =>
    execFileSync(
      'git',
      ['-c', 'user.name=Test', '-c', 'user.email=test@example.com', '-C', folder, ...args],
      { encoding: 'utf8', env: { PATH: process.env['PATH'], HOME: folder } },
    ).trim();
  git('init', '--quiet');
  writeFileSync(join(folder, 'CHANGELOG.md'), CHANGELOG);
  git('add', '.');
  const commit = (branch: string) => {
    git('-c', 'commit.gpgsign=false', 'commit', '--quiet', '--allow-empty', '-m', branch);
    git('update-ref', `refs/remotes/origin/${branch}`, 'HEAD');
    return git('rev-parse', 'HEAD');
  };
  const main = commit('main');
  const feature = commit('feature');
  const tools = join(folder, 'tools');
  stub(tools, 'dotnet', '[[ $* == *-getProperty:PackageVersion* ]] || exit 1; echo "$DECLARED"');
  stub(
    tools,
    'gh',
    '[[ $2 == *"/commits/$GITHUB_SHA/check-runs?check_name=CI&"* ]] || exit 1; echo "$CHECKS"',
  );
  const run = (
    overrides: Record<string, string> = {},
    { sha = main, checks = [PASSED] }: { sha?: string; checks?: unknown[] } = {},
  ) => {
    git('checkout', '--quiet', '--detach', sha);
    const output = join(folder, 'output');
    writeFileSync(output, '');
    const tag = overrides['RELEASE_TAG'] ?? '1.9.0';
    const result = spawnSync('bash', [join(SCRIPTS, 'check-release.sh')], {
      cwd: folder,
      encoding: 'utf8',
      env: {
        PATH: `${tools}:${process.env['PATH']}`,
        HOME: folder,
        GITHUB_REPOSITORY: 'example/sdk',
        GITHUB_EVENT_NAME: 'release',
        GITHUB_OUTPUT: output,
        GITHUB_REF: `refs/tags/${tag}`,
        GITHUB_RUN_ID: '42',
        GITHUB_SHA: sha,
        RELEASE_TAG: tag,
        RELEASE_PRERELEASE: String(tag.includes('-')),
        DECLARED: '1.9.0',
        CHECKS: JSON.stringify({ check_runs: checks }),
        ...overrides,
      },
    });
    return { ...result, output: readFileSync(output, 'utf8') };
  };
  return { folder, feature, run };
}

test('a release or a release candidate of the declared version passes', (context) => {
  const { run } = releaseRepository(context);
  for (const tag of ['1.9.0', '1.9.0-rc.1', '1.9.0-rc.10']) {
    const result = run({ RELEASE_TAG: tag });
    assert.equal(result.status, 0, result.stdout + result.stderr);
    assert.equal(result.output, `version=${tag}\n`);
  }
});

test('a tag that is not exactly the package version is refused', (context) => {
  const { run } = releaseRepository(context);
  for (const tag of [
    '1.9',
    'v1.9.0',
    '01.9.0',
    '1.9.0.0',
    '1.9.0-rc',
    '1.9.0-rc1',
    '1.9.0-rc.0',
    '1.9.0-beta',
    '1.9.0-beta.1',
    '1.9.0-rehearsal.5',
    '1.9.0-rc.1+build',
    '1.9.0/../abc',
  ]) {
    const result = run({ RELEASE_TAG: tag });
    assert.equal(result.status, 1, tag);
    assert.match(result.stdout, /Release tags must be a version/u);
    assert.equal(result.output, '');
  }
  assert.match(run({ GITHUB_REF: 'refs/heads/main' }).stdout, /Release tags must be a version/u);
  for (const tag of ['1.9.1', '1.10.0', '1.8.0', '1.9.1-rc.1']) {
    assert.match(run({ RELEASE_TAG: tag }).stdout, /but the SDK project declares 1\.9\.0/u);
  }
  assert.match(run({ DECLARED: '1.9.0-rc.1' }).stdout, /must declare a version such as/u);
});

test('the prerelease flag agrees with the tag', (context) => {
  const { run } = releaseRepository(context);
  for (const [tag, flag] of [
    ['1.9.0', 'true'],
    ['1.9.0', ''],
    ['1.9.0-rc.1', 'false'],
  ] as const) {
    const result = run({ RELEASE_TAG: tag, RELEASE_PRERELEASE: flag });
    assert.equal(result.status, 1);
    assert.match(result.stdout, /prerelease flag/u);
  }
});

test('a release comes from a commit on main', (context) => {
  const { feature, run } = releaseRepository(context);
  const result = run({}, { sha: feature });
  assert.equal(result.status, 1);
  assert.match(result.stdout, /must already be on main/u);
  assert.equal(result.output, '');
  assert.match(run({ GITHUB_SHA: feature }).stdout, /does not match the release commit/u);
});

test('a manual run is a rehearsal with a version of its own', (context) => {
  const { feature, run } = releaseRepository(context);
  const manual = {
    GITHUB_EVENT_NAME: 'workflow_dispatch',
    GITHUB_REF: 'refs/heads/main',
    RELEASE_TAG: '',
    RELEASE_PRERELEASE: '',
  };
  const result = run(manual);
  assert.equal(result.status, 0, result.stdout + result.stderr);
  assert.equal(result.output, 'version=1.9.0-rehearsal.42\n');
  assert.equal(run(manual, { sha: feature }).status, 1);
  // A manual run from a release tag must not become that release.
  const tagged = run({ ...manual, GITHUB_REF: 'refs/tags/1.9.0', RELEASE_TAG: '1.9.0' });
  assert.equal(tagged.output, 'version=1.9.0-rehearsal.42\n');
  for (const event of ['push', 'pull_request', 'schedule']) {
    assert.match(run({ GITHUB_EVENT_NAME: event }).stdout, /cannot start from/u);
  }
});

test('a release needs notes for its version in the changelog', (context) => {
  const { folder, run } = releaseRepository(context);
  for (const changelog of [
    CHANGELOG.replace('- Notes.\n', ''),
    CHANGELOG.replace('[1.9.0]', '[1.9.01]'),
    CHANGELOG.replace('[1.9.0]', '[1x9.0]'),
    '',
  ]) {
    writeFileSync(join(folder, 'CHANGELOG.md'), changelog);
    const result = run();
    assert.equal(result.status, 1, changelog);
    assert.match(result.stdout, /CHANGELOG\.md needs notes/u);
  }
});

test('a release needs a passed CI check on its commit', (context) => {
  const { run } = releaseRepository(context);
  for (const checks of [
    [],
    [{ ...PASSED, conclusion: null }],
    [{ ...PASSED, conclusion: 'skipped' }],
    [PASSED, { ...PASSED, conclusion: 'failure' }],
    [{ ...PASSED, app: { slug: 'other' } }],
  ]) {
    const result = run({}, { checks });
    assert.equal(result.status, 1);
    assert.match(result.stdout, /CI check has not passed/u);
  }
});

test('an environment that is missing or needs no review stops the release', (context) => {
  const folder = tempDirectory(context);
  stub(folder, 'gh', '[[ $2 == */environments/release && -n $ANSWER ]] || exit 1; echo "$ANSWER"');
  const review = { type: 'required_reviewers', reviewers: [{ type: 'Team' }] };
  const good = {
    name: 'release',
    can_admins_bypass: false,
    deployment_branch_policy: { protected_branches: false, custom_branch_policies: true },
    protection_rules: [review],
  };
  const run = (answer: object | string) =>
    spawnSync('bash', [join(SCRIPTS, 'check-environment.sh'), 'release'], {
      env: {
        PATH: `${folder}:${process.env['PATH']}`,
        GITHUB_REPOSITORY: 'example/sdk',
        ANSWER: typeof answer === 'string' ? answer : JSON.stringify(answer),
      },
    }).status;
  assert.equal(run(good), 0);
  for (const answer of [
    '',
    'not JSON',
    {},
    { ...good, name: 'other' },
    { ...good, can_admins_bypass: true },
    { ...good, can_admins_bypass: undefined },
    { ...good, protection_rules: [] },
    { ...good, protection_rules: [{ type: 'branch_policy' }] },
    { ...good, protection_rules: [{ ...review, type: 'custom' }] },
    { ...good, protection_rules: [{ ...review, reviewers: [] }] },
    { ...good, deployment_branch_policy: null },
  ]) {
    assert.equal(run(answer), 1, JSON.stringify(answer));
  }
});

function sha256(content: Buffer | string) {
  return createHash('sha256').update(content).digest('hex');
}

test('a changed, added or missing file or a replaced hash list stops the release', (context) => {
  const directory = tempDirectory(context);
  const files = [`Permit.${VERSION}.nupkg`, `Permit.${VERSION}.snupkg`, 'sbom.json'];
  const write = () => {
    for (const file of files) writeFileSync(join(directory, file), `content of ${file}`);
    writeFileSync(join(directory, 'SHA256SUMS'), manifest);
  };
  const manifest = files.map((file) => `${sha256(`content of ${file}`)}  ${file}\n`).join('');
  const run = (digest = sha256(manifest)) =>
    spawnSync('bash', [join(SCRIPTS, 'check-files.sh'), directory, digest]).status;
  write();
  assert.equal(run(), 0);
  for (const digest of ['', 'none', `0${sha256(manifest)}`]) assert.notEqual(run(digest), 0);
  writeFileSync(join(directory, 'Permit.9.9.9.nupkg'), 'extra');
  assert.notEqual(run(), 0);
  rmSync(join(directory, 'Permit.9.9.9.nupkg'));
  rmSync(join(directory, 'sbom.json'));
  assert.notEqual(run(), 0);
  write();
  writeFileSync(join(directory, files[0] ?? ''), 'replaced');
  assert.notEqual(run(), 0);
  // A replaced artifact brings a list that fits its own files. The job output does not.
  const replaced = manifest.replace(/^\S+/u, sha256('replaced'));
  writeFileSync(join(directory, 'SHA256SUMS'), replaced);
  assert.notEqual(run(), 0);
  assert.equal(run(sha256(replaced)), 0);
});

test('packing records the hash of each file and refuses files that do not fit', (context) => {
  const folder = tempDirectory(context);
  const tools = join(folder, 'tools');
  mkdirSync(join(folder, 'scripts'));
  mkdirSync(join(folder, 'src/permit'), { recursive: true });
  const tested = join(folder, 'tests/PermitTests/bin/Release/net10.0');
  mkdirSync(tested, { recursive: true });
  const library = PACKAGE['lib/net10.0/Permit.dll'] ?? '';
  writeFileSync(join(tested, 'Permit.dll'), library);
  writeFileSync(join(folder, 'scripts/check-package.sh'), '[[ -s $1 && $2 == "$EXPECTED" ]]\n');
  const tool = { Tool: { type: 'Direct', resolved: '5.0.0', dependencies: { Rules: '5.0.0' } } };
  const rules = { Rules: { type: 'Transitive', resolved: '5.0.0' } };
  const json = { Json: { type: 'Direct', resolved: '1.0.0', dependencies: { Text: '1.0.0' } } };
  const text = { Text: { type: 'Transitive', resolved: '1.0.0' } };
  const newer = { Json: { type: 'Direct', resolved: '2.0.0' } };
  writeFileSync(
    join(folder, 'src/permit/packages.lock.json'),
    JSON.stringify({
      dependencies: {
        'net10.0': { ...tool, ...rules, ...json, ...text },
        'net11.0': { ...tool, ...rules, ...newer },
      },
    }),
  );
  const nuspec = `<package><metadata><dependencies>
    <group targetFramework="net10.0"><dependency id="Json" version="1.0.0" /></group>
    <group targetFramework="net11.0"><dependency id="Json" version="2.0.0" /></group>
  </dependencies></metadata></package>`;
  // The stand-in writes a package only for the version that it was asked for.
  stub(
    tools,
    'dotnet',
    `if [[ $* == *-getProperty:TargetFrameworks* ]]; then echo net10.0; exit; fi
if [[ $1 == msbuild ]]; then echo 1.9.0; exit; fi
[[ $1 == pack && $* == *--no-build* ]] || exit 1
while [[ $1 != -o ]]; do [[ $1 != -p:Version=* ]] || version=\${1#*=}; shift; done
cp "$FIXTURES/built.nupkg" "$2/Permit.$version.nupkg"
cp "$FIXTURES/built.snupkg" "$2/Permit.$version.snupkg"`,
  );
  const run = (version: string, symbols: Files = SYMBOLS) => {
    pack(join(folder, 'built.nupkg'), { ...PACKAGE, 'Permit.nuspec': nuspec });
    pack(join(folder, 'built.snupkg'), symbols);
    rmSync(join(folder, 'nuget'), { recursive: true, force: true });
    const output = join(folder, 'output');
    writeFileSync(output, '');
    const result = spawnSync('bash', [join(SCRIPTS, 'pack.sh')], {
      cwd: folder,
      encoding: 'utf8',
      env: {
        PATH: `${tools}:${process.env['PATH']}`,
        RUNNER_TEMP: folder,
        GITHUB_OUTPUT: output,
        FIXTURES: folder,
        RELEASE_VERSION: version,
        EXPECTED: version || '1.9.0',
      },
    });
    return { ...result, output: readFileSync(output, 'utf8') };
  };
  for (const version of ['', VERSION]) {
    const result = run(version);
    assert.equal(result.status, 0, result.stdout + result.stderr);
    const nuget = join(folder, 'nuget');
    const name = `Permit.${version || '1.9.0'}`;
    assert.deepEqual(
      readdirSync(nuget).toSorted(),
      [`${name}.nupkg`, `${name}.snupkg`, 'SHA256SUMS', 'sbom.json'].toSorted(),
    );
    const digest = sha256(readFileSync(join(nuget, 'SHA256SUMS')));
    assert.equal(result.output, `digest=${digest}\n`);
    assert.equal(
      spawnSync('bash', [join(SCRIPTS, 'check-files.sh'), nuget, digest]).status,
      0,
      'the hash list must cover every file',
    );
    // The lockfile also has the tools of the build, which no customer gets.
    const { components } = JSON.parse(readFileSync(join(nuget, 'sbom.json'), 'utf8')) as {
      components: { purl: string }[];
    };
    assert.deepEqual(components.map(({ purl }) => purl).toSorted(), [
      'pkg:nuget/Json@1.0.0',
      'pkg:nuget/Json@2.0.0',
      'pkg:nuget/Text@1.0.0',
    ]);
  }
  for (const symbols of [
    { 'Permit.nuspec': '<package/>' },
    { ...SYMBOLS, 'lib/net8.0/Permit.pdb': 'lines' },
  ]) {
    const result = run('', symbols);
    assert.equal(result.status, 1);
    assert.match(result.stdout, /one symbol file for each/u);
    assert.equal(result.output, '');
  }
  writeFileSync(join(tested, 'Permit.dll'), 'other code');
  const untested = run('');
  assert.equal(untested.status, 1);
  assert.match(untested.stdout, /net10\.0 did not run with the library/u);
  assert.equal(untested.output, '');
});

/** A package as the check wants it, with the files that it takes from the repository. */
function packageFiles(): Files {
  const skill = 'skills/permit-dotnet-2-migration';
  const copies = ['MIGRATION.md', 'CHANGELOG.md', 'docs/generated-clients.md'].map((file) => [
    `${skill}/references/${file}`,
    readFileSync(file, 'utf8'),
  ]);
  const scripts = [`${skill}/SKILL.md`, `${skill}/scripts/scan.cs`].map((file) => [
    file,
    readFileSync(file, 'utf8'),
  ]);
  const libraries = [10, 11].flatMap((major) => [
    [`lib/net${major}.0/Permit.dll`, 'code'],
    [`lib/net${major}.0/Permit.xml`, 'help'],
  ]);
  return {
    'Permit.nuspec': `<package><metadata>
      <id>Permit</id><version>${VERSION}</version><readme>README.md</readme>
      <license type="expression">Apache-2.0</license>
      <projectUrl>https://docs.permit.io/sdk/dotnet/quickstart-dotnet</projectUrl>
      <repository type="git" url="https://github.com/permitio/permit-dotnet" />
      <dependencies><group targetFramework="net10.0">
        <dependency id="Microsoft.Extensions.Logging.Abstractions" version="10.0.1" />
      </group><group targetFramework="net11.0" /></dependencies></metadata></package>`,
    'README.md': 'text',
    '_rels/.rels': '<Relationships/>',
    '[Content_Types].xml': '<Types/>',
    'package/services/metadata/core-properties/1.psmdcp': '<coreProperties/>',
    ...Object.fromEntries([...libraries, ...scripts, ...copies]),
  };
}

test('the package holds the libraries, their help texts and the skill, and no more', (context) => {
  const archive = join(tempDirectory(context), 'built.nupkg');
  const run = (files: Files) => {
    pack(archive, files);
    return spawnSync('bash', ['scripts/check-package.sh', archive, VERSION], { encoding: 'utf8' });
  };
  const good = packageFiles();
  const passed = run(good);
  assert.equal(passed.status, 0, passed.stderr);
  const manifest = good['Permit.nuspec'] ?? '';
  const guide = 'skills/permit-dotnet-2-migration/references/MIGRATION.md';
  for (const [files, message] of [
    [{ 'lib/net10.0/Permit.xml': '' }, /missing a nonempty lib\/net10\.0\/Permit\.xml/u],
    [{ 'README.md': '' }, /missing a nonempty README\.md/u],
    [{ [guide]: 'old' }, /needs MIGRATION\.md as/u],
    [{ 'lib/net9.0/Permit.dll': 'code' }, /Unexpected file .*net9\.0/u],
    [{ 'tools/install.ps1': 'code' }, /Unexpected file .*install\.ps1/u],
    [{ 'Permit.nuspec': manifest.replace('"10.0.1"', '"11.0.1"') }, /other dependencies/u],
    [
      { 'Permit.nuspec': manifest.replace('</group>', '<dependency id="Json" /></group>') },
      /other dependencies/u,
    ],
    [{ 'Permit.nuspec': manifest.replace(VERSION, '9.9.9') }, /metadata <version>/u],
  ] as [Files, RegExp][]) {
    const result = run({ ...good, ...files });
    assert.equal(result.status, 1, String(message));
    assert.match(result.stderr, message);
  }
});

/** The files of a build, the stand-in for nuget.org, and the scripts that use them. */
async function publishing(context: TestContext) {
  const { nuget, env } = await startNuGet(context);
  const folder = tempDirectory(context);
  const tools = join(folder, 'tools');
  mkdirSync(join(folder, 'nuget'));
  const packageFile = join(folder, 'nuget', `Permit.${VERSION}.nupkg`);
  const symbolsFile = join(folder, 'nuget', `Permit.${VERSION}.snupkg`);
  const built = { package: pack(packageFile, PACKAGE), symbols: pack(symbolsFile, SYMBOLS) };
  stub(tools, 'sleep', 'echo "$1" >>"$RUNNER_TEMP/sleeps"');
  stub(tools, 'curl', 'echo "$*" >>"$RUNNER_TEMP/requests"; PATH=${PATH#*:} exec curl "$@"');
  stub(tools, 'gh', 'echo "$*" >>"$RUNNER_TEMP/attestations"; [[ -z ${NOT_ATTESTED:-} ]]');
  stub(tools, 'dotnet', '[[ $1 == nuget && $2 == verify && -s $3 && -z ${NOT_SIGNED:-} ]]');
  const run = (script: string, overrides: Record<string, string> = {}) =>
    runScript(join(SCRIPTS, script), {
      ...env,
      PATH: `${tools}:${process.env['PATH']}`,
      RUNNER_TEMP: folder,
      GITHUB_REPOSITORY: 'example/sdk',
      GITHUB_SHA: 'a'.repeat(40),
      GITHUB_WORKFLOW_REF: `${WORKFLOW}@refs/tags/${VERSION}`,
      NUGET_API_KEY: API_KEY,
      RELEASE_VERSION: VERSION,
      ...overrides,
    });
  const lines = (file: string) => {
    try {
      return readFileSync(join(folder, file), 'utf8').trim().split('\n');
    } catch {
      return [];
    }
  };
  return {
    nuget,
    built,
    publish: (overrides?: Record<string, string>) => run('publish-package.sh', overrides),
    verify: (overrides?: Record<string, string>) => run('verify-package.sh', overrides),
    pushed: () => nuget.pushes.map(({ path }) => path),
    waited: () => lines('sleeps').reduce((sum, seconds) => sum + Number(seconds), 0),
    attestations: () => lines('attestations'),
    requests: () => lines('requests'),
  };
}

const PACKAGE_PUSH = '/api/v2/package';
const SYMBOLS_PUSH = '/api/v2/symbolpackage';

test('a new version is pushed once, and then its symbols', async (context) => {
  const { nuget, built, publish, pushed, requests } = await publishing(context);
  const result = await publish();
  assert.equal(result.status, 0, result.output);
  assert.deepEqual(pushed(), [PACKAGE_PUSH, SYMBOLS_PUSH]);
  assert.deepEqual(nuget.pushes[0]?.bytes, built.package);
  assert.deepEqual(nuget.pushes[1]?.bytes, built.symbols);
  assert.match(result.output, new RegExp(`::add-mask::${API_KEY}`, 'u'));
  // Other processes can read the arguments of a command.
  assert.ok(requests().some((request) => request.includes('--request PUT')));
  assert.ok(requests().every((request) => !request.includes(API_KEY)));
});

test('a rehearsal version or a missing key never reaches NuGet', async (context) => {
  const { publish, pushed } = await publishing(context);
  for (const version of ['1.2.3-rehearsal.42', '1.2.3-beta', 'v1.2.3', '']) {
    const result = await publish({ RELEASE_VERSION: version });
    assert.equal(result.status, 1);
    assert.match(result.output, /Only a release or a release candidate/u);
  }
  const result = await publish({ NUGET_API_KEY: '' });
  assert.notEqual(result.status, 0);
  assert.match(result.output, /did not return a temporary key/u);
  assert.deepEqual(pushed(), []);
});

test('a rerun skips what NuGet already has with the same contents', async (context) => {
  const { nuget, publish, pushed } = await publishing(context);
  // The first attempt ended between the two pushes.
  nuget.published = PACKAGE;
  const partial = await publish();
  assert.equal(partial.status, 0, partial.output);
  assert.deepEqual(pushed(), [SYMBOLS_PUSH]);
  const complete = await publish();
  assert.equal(complete.status, 0, complete.output);
  assert.deepEqual(pushed(), [SYMBOLS_PUSH]);
});

test('a rerun stops when NuGet has other contents', async (context) => {
  for (const files of [
    { ...PACKAGE, 'lib/net10.0/Permit.dll': 'other code' },
    { ...PACKAGE, 'lib/net8.0/Permit.dll': 'code' },
    { ...PACKAGE, 'lib/.signature.p7s': 'hidden' },
    { 'Permit.nuspec': '<package/>' },
  ]) {
    const { nuget, publish, pushed } = await publishing(context);
    nuget.published = files;
    const result = await publish();
    assert.equal(result.status, 1, JSON.stringify(files));
    assert.match(result.output, /other contents/u);
    assert.deepEqual(pushed(), []);
  }
  const { nuget, publish, pushed } = await publishing(context);
  nuget.published = PACKAGE;
  nuget.symbols = { ...SYMBOLS, 'lib/net10.0/Permit.pdb': 'other lines' };
  const result = await publish();
  assert.equal(result.status, 1);
  assert.match(result.output, /other contents/u);
  assert.deepEqual(pushed(), []);
});

test('a rerun waits for an accepted version that NuGet does not list yet', async (context) => {
  const same = await publishing(context);
  same.nuget.published = PACKAGE;
  same.nuget.hiddenReads = 4;
  const accepted = await same.publish();
  assert.equal(accepted.status, 0, accepted.output);
  assert.equal(same.waited(), 3 * 15);
  assert.deepEqual(same.pushed(), [PACKAGE_PUSH, SYMBOLS_PUSH]);

  const other = await publishing(context);
  other.nuget.published = { ...PACKAGE, 'lib/net10.0/Permit.dll': 'other code' };
  other.nuget.hiddenReads = 4;
  const refused = await other.publish();
  assert.equal(refused.status, 1);
  assert.match(refused.output, /other contents/u);
  assert.deepEqual(other.pushed(), [PACKAGE_PUSH]);

  // NuGet also answers 409 while it still checks symbols that an earlier attempt pushed.
  const pending = await publishing(context);
  pending.nuget.published = PACKAGE;
  pending.nuget.answers[SYMBOLS_PUSH] = [404, 409];
  const checking = await pending.publish();
  assert.equal(checking.status, 0, checking.output);
});

test('a refused push or an unclear answer stops the release', async (context) => {
  for (const status of [400, 401, 403, 500]) {
    const { nuget, publish, pushed } = await publishing(context);
    nuget.answers['/api/v2/package'] = [status];
    const result = await publish();
    assert.equal(result.status, 1);
    assert.match(result.output, new RegExp(`NuGet answered ${status}`, 'u'));
    assert.deepEqual(pushed(), []);
  }
  // An outage must not look like a version that is still free.
  for (const [part, status] of [
    ['index.json', 503],
    [`permit.${VERSION}.nupkg`, 403],
    ['/api/v2/symbolpackage/Permit/', 403],
  ] as const) {
    const { nuget, publish, pushed } = await publishing(context);
    nuget.published = PACKAGE;
    nuget.answers[part] = Array.from({ length: 10 }, () => status);
    const result = await publish();
    assert.equal(result.status, 1, part);
    assert.match(result.output, /no clear answer/u);
    assert.deepEqual(pushed(), []);
  }
});

test('verification waits for the package and its symbols and compares both', async (context) => {
  const { nuget, verify, waited, attestations } = await publishing(context);
  nuget.published = PACKAGE;
  nuget.symbols = SYMBOLS;
  nuget.hiddenReads = 100;
  const result = await verify();
  assert.equal(result.status, 0, result.output);
  assert.equal(waited(), 100 * 15);
  const signer = `--signer-workflow ${WORKFLOW}`;
  for (const line of attestations()) {
    assert.ok(line.includes(`--source-digest ${'a'.repeat(40)} ${signer}`), line);
  }
  const kinds = attestations().map((line) => line.replace(/ --repo.*signer-workflow \S+/u, ''));
  assert.deepEqual(kinds, [
    `attestation verify Permit.${VERSION}.nupkg`,
    `attestation verify Permit.${VERSION}.snupkg`,
    `attestation verify Permit.${VERSION}.nupkg --predicate-type https://cyclonedx.org/bom`,
  ]);
});

test('verification fails for other contents or a missing proof', async (context) => {
  const cases: [Partial<{ published: Files; symbols: Files }>, Record<string, string>, RegExp][] = [
    [{ published: { ...PACKAGE, 'README.md': 'new' } }, {}, /other contents/u],
    [{ symbols: { 'Permit.nuspec': '<package/>' } }, {}, /other contents/u],
    [{}, { NOT_ATTESTED: 'yes' }, /^$/u],
    [{}, { NOT_SIGNED: 'yes' }, /^$/u],
  ];
  for (const [files, overrides, message] of cases) {
    const { nuget, verify } = await publishing(context);
    Object.assign(nuget, { published: PACKAGE, symbols: SYMBOLS, ...files });
    const result = await verify(overrides);
    assert.equal(result.status, 1);
    assert.match(result.output, message);
  }
});

test('a job that waits for NuGet gives up after 30 minutes', async (context) => {
  for (const [script, hiddenReads, message] of [
    ['publish', 1000, /did not list it within 30 minutes/u],
    ['verify', 1000, /has no version/u],
    ['verify', 0, /has no symbols/u],
  ] as const) {
    const never = await publishing(context);
    Object.assign(never.nuget, { published: PACKAGE, hiddenReads });
    const result = await never[script]();
    assert.equal(result.status, 1);
    assert.match(result.output, message);
    // 120 checks with 15 seconds between them.
    assert.equal(never.waited(), 119 * 15);
  }
});

test('customer projects get the tested library from the folder or from NuGet', (context) => {
  const folder = tempDirectory(context);
  const nuget = join(folder, 'nuget');
  mkdirSync(nuget);
  stub(
    join(folder, 'tools'),
    'dotnet',
    `case $1 in
msbuild)
  if [[ $* == *PackageVersion* ]]; then echo "$DECLARED"; exit; fi
  echo "$TARGETS"
  ;;
--list-sdks) printf '%s [/sdks]\\n' $SDKS ;;
new) cp ../nuget.config "$RUNNER_TEMP/used.config" ;;
bin/*)
  echo "ran $*"
  exit "$RESULT"
  ;;
esac`,
  );
  const run = (source: string[], overrides: Record<string, string> = {}) => {
    const result = spawnSync('bash', [join(SCRIPTS, 'consumer.sh'), ...source], {
      encoding: 'utf8',
      env: {
        PATH: `${join(folder, 'tools')}:${process.env['PATH']}`,
        RUNNER_TEMP: folder,
        RELEASE_VERSION: VERSION,
        TARGETS: 'net10.0;net11.0',
        SDKS: '10.0.1 11.0.1',
        RESULT: '0',
        ...overrides,
      },
    });
    const config = readFileSync(join(folder, 'used.config'), 'utf8');
    const values = (pattern: RegExp) => [...config.matchAll(pattern)].map((match) => match[1]);
    return {
      status: result.status,
      runs: result.stdout.match(/^ran .*$/gmu),
      addresses: values(/ value="([^"]+)"/gu),
      patterns: values(/<package pattern="([^"]+)"/gu),
    };
  };
  const feed = 'https://api.nuget.org/v3/index.json';
  // The program compares the library that it has loaded with the one in this package.
  const built = join(nuget, `Permit.${VERSION}.nupkg`);
  const runs = [10, 11].map(
    (major) => `ran bin/Release/net${major}.0/Consumer.dll ${VERSION} ${major} ${built}`,
  );
  const tested = { status: 0, runs, addresses: [feed, nuget], patterns: ['*', 'Permit'] };
  assert.deepEqual(run([nuget]), tested);
  // A pull request has no release version.
  assert.deepEqual(run([nuget], { RELEASE_VERSION: '', DECLARED: VERSION }), tested);
  // On Windows, dotnet ends its lines with CRLF.
  const windows = { TARGETS: 'net10.0;net11.0\r', RELEASE_VERSION: '' };
  assert.deepEqual(run([nuget], { ...windows, DECLARED: `${VERSION}\r` }), tested);
  // NuGet drops one of two sources with the same address, and the packages mapped to it.
  assert.deepEqual(run([]), { status: 0, runs, addresses: [feed], patterns: ['*'] });
  assert.equal(run([nuget], { RESULT: '1' }).status, 1);
  assert.equal(run([nuget], { SDKS: '11.0.1' }).status, 1);
  // Without a target, the script would test nothing and pass.
  assert.equal(run([nuget], { TARGETS: '' }).status, 1);
});

interface Step {
  if?: string;
  uses?: string;
  run?: string;
  env?: Record<string, string>;
  with?: Record<string, unknown>;
}

interface Job {
  needs?: string | string[];
  if?: string;
  uses?: string;
  environment?: string;
  permissions?: Record<string, string>;
  strategy?: unknown;
  defaults?: { run: { shell: string } };
  with?: Record<string, string>;
  'timeout-minutes'?: number;
  steps?: Step[];
}

interface Workflow {
  on: Record<string, unknown>;
  concurrency: Record<string, unknown>;
  permissions: Record<string, string>;
  jobs: Record<string, Job>;
}

function readWorkflow(name: string) {
  return parse(readFileSync(`.github/workflows/${name}`, 'utf8')) as Workflow;
}

const workflow = readWorkflow('dotnet-sdk-publish.yml');
const { jobs } = workflow;
const PROJECT = readFileSync('src/permit/PermitSDK.csproj', 'utf8');

test('only an approved release can publish, and only the tested files', () => {
  const { on, concurrency, permissions } = workflow;
  assert.deepEqual(on, { release: { types: ['published'] }, workflow_dispatch: null });
  assert.deepEqual(permissions, { contents: 'read' });
  // A rehearsal must not hold up a release, and no waiting release may be dropped.
  assert.deepEqual(concurrency, {
    group: "${{ github.event_name == 'release' && 'nuget-release' || github.run_id }}",
    'cancel-in-progress': false,
    queue: 'max',
  });
  assert.deepEqual(Object.keys(jobs), [
    'validate',
    'build',
    'test-package',
    'publish',
    'verify',
    'reference',
    'notify',
  ]);
  const text = (name: string) => JSON.stringify(jobs[name]);
  assert.match(text('validate'), /check-release\.sh/u);
  assert.match(text('validate'), /check-environment\.sh release"/u);
  assert.equal(jobs['build']?.uses, './.github/workflows/build.yml');
  assert.equal(jobs['build'].needs, 'validate');

  // The policy on nuget.org names this file, so the login has to stay here.
  const { publish } = jobs;
  assert.ok(publish?.steps);
  assert.equal(publish.if, "github.event_name == 'release'");
  assert.deepEqual(publish.needs, ['validate', 'build', 'test-package']);
  assert.equal(publish.environment, 'release');
  // The job that can publish has the permissions of the one that published 1.9, and no more.
  assert.deepEqual(publish.permissions, {
    actions: 'read',
    contents: 'read',
    'id-token': 'write',
    attestations: 'write',
    'artifact-metadata': 'write',
  });
  const position = (pattern: RegExp) => {
    const index = publish.steps?.findIndex(({ uses, run }) => pattern.test(uses ?? run ?? ''));
    assert.notEqual(index, -1, String(pattern));
    return index ?? -1;
  };
  // GitHub creates a missing environment without protection, and a rerun of this job skips
  // validate. So the job checks its own protection before it does anything else.
  const order = [
    /^actions\/checkout@/u,
    /^bash \.github\/scripts\/check-environment\.sh release$/u,
    /^actions\/download-artifact@/u,
    /^bash \.github\/scripts\/check-files\.sh/u,
    /^actions\/attest@/u,
    /^NuGet\/login@/u,
    /^bash \.github\/scripts\/publish-package\.sh$/u,
  ].map((pattern) => position(pattern));
  assert.deepEqual(
    order,
    order.toSorted((a, b) => a - b),
  );
  assert.deepEqual(order.slice(0, 2), [0, 1]);
  // Nothing that restores, builds or installs code may run beside the credentials.
  assert.doesNotMatch(text('publish'), /dotnet |pnpm|consumer\.sh|setup-/u);

  for (const [name, job] of Object.entries(jobs)) {
    const approved = name === 'publish';
    assert.equal(job.environment !== undefined, approved, name);
    // GitHub Pages needs an identity too. The policy on nuget.org accepts only that of
    // the environment release.
    const identity = approved || name === 'reference';
    assert.equal(job.permissions?.['id-token'] === 'write', identity, name);
    assert.equal(job.permissions?.['attestations'] === 'write', approved, name);
    assert.equal(/NuGet\/login/u.test(text(name)), approved, name);
    assert.equal(/secrets\./u.test(text(name)), name === 'notify', name);
    // Each job that uses the files compares them with the hash that the build job reported.
    if (/download-artifact/u.test(text(name))) {
      assert.match(text(name), /"DIGEST":"\$\{\{ needs\.build\.outputs\.digest \}\}"/u);
      assert.match(text(name), /check-files\.sh \\"\$RUNNER_TEMP\/nuget\\" \\"\$DIGEST\\"/u);
    }
  }
});

const TEST_PACKAGE = readWorkflow('test-package.yml');

test('every pull request and release installs its package on each system', () => {
  const digest = '${{ needs.build.outputs.digest }}';
  const pullRequest = readWorkflow('tests.yml').jobs['package'];
  assert.equal(pullRequest?.uses, './.github/workflows/test-package.yml');
  assert.deepEqual(pullRequest.with, { digest });
  const release = jobs['test-package'];
  assert.equal(release?.uses, './.github/workflows/test-package.yml');
  const version = '${{ needs.validate.outputs.version }}';
  assert.deepEqual(release.with, { version, digest });

  const { install } = TEST_PACKAGE.jobs;
  assert.deepEqual(install?.strategy, {
    'fail-fast': false,
    matrix: { system: ['ubuntu-24.04', 'macos-26', 'windows-2025'] },
  });
  // With options after the name, GitHub could start the Bash of WSL on Windows.
  assert.equal(install.defaults?.run.shell, 'bash');
  assert.deepEqual(
    install.steps?.flatMap(({ run }) => run ?? []),
    [
      'bash .github/scripts/check-files.sh "$RUNNER_TEMP/nuget" "$DIGEST"',
      'bash .github/scripts/consumer.sh "$RUNNER_TEMP/nuget"',
    ],
  );
});

test('customer projects run without secrets, on every .NET version of the package', () => {
  assert.deepEqual(TEST_PACKAGE.permissions, { contents: 'read' });
  assert.deepEqual(jobs['test-package']?.permissions, { contents: 'read' });
  assert.doesNotMatch(JSON.stringify(TEST_PACKAGE), /secrets\.|github\.token|GH_TOKEN/u);
  assert.match(JSON.stringify(jobs['verify']), /consumer\.sh"/u);
  const targets = /<TargetFrameworks>([^<]+)</u.exec(PROJECT)?.[1]?.split(';');
  const pinned = JSON.parse(readFileSync('global.json', 'utf8')).sdk.version;
  for (const job of [TEST_PACKAGE.jobs['install'], jobs['verify']]) {
    const setup = job?.steps?.find(({ uses }) => uses?.startsWith('actions/setup-dotnet@'))?.with;
    assert.equal(setup?.['global-json-file'], 'global.json');
    const installed = [String(setup['dotnet-version']), pinned];
    assert.deepEqual(
      installed.map((version) => `net${version.split('.')[0]}.0`),
      targets,
    );
  }
});

test('the jobs that wait for NuGet have more time than the wait', () => {
  for (const name of ['publish', 'verify']) {
    assert.ok((jobs[name]?.['timeout-minutes'] ?? 0) >= 45, name);
  }
});

test('every release attempt is reported, also a failed one', () => {
  const { notify } = jobs;
  assert.ok(Array.isArray(notify?.needs));
  assert.deepEqual(
    notify.needs,
    Object.keys(jobs).filter((name) => name !== 'notify'),
  );
  assert.equal(notify.if, "${{ always() && github.event_name == 'release' }}");
});

test('the project keeps the package checks, the symbols and a repeatable build', () => {
  assert.match(PROJECT, /<EnablePackageValidation>true</u);
  assert.match(PROJECT, /<PackageValidationBaselineVersion>\d+\.\d+\.\d+</u);
  assert.match(PROJECT, /<SymbolPackageFormat>snupkg</u);
  assert.match(
    readFileSync('Directory.Build.props', 'utf8'),
    /<ContinuousIntegrationBuild\s[^>]*GITHUB_ACTIONS[^>]*>true</u,
  );
});
