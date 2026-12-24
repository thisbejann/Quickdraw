import assert from 'node:assert/strict';
import { test } from 'node:test';
import {
  ReleaseError, buildChangelog, buildReleaseInfo, buildVersionInfo, checkDigest, checkSize, formatDate, formatSize, pickAsset,
} from './release-lib.mjs';

const exe = { name: 'Quickdraw.exe', browser_download_url: 'https://x/Quickdraw.exe', size: 10 };
const release = (over = {}) => ({
  tag_name: 'v1.3.0', draft: false, prerelease: false, published_at: '2026-12-21T19:50:18Z',
  html_url: 'https://github.com/thisbejann/Quickdraw/releases/tag/v1.3.0',
  assets: [{ name: 'notes.txt', browser_download_url: 'https://x/notes.txt' }, exe], ...over,
});
const sha = 'a'.repeat(64);

test('picks the Quickdraw.exe asset among others', () => {
  assert.equal(pickAsset(release()), exe);
});
test('rejects a release without the exe', () => {
  assert.throws(() => pickAsset(release({ assets: [] })), /no asset named Quickdraw\.exe/);
});
test('rejects a draft', () => {
  assert.throws(() => pickAsset(release({ draft: true })), /draft/);
});
test('rejects a prerelease', () => {
  assert.throws(() => pickAsset(release({ prerelease: true })), /prerelease/);
});
test('rejects an empty API answer', () => {
  assert.throws(() => pickAsset(null), ReleaseError);
});
test('accepts a matching digest, case-insensitively', () => {
  checkDigest({ digest: `sha256:${sha.toUpperCase()}` }, sha);
});
test('rejects a digest mismatch and names both hashes', () => {
  assert.throws(() => checkDigest({ digest: `sha256:${sha}` }, 'b'.repeat(64)), /mismatch.*b{64}.*a{64}/);
});
test('rejects a digest it cannot read', () => {
  assert.throws(() => checkDigest({ digest: 'md5:abc' }, sha), /can't read/);
});
test('rejects a missing digest', () => {
  assert.throws(() => checkDigest({}, sha), /no digest/);
});
test('rejects a size mismatch', () => {
  assert.throws(() => checkSize({ size: 10 }, 9), /Size mismatch/);
  assert.doesNotThrow(() => checkSize({ size: 10 }, 10));
});
test('release info carries version, date, hash, size and page', () => {
  assert.deepEqual(buildReleaseInfo(release(), sha.toUpperCase(), 10), {
    tag: 'v1.3.0', version: '1.3.0', publishedAt: '2026-12-21T19:50:18Z', sha256: sha, size: 10,
    url: 'https://github.com/thisbejann/Quickdraw/releases/tag/v1.3.0',
  });
});
test('formats size and date for people', () => {
  assert.equal(formatSize(1145856), '1.09 MB');
  assert.equal(formatSize(900), '900 B');
  assert.equal(formatDate('2026-12-21T19:50:18Z'), '21 December 2026');
});
test('version.json gives the absolute mirror URL', () => {
  assert.deepEqual(buildVersionInfo(buildReleaseInfo(release(), sha, 10)), {
    version: '1.3.0', publishedAt: '2026-12-21T19:50:18Z', sha256: sha,
    url: 'https://quickdraw-kappa.vercel.app/Quickdraw.exe',
  });
});
test('changelog lists published releases newest first, without drafts', () => {
  const list = buildChangelog([
    release({ tag_name: 'v1.0.0', published_at: '2026-12-01T00:00:00Z' }),
    release({ tag_name: 'v3.0.0', draft: true, published_at: null }),
    release({ tag_name: 'v2.0.0', published_at: '2026-12-09T00:00:00Z', prerelease: true }),
  ]);
  assert.deepEqual(list.map((r) => [r.version, r.prerelease]), [['2.0.0', true], ['1.0.0', false]]);
});
test('changelog notes drop HTML comments and tolerate an empty body', () => {
  const [first] = buildChangelog([release({ body: 'A\r\n\r\n<!-- Release notes generated\r\nusing x -->\r\n\r\n## New' })]);
  assert.equal(first.notes, 'A\n\n\n\n## New');
  assert.equal(buildChangelog([release({ body: null })])[0].notes, '');
});
