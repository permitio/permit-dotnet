import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { test } from 'node:test';
import { parse } from 'yaml';

interface Workflow {
  on: Record<string, unknown>;
  jobs: Record<
    string,
    { uses?: string; needs?: string; if?: string; steps?: { name?: string; run?: string }[] }
  >;
}

function read(name: string) {
  return parse(readFileSync(`.github/workflows/${name}`, 'utf8')) as Workflow;
}

test('only a verified final release or a person deploys the reference', () => {
  assert.deepEqual(Object.keys(read('reference.yml').on), ['workflow_call', 'workflow_dispatch']);
  const callers = ['build.yml', 'dotnet-sdk-publish.yml', 'tests.yml'].flatMap((name) =>
    Object.values(read(name).jobs).filter((job) => job.uses?.endsWith('/reference.yml')),
  );
  assert.equal(callers.length, 1);
  assert.equal(callers[0]?.needs, 'verify');
  assert.equal(callers[0]?.if, '${{ !github.event.release.prerelease }}');
});

test('the reference comes only from the tag of the latest release', (context) => {
  const check = read('reference.yml').jobs['build']?.steps?.[0];
  assert.match(check?.name ?? '', /^Refuse/u);
  assert.ok(check?.run);
  const folder = mkdtempSync(join(tmpdir(), 'reference-'));
  context.after(() => rmSync(folder, { recursive: true }));
  const run = (ref: string, gh: string) => {
    writeFileSync(join(folder, 'gh'), `#!/usr/bin/env bash\n${gh}\n`, { mode: 0o700 });
    return spawnSync('bash', ['-euo', 'pipefail', '-c', check.run ?? ''], {
      encoding: 'utf8',
      env: {
        PATH: `${folder}:${process.env['PATH']}`,
        GITHUB_REPOSITORY: 'example/sdk',
        GITHUB_REF: ref,
      },
    });
  };
  assert.equal(run('refs/tags/2.1.0', 'echo 2.1.0').status, 0);
  for (const ref of ['refs/tags/2.0.0', 'refs/tags/2.2.0-rc.1', 'refs/heads/main']) {
    const refused = run(ref, 'echo 2.1.0');
    assert.equal(refused.status, 1, ref);
    assert.match(refused.stdout, /the latest release, 2\.1\.0/u);
  }
  assert.notEqual(run('refs/tags/2.1.0', 'exit 1').status, 0);
});
