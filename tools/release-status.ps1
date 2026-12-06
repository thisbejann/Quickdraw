# Lists the PRs merged since the last release tag with their release label, and proposes the next version.
# The version rule lives here and nowhere else: any breaking -> major, any enhancement -> minor, any bug -> patch,
# internal alone -> no release. Exits 1 when a PR lacks exactly one release label, so /release stops until it is fixed.
# Windows PowerShell 5.1. Run `git fetch --tags origin` first.
param([string]$Ref = 'origin/main')

$ErrorActionPreference = 'Stop'
$releaseLabels = 'breaking', 'enhancement', 'bug', 'internal'

$lastTag = git describe --tags --abbrev=0 --match 'v[0-9]*.[0-9]*.[0-9]*' $Ref
if ($LASTEXITCODE -ne 0) { throw "No vX.Y.Z tag reachable from $Ref." }

# Merge commits read "Merge pull request #12 from ..."; squash merges end in "(#12)".
$numbers = @(git log --first-parent --format=%s "$lastTag..$Ref" | ForEach-Object {
    if ($_ -match '^Merge pull request #(\d+)' -or $_ -match '\(#(\d+)\)$') { [int]$Matches[1] }
})

$rows = @(foreach ($n in $numbers) {
    $pr = gh pr view $n --json number,title,labels | ConvertFrom-Json
    $found = @($pr.labels | ForEach-Object { $_.name } | Where-Object { $releaseLabels -contains $_ })
    [pscustomobject]@{ PR = "#$n"; Label = ($found -join ','); Title = $pr.title }
})

Write-Host "Last release: $lastTag"
if ($rows.Count -eq 0) { Write-Host 'No PRs merged since then.'; exit 0 }
Write-Host ($rows | Format-Table -AutoSize -Wrap | Out-String -Width 200).Trim()

$bad = @($rows | Where-Object { $releaseLabels -notcontains $_.Label })
if ($bad.Count -gt 0) {
    Write-Host "Needs exactly one of $($releaseLabels -join ', '): $(($bad | ForEach-Object { $_.PR }) -join ', ')"
    exit 1
}

$labels = @($rows | ForEach-Object { $_.Label })
$v = [version]$lastTag.TrimStart('v')
$next = if ($labels -contains 'breaking') { "$($v.Major + 1).0.0" }
        elseif ($labels -contains 'enhancement') { "$($v.Major).$($v.Minor + 1).0" }
        elseif ($labels -contains 'bug') { "$($v.Major).$($v.Minor).$($v.Build + 1)" }
if ($next) { Write-Host "Proposed: v$next" } else { Write-Host 'Proposed: no release (internal changes only)' }
