import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { mkdirSync, mkdtempSync, readdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { test, type TestContext } from 'node:test';
import { parse } from 'yaml';

interface Job {
  name: string;
  uses?: string;
  if?: string;
  needs?: string | string[];
  with?: { leg: string; pdp: string };
  secrets?: Record<string, string>;
  'timeout-minutes': number;
  steps: Step[];
}

interface Step {
  name?: string;
  uses?: string;
  if?: string;
  run?: string;
  with?: Record<string, string>;
}

interface Workflow {
  on: { pull_request: null; push: { branches: string[] } };
  permissions: { contents: string };
  jobs: Record<string, Job> & {
    ci: Job & { needs: string[] };
    alert: Job;
  };
}

const workflow = parse(readFileSync('.github/workflows/tests.yml', 'utf8')) as Workflow;
const { jobs } = workflow;

test('CI protects every PR and requires every relevant job', () => {
  assert.deepEqual(workflow.on, { pull_request: null, push: { branches: ['main'] } });
  assert.deepEqual(workflow.permissions, { contents: 'read' });
  for (const job of Object.values(jobs)) {
    if (job.uses) {
      assert.match(job.uses, /^\.\/\.github\/workflows\/(?:build|live|test-package)\.yml$/u);
    } else {
      assert.ok(job['timeout-minutes'] > 0);
    }
  }
  assert.equal(jobs.ci.name, 'CI');
  assert.equal(jobs.ci.if, 'always()');
  const gates = Object.keys(jobs).filter((name) => name !== 'ci' && name !== 'alert');
  assert.deepEqual(jobs.ci.needs.toSorted(), gates.toSorted());
});

const ADVISORY = ['live-newest', 'live-cloud'];

function runGate(event: string, results: Record<string, { result: string }>, fork = false) {
  const gate = jobs.ci.steps[0]?.run;
  assert.ok(gate);
  return spawnSync('bash', ['-euo', 'pipefail', '-c', gate], {
    encoding: 'utf8',
    env: {
      PATH: process.env['PATH'],
      GITHUB_EVENT_NAME: event,
      RESULTS: JSON.stringify(results),
      FORK: String(fork),
    },
  });
}

test('a cancelled, failed or unexpectedly skipped check blocks CI', () => {
  for (const event of ['pull_request', 'push']) {
    const results = Object.fromEntries(
      jobs.ci.needs.map((name) => [
        name,
        { result: name === 'review' && event === 'push' ? 'skipped' : 'success' },
      ]),
    );
    const run = (overrides: Record<string, { result: string }>) =>
      runGate(event, { ...results, ...overrides });
    assert.equal(run({}).status, 0);
    assert.doesNotMatch(run({}).stdout, /::(?:error|warning)/u);
    for (const name of jobs.ci.needs) {
      for (const result of ['failure', 'cancelled', 'skipped']) {
        if (results[name]?.result === result) continue;
        const { status, stdout } = run({ [name]: { result } });
        if (ADVISORY.includes(name)) {
          assert.equal(status, 0, `${name} ${result}`);
          assert.ok(stdout.includes(`::warning title=Advisory live tests::${name}: ${result}`));
        } else {
          assert.equal(status, 1, `${name} ${result}`);
        }
      }
    }
    const { live: _live, ...withoutLive } = results;
    assert.equal(runGate(event, withoutLive).status, 1);
  }
});

test('a run without the live tests blocks CI and says what a maintainer does', () => {
  const results = Object.fromEntries(
    jobs.ci.needs.map((name) => [
      name,
      { result: name.startsWith('live') ? 'skipped' : 'success' },
    ]),
  );
  const fork = runGate('pull_request', results, true);
  assert.equal(fork.status, 1);
  assert.match(fork.stdout, /::error.*branch of this repository/u);
  const dependabot = runGate('pull_request', results);
  assert.equal(dependabot.status, 1);
  assert.match(dependabot.stdout, /::error.*Push a commit/u);
  // Without a package there are no live tests either, and a new commit would not help.
  const broken = runGate('pull_request', { ...results, build: { result: 'failure' } });
  assert.equal(broken.status, 1);
  assert.doesNotMatch(broken.stdout, /::error/u);
});

const SECRET = 'PERMITIO_SDK_CI_PROJECT_API_KEY';

test('forks and Dependabot never get the key, and the pinned PDP is that of the specs', () => {
  const sources = JSON.parse(readFileSync('api-specs/sources.json', 'utf8')) as {
    'pdp-container': { image: string };
  };
  const legs = Object.values(jobs).filter((job) => job.uses?.endsWith('live.yml'));
  assert.deepEqual(
    legs.map((job) => job.with?.leg),
    ['pinned', 'newest', 'cloud'],
  );
  assert.equal(jobs['live']?.with?.pdp, sources['pdp-container'].image);
  for (const job of legs) {
    assert.equal(job.needs, 'build');
    assert.match(job.if ?? '', /head\.repo\.full_name == github\.repository &&/u);
    assert.match(job.if ?? '', /github\.actor != 'dependabot\[bot\]'/u);
    assert.deepEqual(Object.keys(job.secrets ?? {}), [SECRET]);
  }
});

function readJob(file: string) {
  const { env, jobs: found } = parse(readFileSync(`.github/workflows/${file}`, 'utf8')) as {
    env?: Record<string, string>;
    jobs: { test: Job & { env?: unknown } };
  };
  return { env, job: found.test };
}

test('live tests hand the key only to the steps that need it and always clean up', () => {
  const { env, job } = readJob('live.yml');
  assert.ok(!JSON.stringify([env, job.env ?? null]).includes(SECRET));
  const withKey = job.steps.filter((step) => JSON.stringify(step).includes(SECRET));
  assert.deepEqual(
    withKey.map((step) => step.name),
    ['Create a scratch environment', 'Run the live scenarios', 'Delete the scratch environment'],
  );
  const last = job.steps.at(-1);
  assert.equal(last?.if, '${{ always() }}');
  assert.match(last?.run ?? '', /scratch-env\.ts delete$/u);
});

test('live tests use the package of the build job, and build before they create anything', () => {
  const build = readJob('build.yml').job.steps;
  const upload = build.find((step) => step.with?.['name'] === 'nuget');
  assert.match(upload?.uses ?? '', /^actions\/upload-artifact@/u);
  assert.equal(upload?.if, undefined);
  const { steps } = readJob('live.yml').job;
  const download = steps.find((step) => step.with?.['name'] === 'nuget');
  assert.match(download?.uses ?? '', /^actions\/download-artifact@/u);
  const names = steps.map((step) => step.name);
  const compile = names.indexOf('Build the scenarios before the environment exists');
  assert.ok(compile > 0 && compile < names.indexOf('Create a scratch environment'));
});

test('each live job leaves out the classes for the other PDP', (context) => {
  const { steps } = readJob('live.yml').job;
  const script = steps.find((step) => step.name === 'Run the live scenarios')?.run;
  assert.ok(script);
  const folder = tempDirectory(context);
  writeFileSync(join(folder, 'bash'), '#!/bin/sh\necho "$*"\n', { mode: 0o700 });
  const filters = (leg: string) => {
    const { status, stdout, stderr } = spawnSync('/bin/bash', ['-euo', 'pipefail', '-c', script], {
      encoding: 'utf8',
      env: { PATH: `${folder}:${process.env['PATH']}`, RUNNER_TEMP: folder, LEG: leg },
    });
    assert.equal(status, 0, stderr);
    return stdout.match(/--filter-not-class \S+/gu);
  };
  assert.deepEqual(filters('pinned'), ['--filter-not-class *CloudPdp*']);
  assert.deepEqual(filters('newest'), ['--filter-not-class *CloudPdp*']);
  assert.deepEqual(filters('cloud'), ['--filter-not-class *ContainerPdp*']);
});

function tempDirectory(context: TestContext) {
  const folder = mkdtempSync(join(tmpdir(), 'dotnet-ci-'));
  context.after(() => rmSync(folder, { recursive: true }));
  return folder;
}

test('an unverified Gitleaks download is rejected before extraction', (context) => {
  const folder = tempDirectory(context);
  writeFileSync(
    join(folder, 'curl'),
    '#!/usr/bin/env bash\nset -euo pipefail\necho invalid > "$RUNNER_TEMP/gitleaks.tar.gz"\n',
    { mode: 0o700 },
  );
  const result = spawnSync('bash', ['.github/scripts/install-gitleaks.sh'], {
    encoding: 'utf8',
    env: { RUNNER_TEMP: folder, PATH: `${folder}:${process.env['PATH']}`, LC_ALL: 'C' },
  });
  assert.equal(result.status, 2);
  assert.match(result.stderr, /Gitleaks checksum mismatch/u);
});

test('Gitleaks rejects empty scans, failed git commands and findings', (context) => {
  const folder = tempDirectory(context);
  const scan = (message: string, code: number) => {
    writeFileSync(
      join(folder, 'gitleaks'),
      `#!/usr/bin/env bash\nset -euo pipefail\necho "${message}"\nexit ${code}\n`,
      { mode: 0o700 },
    );
    return spawnSync('bash', ['.github/scripts/scan-commits.sh'], {
      env: {
        PATH: `${folder}:${process.env['PATH']}`,
        RUNNER_TEMP: folder,
        SCAN_BASE: 'a'.repeat(40),
        SCAN_HEAD: 'b'.repeat(40),
      },
    }).status;
  };
  writeFileSync(
    join(folder, 'git'),
    `#!/usr/bin/env bash
set -euo pipefail
case "$1" in
rev-parse) echo false ;;
rev-list) echo 1 ;;
cat-file) exit 0 ;;
*) exit 2 ;;
esac
`,
    { mode: 0o700 },
  );
  assert.equal(scan('1 commits scanned.', 0), 0);
  assert.equal(scan('0 commits scanned.', 0), 2);
  assert.equal(scan('1 commits scanned. stderr is not empty', 0), 2);
  assert.equal(scan('1 commits scanned.', 10), 1);
  assert.equal(scan('1 commits scanned.', 127), 2);
});

test('both runtimes must run all offline tests and cover changed SDK lines', (context) => {
  const folder = tempDirectory(context);
  writeFileSync(
    join(folder, 'git'),
    '#!/usr/bin/env bash\nset -euo pipefail\n' +
      'echo "+++ src/permit/Permit.cs"\necho "@@ -0,0 +2 @@"\n',
    { mode: 0o700 },
  );
  const run = () =>
    spawnSync('bash', ['.github/scripts/check-tests.sh', folder], {
      env: {
        PATH: `${folder}:${process.env['PATH']}`,
        GITHUB_EVENT_NAME: 'pull_request',
        COVERAGE_BASE: 'a'.repeat(40),
      },
    }).status;
  const report = (
    runtime: string,
    total: number,
    passed: number,
    hits: number,
    file = 'Permit.cs',
  ) => {
    const directory = join(folder, runtime);
    mkdirSync(directory, { recursive: true });
    writeFileSync(
      join(directory, `PermitTests_${runtime}_x64.trx`),
      `<TestRun><ResultSummary>
        <Counters total="${total}" passed="${passed}"/>
      </ResultSummary></TestRun>`,
    );
    writeFileSync(
      join(directory, 'coverage.cobertura.1.xml'),
      `<coverage><packages><package><classes><class filename="${file}"><lines>
         <line number="1" hits="1"/>
         <line number="2" hits="${hits}"/>
       </lines></class></classes></package></packages></coverage>`,
    );
  };
  report('net10.0', 3, 3, 1);
  assert.equal(run(), 1);
  report('net11.0', 0, 0, 1);
  assert.equal(run(), 1);
  report('net11.0', 2, 1, 1);
  assert.equal(run(), 1);
  report('net11.0', 2, 2, 0);
  assert.equal(run(), 1);
  // The names of a build in CI.
  report('net11.0', 2, 2, 0, 'home/runner/work/sdk/src/permit/Permit.cs');
  assert.equal(run(), 1);
  report('net11.0', 2, 2, 1, 'home/runner/work/sdk/src/permit/Permit.cs');
  assert.equal(run(), 0);
  report('net11.0', 2, 2, 1, 'permit/Permit.cs');
  assert.equal(run(), 1);
  report('net11.0', 2, 2, 1);
  assert.equal(run(), 0);
});

test('every workflow and the contributor guide name the same .NET 10 SDK', () => {
  const folder = '.github/workflows';
  const named = readdirSync(folder).flatMap((file) => {
    const { jobs: all } = parse(readFileSync(join(folder, file), 'utf8')) as Workflow;
    return Object.values(all)
      .flatMap(({ steps = [] }) => steps)
      .flatMap(({ with: inputs }) => inputs?.['dotnet-version'] ?? [])
      .map((version) => ({ file, version }));
  });
  const guide = readFileSync('CONTRIBUTING.md', 'utf8');
  const version = /\.NET SDK (?<version>10\.\d+\.\d+)/u.exec(guide)?.groups?.['version'];
  assert.ok(version && named.length > 0);
  assert.deepEqual(
    named.filter((place) => place.version !== version),
    [],
    `CONTRIBUTING.md names ${version}`,
  );
});

test('CI runs Gitleaks and zizmor in the versions of the Git hooks', () => {
  // Dependabot raises only the hooks.
  const hooks = readFileSync('.pre-commit-config.yaml', 'utf8');
  const hook = (repo: string) =>
    new RegExp(`/${repo}\\n +rev: \\S+ # frozen: v(\\S+)`, 'u').exec(hooks)?.[1];
  const installer = readFileSync('.github/scripts/install-gitleaks.sh', 'utf8');
  const zizmor = jobs['workflows']?.steps.find(({ uses }) => uses?.includes('zizmor-action'));

  assert.ok(hook('gitleaks') && hook('zizmor-pre-commit'));
  assert.equal(/^version=(\S+)$/mu.exec(installer)?.[1], hook('gitleaks'));
  assert.equal(zizmor?.with?.['version'], hook('zizmor-pre-commit'));
});

test('Dependabot targets the private tooling package and respects the Node.js major', () => {
  const { updates } = parse(readFileSync('.github/dependabot.yml', 'utf8')) as {
    updates: { 'package-ecosystem': string; directory: string; ignore?: unknown[] }[];
  };
  const npm = updates.filter((entry) => entry['package-ecosystem'] === 'npm');
  assert.deepEqual(
    npm.map((entry) => entry.directory),
    ['/'],
  );
  assert.deepEqual(npm[0]?.ignore, [
    { 'dependency-name': '@types/node', 'update-types': ['version-update:semver-major'] },
  ]);

  const manifest = JSON.parse(readFileSync('package.json', 'utf8'));
  assert.equal(manifest.private, true);
  assert.match(manifest.packageManager, /^pnpm@\d+\.\d+\.\d+$/u);
  assert.equal(
    manifest.devDependencies['@types/node'].split('.')[0],
    manifest.engines.node.split('.')[0],
  );
});
