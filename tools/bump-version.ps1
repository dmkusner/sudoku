[CmdletBinding(SupportsShouldProcess = $true)]
param(
    [Parameter(Mandatory = $true, Position = 0)]
    [ValidateSet("major", "minor", "patch", IgnoreCase = $true)]
    [string]$Component,

    [switch]$Commit,
    [switch]$Tag,
    [switch]$Push
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

function Invoke-Git {
    param(
        [Parameter(Mandatory = $true)]
        [string[]]$Arguments
    )

    $output = & git @Arguments 2>&1
    if ($LASTEXITCODE -ne 0) {
        $details = ($output | Out-String).Trim()
        throw "git $($Arguments -join ' ') failed: $details"
    }

    return ($output | Out-String).Trim()
}

$repositoryRoot = Invoke-Git @("rev-parse", "--show-toplevel")
$propsPath = Join-Path $repositoryRoot "Directory.Build.props"

if (-not (Test-Path -LiteralPath $propsPath -PathType Leaf)) {
    throw "Could not find Directory.Build.props at $propsPath"
}

if ($Push -and (-not $Commit -or -not $Tag)) {
    throw "-Push requires -Commit and -Tag."
}

$content = [System.IO.File]::ReadAllText($propsPath)
$versionMatch = [regex]::Match(
    $content,
    '(?s)<Version>(?<version>[^<]+)</Version>'
)

if (-not $versionMatch.Success) {
    throw "Could not find a <Version> property in Directory.Build.props."
}

$currentVersion = $versionMatch.Groups["version"].Value.Trim()
if ($currentVersion -notmatch '^(\d+)\.(\d+)\.(\d+)$') {
    throw "Version '$currentVersion' is not a release SemVer (major.minor.patch)."
}

$major = [int]$Matches[1]
$minor = [int]$Matches[2]
$patch = [int]$Matches[3]

switch ($Component.ToLowerInvariant()) {
    "major" {
        $major++
        $minor = 0
        $patch = 0
    }
    "minor" {
        $minor++
        $patch = 0
    }
    "patch" {
        $patch++
    }
}

$newVersion = "$major.$minor.$patch"
$assemblyVersion = "$major.$minor.$patch.0"
$tag = "v$newVersion"

if ($Tag) {
    $existingTag = & git tag --list $tag
    if ($LASTEXITCODE -ne 0) {
        throw "Could not check for tag $tag."
    }
    if ($existingTag) {
        throw "Tag $tag already exists."
    }
}

$propertyReplacements = @{
    "Version" = $newVersion
    "AssemblyVersion" = $assemblyVersion
    "FileVersion" = $assemblyVersion
    "InformationalVersion" = $newVersion
}

$updatedContent = $content
foreach ($property in $propertyReplacements.GetEnumerator()) {
    $pattern = "(?s)(<$($property.Key)>)[^<]*(</$($property.Key)>)"
    $replacement = '${1}' + $property.Value + '${2}'
    if (-not [regex]::IsMatch($updatedContent, $pattern)) {
        throw "Could not find <$($property.Key)> in Directory.Build.props."
    }

    $updatedContent = [regex]::Replace(
        $updatedContent,
        $pattern,
        $replacement
    )
}

if (-not $PSCmdlet.ShouldProcess(
    $propsPath,
    "Bump version from $currentVersion to $newVersion"
)) {
    return
}

[System.IO.File]::WriteAllText(
    $propsPath,
    $updatedContent,
    [System.Text.UTF8Encoding]::new($false)
)

Write-Host "Bumped version: $currentVersion -> $newVersion"

if ($Commit) {
    $commitMessage = @(
        "Bump version to $newVersion",
        "",
        "Co-authored-by: Copilot <223556219+Copilot@users.noreply.github.com>"
    ) -join "`n"

    Invoke-Git @("add", "--", "Directory.Build.props")
    Invoke-Git @("commit", "-m", $commitMessage, "--", "Directory.Build.props")
    Write-Host "Created commit for $tag"
}

if ($Tag) {
    Invoke-Git @("tag", "-a", $tag, "-m", "Release $tag")
    Write-Host "Created annotated tag $tag"
}

if ($Push) {
    $branch = Invoke-Git @("branch", "--show-current")
    if (-not $branch) {
        throw "Cannot push from a detached HEAD."
    }

    Invoke-Git @("push", "origin", $branch)
    Invoke-Git @("push", "origin", $tag)
    Write-Host "Pushed branch '$branch' and tag $tag"
}
