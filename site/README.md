# Quickdraw website

The website of Quickdraw, a landing page, a help page and a changelog: Vite, React, TypeScript and Tailwind v4. It builds to a static `dist/`. Needs Node 22 or later.

```sh
npm ci
npm run dev       # fetches the release once, then starts Vite
npm run build     # fetches the latest release, type-checks, builds dist/
npm run preview   # serves dist/
npm test          # node:test tests for the release logic
```

## The download mirror and the release data

`scripts/fetch-release.mjs` runs before every `npm run build`. It:

1. reads the latest published release of `thisbejann/Quickdraw` from the GitHub API (drafts and prereleases are refused), and the list of all releases;
2. downloads its `Quickdraw.exe` into `public/`, so the site serves it at `/Quickdraw.exe`;
3. computes the SHA256 and checks it, and the size, against what GitHub reports;
4. writes `src/release.json` (version, date, SHA256, size, release page) that the landing page shows;
5. writes `src/releases.json` (every published release with its notes, newest first) for `/changelog`;
6. writes `public/version.json`, served at `/version.json` for programs:

   ```json
   { "version": "1.4.0", "publishedAt": "…", "url": "https://quickdraw-kappa.vercel.app/Quickdraw.exe", "sha256": "…" }
   ```

   The host in `url` is `SITE_URL` in `scripts/release-lib.mjs`; change it there if the site moves.

The outputs are generated and git-ignored. If anything fails (no release, no asset, no digest from GitHub, download error, digest mismatch), it prints why, deletes any half-made output and exits 1, so no page ships without a checked download. `npm run dev` reuses an existing download.

| Variable | Use |
| --- | --- |
| `GITHUB_TOKEN` | Optional. Sent as a Bearer token to avoid the 60 requests an hour limit. The build works without it. |
| `QUICKDRAW_RELEASE_API` | Optional. Replaces `https://api.github.com`, for tests and to see the failure path. |
| `QUICKDRAW_SITE_ROOT` | Optional. Where the script writes `public/` and `src/release.json`; the tests point it at a temp folder. |

The pure logic (picking the asset, checking digest and size, formatting) is in `scripts/release-lib.mjs`.

## Pages

[`README.md`](../README.md) at the repository root is the source of truth for the facts on every page. When behaviour changes, update it first, then the pages that repeat it.

| Address | File | What it holds |
| --- | --- | --- |
| `/` | `index.html` | The landing page |
| `/help` | `help.html` | Install, update, uninstall, controls and known limits, as sections with anchors (`#install`, `#update`, `#uninstall`, `#controls`, `#limits`) |
| `/changelog` | `changelog.html` | The release notes |

Each page is an HTML file beside `package.json` with its own entry in `src/`, listed in `vite.config.ts`. `vercel.json` has `cleanUrls`, so `changelog.html` is served at `/changelog`. To add a page that is read rather than played with, render a `Page` (`src/components/Page.tsx`: bar, title, scrolling column, same sky) with `render` from `src/render.tsx`, which also scrolls to the address's `#anchor`.

The controls list (`KeyList` in `Keys.tsx`) is shown both on `/help` and in the landing page's Keys panel.

The changelog renders GitHub's Markdown with `react-markdown` (`Notes.tsx`), which drops raw HTML and script links.

## The landing page

One dark screen. It scrolls only on the smallest phones, where the words and the Wheel's top don't both fit. Everything that isn't the pitch opens in a panel (`src/components/Panel.tsx`).

The Wheel rises from the bottom edge, and the same part of it (`--peek` in `index.css`) shows at every size: the top five blades and the selected app's name. It fills the room under the words.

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
- Ignored Build Step: `ignoreCommand` in `vercel.json` (it wins over the dashboard). Every production build runs, so a Deploy Hook on a commit outside `site/` isn't skipped. Previews are skipped when `site/` didn't change.
- Set `GITHUB_TOKEN` as an environment variable.

The project is `quickdraw`, live at https://quickdraw-kappa.vercel.app.

## Redeploy on release

Publishing a release runs `.github/workflows/redeploy-site.yml`, which calls a Vercel Deploy Hook. Setup, once:

1. Vercel, project `quickdraw`, Settings → Git → Deploy Hooks: create a hook for branch `main`.
2. Store its URL as the repository secret `VERCEL_DEPLOY_HOOK_URL` (GitHub Settings → Secrets and variables → Actions, or `gh secret set VERCEL_DEPLOY_HOOK_URL`, which asks for the value). Anyone who has the URL can trigger deploys.
3. Check it with Actions → redeploy site → Run workflow.
