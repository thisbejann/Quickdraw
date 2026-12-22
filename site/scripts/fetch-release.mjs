// Mirrors the latest published Quickdraw.exe into public/ and writes src/release.json.
// Fails loudly (exit 1) rather than letting a page ship without a checked download.
import { createHash } from 'node:crypto';
import { existsSync } from 'node:fs';
import { mkdir, readFile, rename, rm, writeFile } from 'node:fs/promises';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { ASSET_NAME, ReleaseError, buildReleaseInfo, checkDigest, checkSize, pickAsset } from './release-lib.mjs';

// QUICKDRAW_SITE_ROOT lets the tests write somewhere other than the real public/ and src/.
const root = process.env.QUICKDRAW_SITE_ROOT ?? join(dirname(fileURLToPath(import.meta.url)), '..');
const exePath = join(root, 'public', ASSET_NAME);
const infoPath = join(root, 'src', 'release.json');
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
  for (const path of [exePath, `${exePath}.part`, infoPath, `${infoPath}.part`]) await rm(path, { force: true });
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

async function main() {
  if (process.argv.includes('--if-missing') && existsSync(exePath) && existsSync(infoPath)) {
    const info = JSON.parse(await readFile(infoPath, 'utf8'));
    console.log(`fetch-release: reusing ${ASSET_NAME} ${info.tag} (dev).`);
    return;
  }

  console.log(`fetch-release: asking ${api} for the latest ${repo} release${token ? ' (with token)' : ''}...`);
  const release = await (await get(`${api}/repos/${repo}/releases/latest`, 'application/vnd.github+json', true)).json();
  const asset = pickAsset(release);

  console.log(`fetch-release: downloading ${ASSET_NAME} from ${release.tag_name}...`);
  const bytes = Buffer.from(await (await get(asset.browser_download_url, 'application/octet-stream')).arrayBuffer());
  if (bytes.length === 0) throw new ReleaseError(`The downloaded ${ASSET_NAME} is empty.`);
  const sha256 = createHash('sha256').update(bytes).digest('hex');
  checkSize(asset, bytes.length);
  checkDigest(asset, sha256);

  await mkdir(dirname(exePath), { recursive: true });
  await mkdir(dirname(infoPath), { recursive: true });
  const exeTmp = `${exePath}.part`;
  await writeFile(exeTmp, bytes);
  await rename(exeTmp, exePath);
  const infoTmp = `${infoPath}.part`;
  await writeFile(infoTmp, `${JSON.stringify(buildReleaseInfo(release, sha256, bytes.length), null, 2)}\n`);
  await rename(infoTmp, infoPath);
  console.log(`fetch-release: ok. ${release.tag_name}, ${bytes.length} bytes, sha256 ${sha256} (matches GitHub digest)`);
}

try {
  await main();
} catch (e) {
  await fail(e instanceof ReleaseError ? e.message : `Unexpected error: ${e.stack ?? e}`);
}
