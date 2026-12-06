---
name: release
description: Batch the PRs merged since the last tag into one Quickdraw release. `/release status` lists them and proposes the version; `/release` also tags, waits for the draft, writes its notes and asks before publishing.
disable-model-invocation: true
---

# Release

Arguments: `$ARGUMENTS`. `status` stops after step 1.

The versioning rules are in `CLAUDE.md` under "Releases". `tools/release-status.ps1` applies them, so never work out the version by hand.

## 1. Status

```sh
git fetch --tags origin
powershell -NoProfile -ExecutionPolicy Bypass -File tools/release-status.ps1
```

It prints the last tag, each merged PR with its release label, and the proposed version.

- It exits 1 when a PR lacks exactly one of `bug`, `enhancement`, `breaking`, `internal`. Show the user those PRs with the label you would give each (from its title, diff and linked issue), and label them with `gh pr edit <n> --add-label` once the user agrees. Then rerun the script.
- "no release" means only `internal` PRs merged. Say so and stop.

Show the table and the proposed version. With `status`, stop here.

## 2. Tag

1. Ask the user to confirm the version.
2. `gh run list --branch main --workflow ci.yml --limit 1 --json headSha,conclusion`: the run must be for `origin/main`'s SHA and its conclusion `success`. Otherwise stop and say which.
3. `git tag -a vX.Y.Z origin/main -m "Quickdraw X.Y.Z"` and `git push origin vX.Y.Z`.

## 3. Notes

`release.yml` builds, smoke-tests and creates a **draft** release with notes grouped by `.github/release.yml`. Wait for that run (`gh run watch`), then read the draft with `gh release view vX.Y.Z --json body`.

Write two sections above the generated list, keeping the list as it is:

- **Highlights**: the few changes a user notices, in plain words. Read the issue each PR closes. When an issue asks for a line in the release notes (such as #9's Smart App Control warning), that line goes here, word for word where the issue gives it.
- **Upgrading**: quit Quickdraw from its tray icon, replace `Quickdraw.exe` with the new one, and start it. Pins and settings in `%LOCALAPPDATA%\Quickdraw` are kept.

When a PR in the batch changed `src/Quickdraw.Core/AppSettings.cs`, `Pin.cs` or `PinFile.cs`, check that `tests/Quickdraw.Core.Tests/Fixtures/<version>/` exists for the new format, and remind the user if it doesn't.

Save the notes with `gh release edit vX.Y.Z --notes-file <file>`, show them to the user, and ask before publishing.

## 4. Publish

On a yes: `gh release edit vX.Y.Z --draft=false --latest`. Report the release URL.
