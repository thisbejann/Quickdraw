# Lists the PRs merged into origin/main since the last release tag with their release label, and proposes
# the next version by the rule under "Releases" in CLAUDE.md. Exits 1 when a PR lacks exactly one release label,
# so /release stops until it is fixed. Reads PR numbers from first-parent merge subjects, so a direct push to
# main gets no row. Windows PowerShell 5.1. Run `git fetch --tags origin` first.
$ErrorActionPreference = 'Stop'
$releaseLabels = 'breaking', 'enhancement', 'bug', 'internal'

$lastTag = git describe --tags --abbrev=0 --match 'v[0-9]*.[0-9]*.[0-9]*' --exclude '*-*' origin/main
if ($LASTEXITCODE -ne 0) { throw 'No vX.Y.Z tag reachable from origin/main.' }

# Merge commits read "Merge pull request #12 from ..."; squash merges end in "(#12)".
$subjects = git log --first-parent --format=%s "$lastTag..origin/main"
if ($LASTEXITCODE -ne 0) { throw "git log exited $LASTEXITCODE" }
$numbers = @($subjects | ForEach-Object {
    if ($_ -match '^Merge pull request #(\d+)' -or $_ -match '\(#(\d+)\)$') { [int]$Matches[1] }
})

$rows = @(foreach ($n in $numbers) {
    $json = gh pr view $n --json title,labels
    if ($LASTEXITCODE -ne 0) { throw "gh pr view $n exited $LASTEXITCODE" }
    $pr = $json | ConvertFrom-Json
    $found = @($pr.labels | ForEach-Object { $_.name } | Where-Object { $releaseLabels -contains $_ })
    [pscustomobject]@{ PR = "#$n"; Label = ($found -join ','); Title = $pr.title }
})

Write-Host "Last release: $lastTag"
if ($rows.Count -eq 0) { Write-Host 'No PRs merged since then.'; exit 0 }
Write-Host ($rows | Format-Table -AutoSize -Wrap | Out-String -Width 200).Trim()

$unlabelled = @($rows | Where-Object { $releaseLabels -notcontains $_.Label })
if ($unlabelled.Count -gt 0) {
    Write-Host "Needs exactly one of $($releaseLabels -join ', '): $(($unlabelled | ForEach-Object { $_.PR }) -join ', ')"
    exit 1
}

$labels = @($rows | ForEach-Object { $_.Label })
$last = [version]$lastTag.TrimStart('v')
$next = if ($labels -contains 'breaking') { "$($last.Major + 1).0.0" }
        elseif ($labels -contains 'enhancement') { "$($last.Major).$($last.Minor + 1).0" }
        elseif ($labels -contains 'bug') { "$($last.Major).$($last.Minor).$($last.Build + 1)" }
if ($next) { Write-Host "Proposed: v$next" } else { Write-Host 'Proposed: no release (internal changes only)' }
