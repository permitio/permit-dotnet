import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { existsSync, mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { test, type TestContext } from 'node:test';

const KEY = 'permit_key_FAKE_environment';
const IMAGE = `permitio/pdp-v2:0.9.17@sha256:${'a'.repeat(64)}`;

function temp(context: TestContext): string {
  const folder = mkdtempSync(join(tmpdir(), 'live-'));
  context.after(() => rmSync(folder, { recursive: true }));
  return folder;
}

// Records each call. FAIL is a docker command that fails, STATE is the state of the container.
const DOCKER = `echo "$*" >>"$FOLDER/calls"
if [[ $1 == "\${FAIL:-}" ]]; then echo "::error::\${MESSAGE:-refused}"; exit 1; fi
case "$1" in
  run) printf '%s %s' "$PDP_API_KEY" "$PDP_CONTROL_PLANE" >"$FOLDER/container" ;;
  container) echo "\${STATE:-running}" ;;
  logs)
    printf '"GET /healthy HTTP/1.1"\\n::error::from the PDP\\n'
    for ((i = 0; i < \${REFUSALS:-0}; i++)); do
      echo 'CRITICAL | An invalid API key was specified. Please verify it.'
    done
    for reason in \${REASONS:-}; do echo "[$RANDOM] Health check failed: $reason"; done ;;
esac`;

function pdp(context: TestContext) {
  const folder = temp(context);
  const stub = (name: string, body: string) =>
    writeFileSync(join(folder, name), `#!/usr/bin/env bash\nset -euo pipefail\n${body}\n`, {
      mode: 0o700,
    });
  stub('docker', DOCKER);
  stub('curl', 'printf "${HEALTH:-200}"');
  stub('sleep', '/bin/sleep 0.1');
  return (command: string, env: Record<string, string> = {}) => {
    const result = spawnSync('bash', ['.github/scripts/pdp.sh', command], {
      encoding: 'utf8',
      env: {
        PATH: `${folder}:${process.env['PATH']}`,
        FOLDER: folder,
        PDP_IMAGE: IMAGE,
        PERMIT_LIVE_API_URL: 'https://api.example.com',
        PERMIT_LIVE_ENV_API_KEY: KEY,
        PDP_HEALTH_TIMEOUT: '1',
        ...env,
      },
    });
    const calls = join(folder, 'calls');
    const container = join(folder, 'container');
    return {
      status: result.status,
      log: result.stdout + result.stderr,
      calls: existsSync(calls) ? readFileSync(calls, 'utf8') : '',
      container: existsSync(container) ? readFileSync(container, 'utf8') : '',
    };
  };
}

test('the PDP gets the key of the environment by name and listens locally', (context) => {
  const { status, log, calls, container } = pdp(context)('up');
  assert.equal(status, 0, log);
  assert.equal(container, `${KEY} https://api.example.com`);
  assert.match(calls, /--publish 127\.0\.0\.1:7766:7000/u);
  assert.ok(calls.includes(IMAGE));
  assert.ok(!`${calls}${log}`.includes(KEY));
});

test('a PDP that stops, stays unhealthy or cannot start fails the step', (context) => {
  const run = pdp(context);
  assert.match(run('up', { STATE: 'exited' }).log, /::error title=PDP::.*exited/u);
  assert.match(run('up', { HEALTH: '503' }).log, /not healthy after 1 seconds/u);
  for (const env of [
    { STATE: 'exited' },
    { HEALTH: '503' },
    { FAIL: 'pull' },
    { FAIL: 'run' },
    { PDP_IMAGE: 'permitio/pdp-v2' },
    { PDP_IMAGE: '--privileged' },
    { PERMIT_LIVE_ENV_API_KEY: '' },
  ]) {
    assert.equal(run('up', env as Record<string, string>).status, 2, JSON.stringify(env));
  }
});

test('a refused API key fails the step before the time is up', (context) => {
  const run = pdp(context);
  const unhealthy = { HEALTH: '503', PDP_HEALTH_TIMEOUT: '30' };
  const refused = run('up', { ...unhealthy, REFUSALS: '10' });
  assert.equal(refused.status, 2);
  assert.match(refused.log, /::error title=PDP::Permit refused the API key/u);
  assert.doesNotMatch(refused.log, /not healthy after/u);
  // The PDP tries again by itself, so a few refusals can still end well.
  assert.equal(run('up', { REFUSALS: '3' }).status, 0);
  assert.match(run('up', { HEALTH: '503', REFUSALS: '3' }).log, /not healthy after 1 seconds/u);
});

test('the log of the PDP has a failed health check once for each reason', (context) => {
  const { log } = pdp(context)('logs', { REASONS: 'opa opa opa horizon horizon' });
  assert.deepEqual(log.match(/(?<=Health check failed: )\w+/gu), ['opa', 'horizon']);
});

test('the log of the PDP runs no workflow command and leaves out health checks', (context) => {
  const { status, log } = pdp(context)('logs');
  assert.equal(status, 0);
  assert.match(log, /^::stop-commands::(\w+)\n::error::from the PDP\n::\1::\n$/u);
});

test('removing a PDP that never started succeeds', (context) => {
  const run = pdp(context);
  assert.equal(run('down').status, 0);
  assert.equal(run('down', { FAIL: 'rm', MESSAGE: 'No such container' }).status, 0);
  assert.equal(run('down', { FAIL: 'rm' }).status, 2);
  assert.equal(run('restart').status, 2);
});

// Builds with the Permit.dll in BUILT, and records the options of a run.
const DOTNET = `if [[ $1 == build ]]; then
  output=$(dirname "$2")/bin/Release/net10.0
  mkdir -p "$output"
  printf '%s' "$BUILT" >"$output/Permit.dll"
else
  shift
  echo "ran $*"
  exit "\${RESULT:-0}"
fi`;

test('live tests run only with the Permit.dll of the package', (context) => {
  const folder = temp(context);
  const write = (path: string, text: string, mode = 0o600) => {
    mkdirSync(dirname(join(folder, path)), { recursive: true });
    writeFileSync(join(folder, path), text, { mode });
  };
  write('bin/dotnet', `#!/usr/bin/env bash\nset -euo pipefail\n${DOTNET}\n`, 0o700);
  write('scripts/live-tests.sh', readFileSync('scripts/live-tests.sh', 'utf8'));
  for (const file of ['Scenarios.cs', 'PermitLiveTests.csproj', 'xunit.runner.json']) {
    write(`tests/PermitLiveTests/${file}`, file);
  }
  write('lib/net10.0/Permit.dll', 'packed');
  const zip = spawnSync('zip', ['-q', 'Permit.2.0.0.nupkg', 'lib/net10.0/Permit.dll'], {
    cwd: folder,
  });
  assert.equal(zip.status, 0);
  const run = (env: Record<string, string>) =>
    spawnSync('bash', ['scripts/live-tests.sh', 'Permit.2.0.0.nupkg', '--list-tests'], {
      cwd: folder,
      encoding: 'utf8',
      env: { PATH: `${join(folder, 'bin')}:${process.env['PATH']}`, ...env },
    });
  const good = run({ BUILT: 'packed' });
  assert.equal(good.status, 0, good.stderr);
  assert.match(good.stdout, /^ran --list-tests$/mu);
  const wrong = run({ BUILT: 'another' });
  assert.equal(wrong.status, 1);
  assert.match(wrong.stderr, /::error::.*not built with the Permit\.dll/u);
  assert.doesNotMatch(wrong.stdout, /^ran/mu);
  assert.equal(run({ BUILT: 'packed', RESULT: '2' }).status, 2, 'A scenario failed.');
});

test('live tests that ran nothing or skipped a scenario fail', (context) => {
  const folder = temp(context);
  const sources = join(folder, 'tests/PermitLiveTests');
  const report = join(folder, 'live.trx');
  mkdirSync(sources, { recursive: true });
  const check = (leg: string) =>
    spawnSync('bash', [join(import.meta.dirname, 'check-live-tests.sh'), leg, report], {
      cwd: folder,
    }).status;
  const write = (...results: [string, string][]) => {
    const rows = results.map(
      ([name, outcome]) =>
        `<UnitTestResult testName="PermitLiveTests.${name}" outcome="${outcome}"/>`,
    );
    writeFileSync(report, `<TestRun><Results>${rows.join('')}</Results></TestRun>`);
  };
  write(['RoleScenarios.Roles', 'Passed']);
  assert.equal(check('pinned'), 1, 'There is no scenario class.');
  writeFileSync(join(sources, 'RoleScenarios.cs'), '');
  assert.equal(check('pinned'), 0);
  write();
  assert.equal(check('pinned'), 1);
  rmSync(report);
  assert.equal(check('pinned'), 1);
  write(['GroupScenarios.Members', 'Passed']);
  assert.equal(check('pinned'), 1, 'Another class ran.');
  for (const outcome of ['NotExecuted', 'Failed']) {
    write(['RoleScenarios.Roles', 'Passed'], ['RoleScenarios.Resource_roles', outcome]);
    assert.equal(check('pinned'), 1, outcome);
  }
  write(['RoleScenarios.Roles', 'Passed'], ['RoleScenarios.Resource_roles', 'Passed']);
  assert.equal(check('pinned'), 0);
  const container = join(sources, 'ContainerPdpScenarios.cs');
  writeFileSync(container, '');
  assert.equal(check('pinned'), 1);
  assert.equal(check('cloud'), 0);
  rmSync(container);
  writeFileSync(join(sources, 'CloudPdpScenarios.cs'), '');
  assert.equal(check('pinned'), 0);
  assert.equal(check('newest'), 0);
  assert.equal(check('cloud'), 1);
});
