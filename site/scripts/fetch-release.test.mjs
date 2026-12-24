// Runs the real script against a local stand-in for the GitHub API, in a temp folder, so the files it writes and removes are checked.
import assert from 'node:assert/strict';
import { spawn } from 'node:child_process';
import { createHash } from 'node:crypto';
import { existsSync } from 'node:fs';
import { mkdtemp, readFile, rm, writeFile, mkdir } from 'node:fs/promises';
import { createServer } from 'node:http';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { after, before, test } from 'node:test';
import { fileURLToPath } from 'node:url';

const script = join(dirname(fileURLToPath(import.meta.url)), 'fetch-release.mjs');
const body = Buffer.from('pretend this is Quickdraw.exe');
const sha = createHash('sha256').update(body).digest('hex');
let server;
let base;
let apiAuth;
let downloadAuth;
let scenario;

before(async () => {
  server = createServer((req, res) => {
    if (req.url.includes('/releases?')) {
      if (scenario === 'nolist') return void res.writeHead(500).end();
      // A full first page, so the script has to ask for the second.
      const page = Number(new URL(req.url, base).searchParams.get('page'));
      const entry = (n) => ({ tag_name: `v${n}.0.0`, published_at: new Date(n * 86400000).toISOString(), html_url: 'u', body: '' });
      res.setHeader('content-type', 'application/json');
      return void res.end(JSON.stringify(page === 1 ? Array.from({ length: 100 }, (_, i) => entry(i + 2)) : [entry(1)]));
    }
    if (req.url.endsWith('/releases/latest')) {
      apiAuth = req.headers.authorization;
      if (scenario === 'notfound') return void res.writeHead(404).end();
      const asset = {
        name: 'Quickdraw.exe', size: body.length, browser_download_url: `${base}/download/Quickdraw.exe`,
        digest: scenario === 'mismatch' ? `sha256:${'0'.repeat(64)}` : scenario === 'nodigest' ? null : `sha256:${sha}`,
      };
      res.setHeader('content-type', 'application/json');
      return void res.end(JSON.stringify({
        tag_name: 'v9.9.9', draft: false, prerelease: false, published_at: '2026-12-21T19:50:18Z',
        html_url: 'https://example.test/release', assets: [asset],
      }));
    }
    if (req.url === '/download/Quickdraw.exe') {
      downloadAuth = req.headers.authorization;
      return void res.end(body);
    }
    res.writeHead(404).end();
  });
  await new Promise((resolve) => server.listen(0, '127.0.0.1', resolve));
  base = `http://127.0.0.1:${server.address().port}`;
});
after(() => server.close());

async function run(name, env = {}) {
  scenario = name;
  const dir = await mkdtemp(join(tmpdir(), 'quickdraw-site-'));
  await mkdir(join(dir, 'public'));
  await mkdir(join(dir, 'src'));
  // A leftover from an earlier good build, which a failed run must not leave deployable.
  await writeFile(join(dir, 'public', 'Quickdraw.exe'), 'old');
  await writeFile(join(dir, 'src', 'release.json'), '{}');
  await writeFile(join(dir, 'src', 'releases.json'), '[]');
  await writeFile(join(dir, 'public', 'version.json'), '{}');
  const child = spawn(process.execPath, [script], {
    env: { ...process.env, GITHUB_TOKEN: '', QUICKDRAW_RELEASE_API: base, QUICKDRAW_SITE_ROOT: dir, ...env },
  });
  let output = '';
  child.stdout.on('data', (d) => (output += d));
  child.stderr.on('data', (d) => (output += d));
  const code = await new Promise((resolve) => child.on('close', resolve));
  return { dir, code, output };
}

test('mirrors the exe and records its SHA256', async () => {
  const { dir, code } = await run('good');
  assert.equal(code, 0);
  assert.deepEqual(await readFile(join(dir, 'public', 'Quickdraw.exe')), body);
  const info = JSON.parse(await readFile(join(dir, 'src', 'release.json'), 'utf8'));
  assert.equal(info.sha256, sha);
  assert.equal(info.version, '9.9.9');
  const version = JSON.parse(await readFile(join(dir, 'public', 'version.json'), 'utf8'));
  assert.deepEqual([version.version, version.sha256], ['9.9.9', sha]);
  const changelog = JSON.parse(await readFile(join(dir, 'src', 'releases.json'), 'utf8'));
  assert.deepEqual([changelog.length, changelog[0].tag, changelog.at(-1).tag], [101, 'v101.0.0', 'v1.0.0']);
  await rm(dir, { recursive: true });
});

test('sends the token to the API only', async () => {
  apiAuth = downloadAuth = undefined;
  const { dir, code } = await run('good', { GITHUB_TOKEN: 'secret-token' });
  assert.equal(code, 0);
  assert.equal(apiAuth, 'Bearer secret-token');
  assert.equal(downloadAuth, undefined, 'the file download must not carry the token');
  await rm(dir, { recursive: true });
});

for (const [name, message] of [
  ['mismatch', /SHA256 mismatch/],
  ['nodigest', /no digest/],
  ['notfound', /404/],
  ['nolist', /500/],
]) {
  test(`fails loudly and removes the old download: ${name}`, async () => {
    const { dir, code, output } = await run(name);
    assert.equal(code, 1);
    assert.match(output, message);
    assert.match(output, /no page can ship/);
    assert.equal(existsSync(join(dir, 'public', 'Quickdraw.exe')), false);
    assert.equal(existsSync(join(dir, 'src', 'release.json')), false);
    assert.equal(existsSync(join(dir, 'src', 'releases.json')), false);
    assert.equal(existsSync(join(dir, 'public', 'version.json')), false);
    await rm(dir, { recursive: true });
  });
}
