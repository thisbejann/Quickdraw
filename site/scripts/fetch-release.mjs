// Mirrors the latest published Quickdraw.exe into public/ and writes what the site says about releases:
// src/release.json (the latest), src/releases.json (the changelog) and public/version.json.
// Fails loudly (exit 1) rather than letting a page ship without a checked download.
import { createHash } from 'node:crypto';
import { existsSync } from 'node:fs';
import { mkdir, readFile, rename, rm, writeFile } from 'node:fs/promises';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import {
  ASSET_NAME, ReleaseError, buildChangelog, buildReleaseInfo, buildVersionInfo, checkDigest, checkSize, pickAsset,
} from './release-lib.mjs';

// QUICKDRAW_SITE_ROOT lets the tests write somewhere other than the real public/ and src/.
const root = process.env.QUICKDRAW_SITE_ROOT ?? join(dirname(fileURLToPath(import.meta.url)), '..');
const exePath = join(root, 'public', ASSET_NAME);
const infoPath = join(root, 'src', 'release.json');
const changelogPath = join(root, 'src', 'releases.json');
const versionPath = join(root, 'public', 'version.json');
const outputs = [exePath, infoPath, changelogPath, versionPath];
const api = (process.env.QUICKDRAW_RELEASE_API ?? 'https://api.github.com').replace(/\/+$/, '');
const token = process.env.GITHUB_TOKEN;
const repo = 'thisbejann/Quickdraw';

// The token goes only to the release API. The file download needs none, and it must not reach other hosts.
function headers(accept, withToken) {
  const h = { Accept: accept, 'User-Agent': 'quickdraw-site-build' };
  if (withToken && token) h.Authorization = `Bearer ${token}`;
  return h;
}

async function fail(message) {
  // A stale or unchecked download must never be deployable.
  for (const path of outputs.flatMap((p) => [p, `${p}.part`])) await rm(path, { force: true });
  console.error(`\nfetch-release: FAILED\n  ${message}\n`);
  console.error('The site was not built, so no page can ship without a checked download.');
  process.exit(1);
}

async function get(url, accept, withToken = false) {
  let res;
  try {
    res = await fetch(url, { headers: headers(accept, withToken), redirect: 'follow' });
  } catch (e) {
    throw new ReleaseError(`Could not reach ${url}: ${e.cause?.code ?? e.message}`);
  }
  if (!res.ok) {
    const hint = res.status === 403 || res.status === 429
      ? ' GitHub may be rate limiting this machine; set GITHUB_TOKEN.'
      : '';
    throw new ReleaseError(`${url} answered ${res.status} ${res.statusText}.${hint}`);
  }
  return res;
}

// Written beside the target and renamed, so a killed build leaves no half file.
async function write(path, data) {
  await mkdir(dirname(path), { recursive: true });
  await writeFile(`${path}.part`, data);
  await rename(`${path}.part`, path);
}

const json = (value) => `${JSON.stringify(value, null, 2)}\n`;

async function listReleases() {
  const all = [];
  for (let page = 1; ; page++) {
    const batch = await (await get(`${api}/repos/${repo}/releases?per_page=100&page=${page}`, 'application/vnd.github+json', true)).json();
    if (!Array.isArray(batch)) throw new ReleaseError('The release API returned no list of releases.');
    all.push(...batch);
    if (batch.length < 100) return all;
  }
}

async function main() {
  if (process.argv.includes('--if-missing') && outputs.every((p) => existsSync(p))) {
    const info = JSON.parse(await readFile(infoPath, 'utf8'));
    console.log(`fetch-release: reusing ${ASSET_NAME} ${info.tag} (dev).`);
    return;
  }

  console.log(`fetch-release: asking ${api} for the latest ${repo} release${token ? ' (with token)' : ''}...`);
  const release = await (await get(`${api}/repos/${repo}/releases/latest`, 'application/vnd.github+json', true)).json();
  const asset = pickAsset(release);
  const changelog = buildChangelog(await listReleases());

  console.log(`fetch-release: downloading ${ASSET_NAME} from ${release.tag_name}...`);
  const bytes = Buffer.from(await (await get(asset.browser_download_url, 'application/octet-stream')).arrayBuffer());
  if (bytes.length === 0) throw new ReleaseError(`The downloaded ${ASSET_NAME} is empty.`);
  const sha256 = createHash('sha256').update(bytes).digest('hex');
  checkSize(asset, bytes.length);
  checkDigest(asset, sha256);

  const info = buildReleaseInfo(release, sha256, bytes.length);
  await write(exePath, bytes);
  await write(infoPath, json(info));
  await write(changelogPath, json(changelog));
  await write(versionPath, json(buildVersionInfo(info)));
  console.log(`fetch-release: ok. ${release.tag_name}, ${bytes.length} bytes, sha256 ${sha256} (matches GitHub digest)`);
}

try {
  await main();
} catch (e) {
  await fail(e instanceof ReleaseError ? e.message : `Unexpected error: ${e.stack ?? e}`);
}
