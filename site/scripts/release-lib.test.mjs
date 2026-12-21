import assert from 'node:assert/strict';
import { test } from 'node:test';
import { ReleaseError, buildReleaseInfo, checkDigest, checkSize, formatDate, formatSize, pickAsset } from './release-lib.mjs';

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
  assert.deepEqual(checkDigest({ digest: `sha256:${sha.toUpperCase()}` }, sha), { checked: true });
});
test('rejects a digest mismatch and names both hashes', () => {
  assert.throws(() => checkDigest({ digest: `sha256:${sha}` }, 'b'.repeat(64)), /mismatch.*b{64}.*a{64}/);
});
test('rejects a digest it cannot read', () => {
  assert.throws(() => checkDigest({ digest: 'md5:abc' }, sha), /can't read/);
});
test('allows a missing digest but says it was not checked', () => {
  assert.deepEqual(checkDigest({}, sha), { checked: false });
});
test('rejects a size mismatch', () => {
  assert.throws(() => checkSize({ size: 10 }, 9), /Size mismatch/);
  assert.doesNotThrow(() => checkSize({ size: 10 }, 10));
});
test('release info carries version, date, hash, size and page', () => {
  assert.deepEqual(buildReleaseInfo(release(), exe, sha.toUpperCase(), 10), {
    tag: 'v1.3.0', version: '1.3.0', publishedAt: '2026-12-21T19:50:18Z', sha256: sha, size: 10,
    url: 'https://github.com/thisbejann/Quickdraw/releases/tag/v1.3.0',
  });
});
test('formats size and date for people', () => {
  assert.equal(formatSize(1145856), '1.09 MB');
  assert.equal(formatSize(900), '900 B');
  assert.equal(formatDate('2026-12-21T19:50:18Z'), '21 December 2026');
});
