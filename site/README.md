# Quickdraw website

The landing page for Quickdraw: Vite, React, TypeScript and Tailwind v4. It builds to a static `dist/`. Needs Node 22 or later.

```sh
npm ci
npm run dev       # fetches the release once, then starts Vite
npm run build     # fetches the latest release, type-checks, builds dist/
npm run preview   # serves dist/
npm test          # node:test tests for the release logic
```

## The download mirror

`scripts/fetch-release.mjs` runs before every `npm run build`. It:

1. reads the latest published release of `thisbejann/Quickdraw` from the GitHub API (drafts and prereleases are refused);
2. downloads its `Quickdraw.exe` into `public/`, so the site serves it at `/Quickdraw.exe`;
3. computes the SHA256 and checks it, and the size, against what GitHub reports;
4. writes `src/release.json` (version, date, SHA256, size, release page) that the page shows.

Both outputs are generated and git-ignored. If anything fails (no release, no asset, no digest from GitHub, download error, digest mismatch), it prints why, deletes any half-made output and exits 1, so no page ships without a checked download. `npm run dev` reuses an existing download.

| Variable | Use |
| --- | --- |
| `GITHUB_TOKEN` | Optional. Sent as a Bearer token to avoid the 60 requests an hour limit. The build works without it. |
| `QUICKDRAW_RELEASE_API` | Optional. Replaces `https://api.github.com`, for tests and to see the failure path. |
| `QUICKDRAW_SITE_ROOT` | Optional. Where the script writes `public/` and `src/release.json`; the tests point it at a temp folder. |

The pure logic (picking the asset, checking digest and size, formatting) is in `scripts/release-lib.mjs`.

## The page

One dark screen with no scrolling. Everything that isn't the pitch opens in a panel (`src/components/Panel.tsx`).

- **The Wheel** (`Dial.tsx`) follows the app's Blades look (#50): `Blades.tsx` has its geometry and `index.css` its colours. Change them here when they change in the app. `GlassBlades.tsx` draws the glass with three.js, loaded after the page; without WebGL the SVG blades show instead.
- **The sample apps** in `src/apps.tsx` are made up. Don't use real app icons.
- **Fonts** are the app's: Archivo and Figtree, bundled under the OFL (`src/fonts/`).
- **Motion** never follows scrolling, and is off with reduced motion.

## The Wheel video

`public/media/wheel.png` is the poster. "How it works" plays `public/media/wheel.mp4`, muted and looping. With reduced motion it does not autoplay, and shows the poster until the visitor plays it.

It shows version 1.4.0. Record it again when the Wheel's look changes.

## Vercel

- Root Directory: `site/`
- Build Command: `npm run build`
- Output Directory: `dist`
- Ignored Build Step: `git diff --quiet HEAD^ HEAD ./`, so commits outside `site/` don't deploy
- Set `GITHUB_TOKEN` as an environment variable.

The project is `quickdraw`, live at https://quickdraw-kappa.vercel.app.
