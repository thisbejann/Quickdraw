# CLAUDE.md

Quickdraw replaces Alt+Tab on Windows with a radial "weapon wheel" window switcher.

## Build (.NET)

- `dotnet build -c Release` and `dotnet test -c Release` pass with zero warnings. `Directory.Build.props` treats warnings as errors and enforces `.editorconfig` style in the build, so fix the cause rather than suppressing it.
- Suppress an analyzer rule only in `.editorconfig`, with a one-line comment that says why. Scope it to a folder glob when it applies to one area only. A diagnostic with no source location (such as WFO0003) ignores `.editorconfig`, so it goes in that project's `.globalconfig` instead.
- The SDK is pinned in `global.json`; CI (`.github/workflows/ci.yml`) reads the same file.
- `src/Quickdraw.App` targets `net48`, which is part of Windows, so the `.exe` carries no .NET (ADR 0002). `src/Quickdraw.Core` targets plain `netstandard2.0`: no WPF, WinForms or Win32 there, so the Wheel's logic stays testable. `tests/Quickdraw.Core.Tests` references only the core.

## Pull requests

- Each new function, integration, redirection, or bugfix that is meant to ship gets its own branch off `main` and its own PR. Open it without being asked.
- Do not open a PR for throwaway prototypes or requested artifacts (research notes, mockups, HTML previews, screenshots, one-off scripts). Put prototypes on a `prototype/<name>` branch, commit locally, and tell the user the branch name. Leave artifacts uncommitted unless the user asks for them in the repo.
- Changes to agent preferences (memory, reply style) go in memory, not a PR.
- Never mix unrelated commits in one PR. Check the branch before committing.
- After opening a PR, watch it until every check is green.
- A PR that changes anything visible (the wheel overlay, tray icon, menus) shows it in its description: screenshots or GIFs of the real app, with before/after when it changes existing UI. The user reviews from the PR without checking out the branch.
  - Capture them from the real app running on the desktop.
  - The repo is public, so crop each image to Quickdraw's own UI. Leave out other windows, chat or agent transcripts, browser tabs, other tray icons, names, file paths and window titles that aren't test windows. Check every frame of a GIF.
  - Commit the images to `pr-<number>/` on the orphan `pr-screenshots` branch (never to the feature branch).
  - Embed them with `https://github.com/thisbejann/Quickdraw/blob/pr-screenshots/pr-<number>/<file>?raw=true`.

## Releases

- Every PR has exactly one release label: `breaking` (an upgrade loses or changes something users rely on), `enhancement` (new or changed behaviour users see, README included), `bug` (a fix), or `internal` (CI, tests, repo and agent config). `internal` PRs stay out of the notes.
- `/release` batches the PRs merged since the last tag. Any `breaking` makes the next version major, any `enhancement` minor, only `bug` a patch, and `internal` alone no release. `tools/release-status.ps1` applies this rule.
- A `vX.Y.Z` tag makes `release.yml` create a **draft** with notes grouped by `.github/release.yml`. "Latest" changes only when the draft is published by hand.

## Rules and what enforces them

| Rule | Enforced by |
| --- | --- |
| No PRs from `proto/*` or `prototype/*` branches | `.claude/hooks/block-prototype-pr.mjs` (PreToolUse hook on `gh pr create`) |
| Shipping work never lands on `main` | `.claude/hooks/block-main-edits.mjs` (PreToolUse hook: Edit/Write to tracked files and `src/`, `tests/`, `tools/`, `.claude/`; `git commit` from the shell) |
| One worktree per ticket, two tickets at most | `/ticket` pre-flight (`.claude/skills/ticket`) |
| PRs are watched until checks are green | This file and `/ticket` |
| Every PR has exactly one release label | `/ticket` step 5; `tools/release-status.ps1` stops `/release` on a PR without one |
| A tag makes a draft release; "Latest" changes only when a person publishes it | `release.yml` (`--draft`) |
| Prototypes go on `prototype/<name>` branches | This file only (judgment call) |
| No PRs for artifacts or preference changes | This file only (judgment call) |
| One concern per PR | This file only (judgment call) |
| UI PRs show real-app screenshots | This file only (judgment call) |
| A settings or pins format change adds `Fixtures/<version>/` and never edits an old one | This file only (judgment call) |
| The published `.exe` is smoke-tested on every PR | `ci.yml` `smoke` job (`tools/smoke.ps1`) |
| Behaviour that can regress lives in Core with a test | This file only (judgment call) |

## Agent skills

### Issue tracker

Issues live in GitHub Issues for `thisbejann/Quickdraw`, managed with the `gh` CLI. See `docs/agents/issue-tracker.md`.

### Triage labels

The five default triage labels: `needs-triage`, `needs-info`, `ready-for-agent`, `ready-for-human`, `wontfix`. See `docs/agents/triage-labels.md`.

### Domain docs

Single-context: one `GLOSSARY.md` and `docs/adr/` at the repo root, created as needed. See `docs/agents/domain.md`.
