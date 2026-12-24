// Pure logic for the download mirror. No network and no file access here, so it can be tested.

export const ASSET_NAME = 'Quickdraw.exe';

export class ReleaseError extends Error {}

/** Returns the Quickdraw.exe asset of a published release, or throws a ReleaseError that says what is wrong. */
export function pickAsset(release) {
  if (!release || typeof release !== 'object') {
    throw new ReleaseError('The release API returned no release.');
  }
  const tag = release.tag_name ?? 'unknown';
  if (release.draft) throw new ReleaseError(`Release ${tag} is a draft, not published.`);
  if (release.prerelease) throw new ReleaseError(`Release ${tag} is a prerelease; the site mirrors the latest full release.`);
  const asset = (release.assets ?? []).find((a) => a.name === ASSET_NAME);
  if (!asset) throw new ReleaseError(`Release ${tag} has no asset named ${ASSET_NAME}.`);
  if (!asset.browser_download_url) throw new ReleaseError(`The ${ASSET_NAME} asset of ${tag} has no download URL.`);
  return asset;
}

/** Throws unless the SHA256 we computed equals the digest GitHub reports. A missing digest fails too: the page promises a checked file. */
export function checkDigest(asset, sha256) {
  if (asset.digest == null || asset.digest === '') {
    throw new ReleaseError(`GitHub gave no digest for ${ASSET_NAME}, so the download cannot be checked.`);
  }
  const match = /^sha256:([0-9a-f]{64})$/i.exec(asset.digest);
  if (!match) throw new ReleaseError(`GitHub reported a digest we can't read: "${asset.digest}".`);
  if (match[1].toLowerCase() !== sha256.toLowerCase()) {
    throw new ReleaseError(
      `SHA256 mismatch for ${ASSET_NAME}: downloaded file is ${sha256}, GitHub says ${match[1].toLowerCase()}.`,
    );
  }
}

/** Throws unless the downloaded byte count equals the size GitHub reports. */
export function checkSize(asset, bytes) {
  if (typeof asset.size === 'number' && asset.size !== bytes) {
    throw new ReleaseError(`Size mismatch for ${ASSET_NAME}: downloaded ${bytes} bytes, GitHub says ${asset.size}.`);
  }
}

/** The data the page shows, written to src/release.json. */
export function buildReleaseInfo(release, sha256, bytes) {
  return {
    tag: release.tag_name,
    version: String(release.tag_name).replace(/^v/i, ''),
    publishedAt: release.published_at,
    sha256: sha256.toLowerCase(),
    size: bytes,
    url: release.html_url,
  };
}

/** The site's public address. version.json is read by programs, so its download URL has to be absolute. */
export const SITE_URL = 'https://quickdraw-kappa.vercel.app';

/** public/version.json: what a program needs to tell whether it is out of date and to check what it downloads. */
export function buildVersionInfo({ version, publishedAt, sha256 }) {
  return { version, publishedAt, url: `${SITE_URL}/${ASSET_NAME}`, sha256 };
}

/** src/releases.json: every published release for the changelog page, newest first. */
export function buildChangelog(releases) {
  if (!Array.isArray(releases)) throw new ReleaseError('The release API returned no list of releases.');
  return releases
    // GitHub lists drafts to a token that can write to the repository.
    .filter((r) => !r.draft)
    .map((r) => ({
      tag: r.tag_name,
      version: String(r.tag_name).replace(/^v/i, ''),
      publishedAt: r.published_at,
      prerelease: Boolean(r.prerelease),
      url: r.html_url,
      // GitHub's generated notes carry an HTML comment about their configuration.
      notes: String(r.body ?? '').replace(/<!--[\s\S]*?-->/g, '').replace(/\r\n/g, '\n').trim(),
    }))
    .sort((a, b) => Date.parse(b.publishedAt) - Date.parse(a.publishedAt));
}

export function formatSize(bytes) {
  if (bytes < 1024) return `${bytes} B`;
  if (bytes < 1000 * 1024) return `${Math.round(bytes / 1024)} KB`;
  return `${(bytes / 1024 / 1024).toFixed(2)} MB`;
}

export function formatDate(iso) {
  const d = new Date(iso);
  return d.toLocaleDateString('en-GB', { day: 'numeric', month: 'long', year: 'numeric', timeZone: 'UTC' });
}
