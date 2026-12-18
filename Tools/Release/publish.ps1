#Requires -Version 5.1
<#
.SYNOPSIS
One-click release builder for GeoMod / RaidenMod / HutaoMod / GenshinUpdater.

.DESCRIPTION
Builds (optional), validates versions, packages assets (schema_version 2
file-level assets by default, or schema_version 1 top-level "<ModId>/" ZIPs),
computes SHA-256/size, generates manifest.json, and publishes the release +
assets to GitHub Release via gh CLI.

.EXAMPLE
./Tools/Release/publish.ps1 -Channel beta
.EXAMPLE
./Tools/Release/publish.ps1 -Tag beta-20261218-01 -DryRun
.EXAMPLE
./Tools/Release/publish.ps1 -SkipBuild -SkipChecks -StagingRoot D:\stage -DryRun
#>
[CmdletBinding()]
param(
  [string]$Channel = 'beta',
  [string]$Tag = '',
  [string]$Repo = 'Xdadaxqf/STS2-Genshin-Mods',
  [string]$PublicBaseUrl = 'https://sts2.zcsb.ltd',
  [ValidateSet('1', '2')]
  [string]$SchemaVersion = '2',
  [string]$OutputDir = '',
  [string]$GameDir = 'E:\Steam\steamapps\common\Slay the Spire 2',
  [string]$RitsuDir = 'E:\Steam\steamapps\workshop\content\2868840\3747602295',
  [string[]]$Mods,
  [string]$UpdaterDir = '',
  [string]$StagingRoot = '',
  [switch]$SkipBuild,
  [switch]$SkipChecks,
  [switch]$ExtractAudio,
  [Alias('SkipUpload')]
  [switch]$DryRun,
  [switch]$Prerelease,
  [switch]$Stable,
  [string]$ReleaseTitle = '',
  [string]$NotesFile = '',
  [string]$Notes = '',
  [string]$TargetCommitish = '',
  [string]$SyncUrl = '',
  [string]$AdminToken = ''
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

$RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path

function Resolve-FullPath {
  param([string]$Path, [string]$BaseDir)
  if ([string]::IsNullOrWhiteSpace($Path)) { throw 'Path must not be empty' }
  if ([System.IO.Path]::IsPathRooted($Path)) { return [System.IO.Path]::GetFullPath($Path) }
  return [System.IO.Path]::GetFullPath((Join-Path $BaseDir $Path))
}

function Get-Sha256Hex {
  param([string]$Path)
  $sha = [System.Security.Cryptography.SHA256]::Create()
  $stream = [System.IO.File]::OpenRead($Path)
  try {
    $bytes = $sha.ComputeHash($stream)
    return ([BitConverter]::ToString($bytes) -replace '-', '').ToLowerInvariant()
  } finally {
    $stream.Dispose()
    $sha.Dispose()
  }
}

function Compare-SemVer {
  param([string]$Left, [string]$Right)
  $leftParts = $Left.Split('.')
  $rightParts = $Right.Split('.')
  $count = [Math]::Max($leftParts.Count, $rightParts.Count)
  for ($i = 0; $i -lt $count; $i++) {
    $lv = 0
    $rv = 0
    if ($i -lt $leftParts.Count -and $leftParts[$i] -match '^\d+$') { $lv = [int]$leftParts[$i] }
    if ($i -lt $rightParts.Count -and $rightParts[$i] -match '^\d+$') { $rv = [int]$rightParts[$i] }
    if ($lv -lt $rv) { return -1 }
    if ($lv -gt $rv) { return 1 }
  }
  return 0
}

function Get-ModProjectDir {
  param([string]$ModId)
  switch ($ModId) {
    'GeoMod' { return (Join-Path $RepoRoot 'Projects\GeoMod') }
    'RaidenMod' { return (Join-Path $RepoRoot 'Projects\RaidenMod') }
    'HutaoMod' { return (Join-Path $RepoRoot 'Projects\HutaoMod') }
    'GenshinUpdater' { return $script:UpdaterProjectDir }
    default { throw "Unsupported mod: $ModId" }
  }
}

function Get-ModFileNames {
  param([string]$ModId)
  switch ($ModId) {
    'GeoMod' { return @('GeoMod.dll', 'GeoMod.json', 'GeoMod.pck', 'effects.json') }
    'RaidenMod' { return @('RaidenMod.dll', 'RaidenMod.json', 'RaidenMod.pck') }
    'HutaoMod' { return @('HutaoMod.dll', 'HutaoMod.json', 'HutaoMod.pck') }
    'GenshinUpdater' { return @('GenshinUpdater.dll', 'GenshinUpdater.json', 'updater.json') }
    default { throw "Unsupported mod: $ModId" }
  }
}

function Get-PreserveFiles {
  param([string]$ModId)
  switch ($ModId) {
    'GeoMod' { return @('effects.json', '.geo-managed') }
    'RaidenMod' { return @() }
    'HutaoMod' { return @() }
    'GenshinUpdater' { return @('updater.json') }
    default { throw "Unsupported mod: $ModId" }
  }
}

function Test-PreserveIfExists {
  param([string]$FileName)
  return (@('effects.json', '.geo-managed', 'updater.json') -contains $FileName)
}

function Read-ModJsonFile {
  param([string]$JsonPath)
  if (-not (Test-Path -LiteralPath $JsonPath -PathType Leaf)) {
    throw "Missing mod manifest: $JsonPath"
  }
  $raw = [System.IO.File]::ReadAllText($JsonPath, [System.Text.Encoding]::UTF8)
  try {
    return ($raw | ConvertFrom-Json)
  } catch {
    throw "Invalid JSON in ${JsonPath}: $($_.Exception.Message)"
  }
}

function Read-ModMetadata {
  param([string]$ModId, [string]$ProjectDir)
  $jsonPath = Join-Path $ProjectDir ("{0}.json" -f $ModId)
  $json = Read-ModJsonFile -JsonPath $jsonPath
  $version = ''
  if ($null -ne $json.version) { $version = [string]$json.version }
  if ([string]::IsNullOrWhiteSpace($version)) {
    throw "Missing version in $jsonPath"
  }
  if ($version -notmatch '^[A-Za-z0-9][A-Za-z0-9._-]*$') {
    throw "Invalid version '$version' in $jsonPath"
  }
  $name = ''
  if ($null -ne $json.name) { $name = [string]$json.name }
  if ([string]::IsNullOrWhiteSpace($name)) { $name = $ModId }

  $csprojPath = Join-Path $ProjectDir ("{0}.csproj" -f $ModId)
  if (Test-Path -LiteralPath $csprojPath -PathType Leaf) {
    $xml = [System.IO.File]::ReadAllText($csprojPath, [System.Text.Encoding]::UTF8)
    $match = [regex]::Match($xml, '<Version>\s*([^<]+?)\s*</Version>')
    if (-not $match.Success) {
      throw "Missing <Version> in $csprojPath"
    }
    $csprojVersion = $match.Groups[1].Value
    if ($csprojVersion -ne $version) {
      throw "Version mismatch for ${ModId}: $ModId.csproj=$csprojVersion, $ModId.json=$version"
    }
  } elseif ($ModId -eq 'GeoMod' -or $ModId -eq 'RaidenMod' -or $ModId -eq 'HutaoMod') {
    throw "Missing project file: $csprojPath"
  }

  $minGame = ''
  if ($null -ne $json.min_game_version) { $minGame = [string]$json.min_game_version }
  return [pscustomobject]@{
    Id = $ModId
    Name = $name
    Version = $version
    MinGameVersion = $minGame
    ProjectDir = $ProjectDir
  }
}

function Invoke-GeoBuild {
  Write-Host '[publish] Building GeoMod (release, GeoTest=False)...'
  $buildArgs = @('-GameDir', $GameDir)
  if (-not $ExtractAudio) { $buildArgs += '-SkipAudio' }
  if (-not [string]::IsNullOrWhiteSpace($RitsuDir)) { $buildArgs += @('-RitsuDir', $RitsuDir) }
  & (Join-Path $RepoRoot 'build.ps1') @buildArgs
  if ($LASTEXITCODE -ne 0) { throw "GeoMod build failed (exit $LASTEXITCODE)" }
}

function Invoke-RaidenBuild {
  Write-Host '[publish] Building RaidenMod...'
  $buildScript = Join-Path $RepoRoot 'Projects\RaidenMod\build.ps1'
  if (-not (Test-Path -LiteralPath $buildScript -PathType Leaf)) {
    throw "Missing RaidenMod build script: $buildScript"
  }
  & $buildScript
  if ($LASTEXITCODE -ne 0) { throw "RaidenMod build failed (exit $LASTEXITCODE)" }
}

function Invoke-HutaoBuild {
  Write-Host '[publish] Building HutaoMod...'
  $buildScript = Join-Path $RepoRoot 'Projects\HutaoMod\build.ps1'
  if (-not (Test-Path -LiteralPath $buildScript -PathType Leaf)) {
    throw "Missing HutaoMod build script: $buildScript"
  }
  & $buildScript
  if ($LASTEXITCODE -ne 0) { throw "HutaoMod build failed (exit $LASTEXITCODE)" }
}

function Invoke-UpdaterBuild {
  param([string]$ProjectDir)
  $buildScript = Join-Path $ProjectDir 'build.ps1'
  if (Test-Path -LiteralPath $buildScript -PathType Leaf) {
    Write-Host '[publish] Building GenshinUpdater via project build.ps1...'
    & $buildScript
    if ($LASTEXITCODE -ne 0) { throw "GenshinUpdater build failed (exit $LASTEXITCODE)" }
    return
  }
  $dotnet = 'dotnet'
  $localDotnet = Join-Path $RepoRoot 'Tools\dotnet\dotnet.exe'
  if (Test-Path -LiteralPath $localDotnet -PathType Leaf) {
    $env:DOTNET_ROOT = (Join-Path $RepoRoot 'Tools\dotnet')
    $env:Path = "$env:DOTNET_ROOT;$env:Path"
    $dotnet = $localDotnet
  }
  if ($dotnet -eq 'dotnet' -and -not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw 'dotnet not found. Install .NET 9 SDK or place it under Tools/dotnet.'
  }
  Write-Host '[publish] Building GenshinUpdater via dotnet build...'
  Push-Location $ProjectDir
  try {
    & $dotnet build -c Release -v:q
    if ($LASTEXITCODE -ne 0) { throw "GenshinUpdater build failed (exit $LASTEXITCODE)" }
  } finally {
    Pop-Location
  }
}

function Invoke-ContentChecks {
  $node = Get-Command node -ErrorAction SilentlyContinue
  if (-not $node) {
    throw 'node not found on PATH; required for content checks (or pass -SkipChecks)'
  }
  if ($Mods -contains 'GeoMod') {
    Write-Host '[publish] Running GeoMod checks...'
    Push-Location (Join-Path $RepoRoot 'Projects\GeoMod')
    try {
      & node '../../Tests/check.cjs'
      if ($LASTEXITCODE -ne 0) { throw 'GeoMod checks failed' }
    } finally {
      Pop-Location
    }
  }
  if ($Mods -contains 'RaidenMod') {
    Write-Host '[publish] Running RaidenMod checks...'
    Push-Location (Join-Path $RepoRoot 'Projects\RaidenMod')
    try {
      & node check.cjs
      if ($LASTEXITCODE -ne 0) { throw 'RaidenMod checks failed' }
    } finally {
      Pop-Location
    }
  }
  if ($Mods -contains 'HutaoMod') {
    Write-Host '[publish] Running HutaoMod checks...'
    Push-Location (Join-Path $RepoRoot 'Projects\HutaoMod')
    try {
      & node audit.cjs
      if ($LASTEXITCODE -ne 0) { throw 'HutaoMod checks failed' }
    } finally {
      Pop-Location
    }
  }
}

function Resolve-ArtifactFiles {
  param([string]$ModId, [string]$ProjectDir, [string[]]$Names)
  $map = @{}
  if (-not [string]::IsNullOrWhiteSpace($StagingRoot)) {
    $baseDir = Join-Path $StagingRoot $ModId
    if (-not (Test-Path -LiteralPath $baseDir -PathType Container)) {
      throw "Staging directory not found: $baseDir"
    }
    foreach ($name in $Names) {
      $path = Join-Path $baseDir $name
      if (-not (Test-Path -LiteralPath $path -PathType Leaf)) {
        throw "Missing $ModId artifact: $path"
      }
      $map[$name] = $path
    }
    return $map
  }

  $candidates = @()
  switch ($ModId) {
    'GeoMod' {
      $candidates = @(
        (Join-Path $RepoRoot 'Output\GeoMod'),
        (Join-Path $RepoRoot 'Projects\GeoMod\dist\GeoMod')
      )
    }
    'RaidenMod' {
      $candidates = @(
        (Join-Path $RepoRoot 'Projects\RaidenMod\dist\RaidenMod'),
        (Join-Path $RepoRoot 'Output\RaidenMod')
      )
    }
    'HutaoMod' {
      $candidates = @(
        (Join-Path $ProjectDir 'dist\HutaoMod'),
        (Join-Path $RepoRoot 'Output\HutaoMod'),
        (Join-Path $ProjectDir 'bin\Release\net9.0'),
        $ProjectDir
      )
    }
    'GenshinUpdater' {
      $candidates = @(
        (Join-Path $ProjectDir 'dist\GenshinUpdater'),
        (Join-Path $RepoRoot 'Output\GenshinUpdater'),
        (Join-Path $ProjectDir 'bin\Release\net9.0'),
        $ProjectDir
      )
    }
    default { throw "Unsupported mod: $ModId" }
  }
  foreach ($name in $Names) {
    $found = $null
    foreach ($dir in $candidates) {
      $path = Join-Path $dir $name
      if (Test-Path -LiteralPath $path -PathType Leaf) { $found = $path; break }
    }
    if ($null -eq $found) {
      throw "Missing $ModId artifact '$name'. Searched: $($candidates -join ', '). Run a build or pass -StagingRoot."
    }
    $map[$name] = $found
  }
  return $map
}

function Test-StagedModJson {
  param([string]$ModId, [string]$JsonPath, [string]$ExpectedVersion)
  $obj = Read-ModJsonFile -JsonPath $JsonPath
  $actualVersion = ''
  if ($null -ne $obj.version) { $actualVersion = [string]$obj.version }
  if ($actualVersion -ne $ExpectedVersion) {
    throw "Staged $ModId.json version '$actualVersion' does not match source version '$ExpectedVersion'. Rebuild first."
  }
  if ($null -ne $obj.id -and [string]$obj.id -ne $ModId) {
    throw "Staged $JsonPath id '$($obj.id)' does not match '$ModId'."
  }
}

function New-ModZip {
  param([string]$ZipPath, [string]$ModId, [string[]]$FileNames, [hashtable]$FileMap)
  if (Test-Path -LiteralPath $ZipPath) { Remove-Item -LiteralPath $ZipPath -Force }
  $archive = [System.IO.Compression.ZipFile]::Open(
    $ZipPath,
    [System.IO.Compression.ZipArchiveMode]::Create
  )
  try {
    foreach ($name in $FileNames) {
      $entryName = "{0}/{1}" -f $ModId, $name
      [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
        $archive,
        $FileMap[$name],
        $entryName,
        [System.IO.Compression.CompressionLevel]::Optimal
      ) | Out-Null
    }
  } finally {
    $archive.Dispose()
  }
}

function Test-ModZip {
  param([string]$ZipPath, [string]$ModId, [string[]]$FileNames)
  $archive = [System.IO.Compression.ZipFile]::OpenRead($ZipPath)
  try {
    $actual = @($archive.Entries | ForEach-Object { $_.FullName -replace '\\', '/' } | Sort-Object)
    $expected = @($FileNames | ForEach-Object { "{0}/{1}" -f $ModId, $_ } | Sort-Object)
    if (($actual -join '|') -ne ($expected -join '|')) {
      throw "ZIP layout validation failed for ${ZipPath}: expected [$($expected -join ', ')], got [$($actual -join ', ')]"
    }
  } finally {
    $archive.Dispose()
  }
}

# ---------------------------------------------------------------------------
# 1. Validate parameters
# ---------------------------------------------------------------------------
if ($Channel -notmatch '^[A-Za-z0-9][A-Za-z0-9._-]*$') {
  throw "Invalid -Channel '$Channel'. Use letters, digits, dot, dash or underscore."
}
if ($Repo -notmatch '^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$') {
  throw "Invalid -Repo '$Repo'. Use owner/repo."
}
try {
  $uri = [System.Uri]$PublicBaseUrl
  if ($uri.Scheme -ne 'http' -and $uri.Scheme -ne 'https') { throw 'scheme' }
} catch {
  throw "Invalid -PublicBaseUrl '$PublicBaseUrl'. Use http(s) URL."
}
$PublicBaseUrl = $PublicBaseUrl.TrimEnd('/')

if ($Prerelease -and $Stable) { throw 'Cannot use -Prerelease and -Stable together.' }
$isPrerelease = ($Channel -eq 'beta')
if ($Stable) { $isPrerelease = $false }
elseif ($PSBoundParameters.ContainsKey('Prerelease')) { $isPrerelease = [bool]$Prerelease }

$UpdaterProjectDir = (Join-Path $RepoRoot 'Projects\GenshinUpdater')
if (-not [string]::IsNullOrWhiteSpace($UpdaterDir)) {
  $UpdaterProjectDir = Resolve-FullPath $UpdaterDir $RepoRoot
}

$supportedMods = @('GenshinUpdater', 'GeoMod', 'RaidenMod', 'HutaoMod')
if (-not $PSBoundParameters.ContainsKey('Mods')) {
  $Mods = @('GeoMod', 'RaidenMod', 'HutaoMod')
  if (Test-Path -LiteralPath $UpdaterProjectDir -PathType Container) {
    $Mods = @('GenshinUpdater', 'GeoMod', 'RaidenMod', 'HutaoMod')
  }
} else {
  $Mods = @(
    @($Mods) | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim() } | Where-Object { $_ -ne '' }
  )
  if ($Mods.Count -eq 0) { throw '-Mods must not be empty.' }
}
foreach ($modId in $Mods) {
  if ($supportedMods -notcontains $modId) {
    throw "Unsupported mod '$modId'. Supported: $($supportedMods -join ', ')"
  }
}
if (@($Mods | Select-Object -Unique).Count -ne $Mods.Count) {
  throw '-Mods contains duplicates.'
}

$useStagingRoot = -not [string]::IsNullOrWhiteSpace($StagingRoot)
if ($useStagingRoot) {
  $StagingRoot = Resolve-FullPath $StagingRoot $RepoRoot
  if (-not (Test-Path -LiteralPath $StagingRoot -PathType Container)) {
    throw "Staging root not found: $StagingRoot"
  }
  if (-not $SkipBuild) {
    Write-Host '[publish] -StagingRoot specified; skipping builds.'
    $SkipBuild = $true
  }
}

if ([string]::IsNullOrWhiteSpace($OutputDir)) {
  $releaseParent = Join-Path $RepoRoot 'Output\release'
} else {
  $releaseParent = Resolve-FullPath $OutputDir $RepoRoot
}

# ---------------------------------------------------------------------------
# 2. Resolve release tag and output directory
# ---------------------------------------------------------------------------
if ([string]::IsNullOrWhiteSpace($Tag)) {
  $datePart = Get-Date -Format 'yyyyMMdd'
  $prefix = "{0}-{1}-" -f $Channel, $datePart
  $maxSeq = 0
  if (Test-Path -LiteralPath $releaseParent -PathType Container) {
    foreach ($dir in @(Get-ChildItem -LiteralPath $releaseParent -Directory -ErrorAction SilentlyContinue)) {
      if ($dir.Name.StartsWith($prefix)) {
        $suffix = $dir.Name.Substring($prefix.Length)
        $n = 0
        if ([int]::TryParse($suffix, [ref]$n) -and $n -gt $maxSeq) { $maxSeq = $n }
      }
    }
  }
  if (Get-Command git -ErrorAction SilentlyContinue) {
    $gitTags = @(& git -C $RepoRoot tag --list "$prefix*" 2>$null)
    foreach ($gitTag in $gitTags) {
      if ([string]::IsNullOrWhiteSpace($gitTag)) { continue }
      $name = $gitTag.Trim()
      if ($name.StartsWith($prefix)) {
        $suffix = $name.Substring($prefix.Length)
        $n = 0
        if ([int]::TryParse($suffix, [ref]$n) -and $n -gt $maxSeq) { $maxSeq = $n }
      }
    }
  }
  $Tag = "{0}{1:00}" -f $prefix, ($maxSeq + 1)
}
if ($Tag -notmatch '^[A-Za-z0-9][A-Za-z0-9._-]*$') {
  throw "Invalid -Tag '$Tag'. Use letters, digits, dot, dash or underscore."
}

$releaseDir = Join-Path $releaseParent $Tag
if (Test-Path -LiteralPath $releaseDir) {
  Remove-Item -LiteralPath $releaseDir -Recurse -Force
}
$assetsDir = Join-Path $releaseDir 'assets'
New-Item -ItemType Directory -Force $assetsDir | Out-Null

# ---------------------------------------------------------------------------
# 3. Read metadata, optionally build and check
# ---------------------------------------------------------------------------
$modInfos = @()
$minGameVersion = ''
foreach ($modId in $Mods) {
  $projectDir = Get-ModProjectDir -ModId $modId
  if (-not (Test-Path -LiteralPath $projectDir -PathType Container)) {
    throw "Project directory not found for ${modId}: $projectDir"
  }
  $meta = Read-ModMetadata -ModId $modId -ProjectDir $projectDir
  $modInfos += $meta
  if (-not [string]::IsNullOrWhiteSpace($meta.MinGameVersion)) {
    if ([string]::IsNullOrWhiteSpace($minGameVersion) -or (Compare-SemVer $meta.MinGameVersion $minGameVersion) -gt 0) {
      $minGameVersion = $meta.MinGameVersion
    }
  }
}
if ([string]::IsNullOrWhiteSpace($minGameVersion)) { $minGameVersion = '0.115.0' }

if (-not $SkipBuild) {
  foreach ($modId in $Mods) {
    switch ($modId) {
      'GeoMod' { Invoke-GeoBuild }
      'RaidenMod' { Invoke-RaidenBuild }
      'HutaoMod' { Invoke-HutaoBuild }
      'GenshinUpdater' { Invoke-UpdaterBuild -ProjectDir $UpdaterProjectDir }
    }
  }
} else {
  Write-Host '[publish] Skipping builds (-SkipBuild).'
}

if (-not $SkipChecks) {
  Invoke-ContentChecks
} else {
  Write-Host '[publish] Skipping content checks (-SkipChecks).'
}

# ---------------------------------------------------------------------------
# 4. Package assets, compute hashes and generate manifest.json
# ---------------------------------------------------------------------------
$SchemaVersionInt = [int]$SchemaVersion
$manifestMods = New-Object System.Collections.ArrayList
$uploadAssets = New-Object System.Collections.ArrayList

foreach ($meta in $modInfos) {
  $modId = $meta.Id
  $projectDir = $meta.ProjectDir
  $fileNames = @(Get-ModFileNames -ModId $modId)
  $files = Resolve-ArtifactFiles -ModId $modId -ProjectDir $projectDir -Names $fileNames
  Test-StagedModJson -ModId $modId -JsonPath $files["$ModId.json"] -ExpectedVersion $meta.Version

  if ($SchemaVersionInt -eq 2) {
    $fileEntries = New-Object System.Collections.ArrayList
    foreach ($name in $fileNames) {
      $sourcePath = $files[$name]
      $assetName = "{0}__{1}" -f $modId, $name
      $destPath = Join-Path $assetsDir $assetName
      Copy-Item -LiteralPath $sourcePath -Destination $destPath -Force

      $size = (Get-Item -LiteralPath $destPath).Length
      $hash = Get-Sha256Hex -Path $destPath
      $preserveIfExists = [bool](Test-PreserveIfExists -FileName $name)
      $githubUrl = "https://github.com/{0}/releases/download/{1}/{2}" -f $Repo, $Tag, $assetName
      $fileEntry = [ordered]@{
        asset_name = $assetName
        file_name = $name
        url = "{0}/assets/{1}/{2}" -f $PublicBaseUrl, $Tag, $assetName
        fallback_url = $githubUrl
        github_url = $githubUrl
        size = [int64]$size
        sha256 = $hash
        preserve_if_exists = $preserveIfExists
      }
      [void]$fileEntries.Add($fileEntry)
      [void]$uploadAssets.Add($destPath)
      Write-Host ("[publish] Packed {0} ({1} bytes, sha256 {2})" -f $assetName, $size, $hash)
    }
    $entry = [ordered]@{
      id = $modId
      name = $meta.Name
      version = $meta.Version
      required = $true
      files = [object[]]$fileEntries.ToArray()
    }
    [void]$manifestMods.Add($entry)
  } else {
    $archiveName = "{0}-{1}.zip" -f $modId, $meta.Version
    $zipPath = Join-Path $assetsDir $archiveName
    New-ModZip -ZipPath $zipPath -ModId $modId -FileNames $fileNames -FileMap $files
    Test-ModZip -ZipPath $zipPath -ModId $modId -FileNames $fileNames

    $size = (Get-Item -LiteralPath $zipPath).Length
    $hash = Get-Sha256Hex -Path $zipPath
    $preserveFiles = @(Get-PreserveFiles -ModId $modId)
    $entry = [ordered]@{
      id = $modId
      name = $meta.Name
      version = $meta.Version
      required = $true
      archive_name = $archiveName
      url = "{0}/assets/{1}/{2}" -f $PublicBaseUrl, $Tag, $archiveName
      fallback_url = "https://github.com/{0}/releases/download/{1}/{2}" -f $Repo, $Tag, $archiveName
      size = [int64]$size
      sha256 = $hash
      preserve_files = [string[]]$preserveFiles
    }
    [void]$manifestMods.Add($entry)
    [void]$uploadAssets.Add($zipPath)
    Write-Host ("[publish] Packed {0} ({1} bytes, sha256 {2})" -f $archiveName, $size, $hash)
  }
}

$publishedAt = (Get-Date).ToUniversalTime().ToString('yyyy-MM-ddTHH:mm:ssZ')
$manifestObject = [ordered]@{
  schema_version = $SchemaVersionInt
  channel = $Channel
  release_tag = $Tag
  published_at = $publishedAt
  min_game_version = $minGameVersion
  mods = [object[]]$manifestMods.ToArray()
}
$manifestJson = $manifestObject | ConvertTo-Json -Depth 10
$manifestPath = Join-Path $releaseDir 'manifest.json'
[System.IO.File]::WriteAllText(
  $manifestPath,
  ($manifestJson + "`n"),
  (New-Object System.Text.UTF8Encoding($false))
)

# Self-verify the generated manifest against the produced asset files.
$parsedManifest = Read-ModJsonFile -JsonPath $manifestPath
if ([int]$parsedManifest.schema_version -ne $SchemaVersionInt) { throw 'Generated manifest has invalid schema_version.' }
if ([string]$parsedManifest.release_tag -ne $Tag) { throw 'Generated manifest has invalid release_tag.' }
if (@($parsedManifest.mods).Count -ne $modInfos.Count) { throw 'Generated manifest mod count mismatch.' }
if ($SchemaVersionInt -eq 2) {
  foreach ($modEntry in @($parsedManifest.mods)) {
    $modFiles = @($modEntry.files)
    if ($modFiles.Count -eq 0) { throw "Manifest mod $($modEntry.id) has no files." }
    foreach ($fileEntry in $modFiles) {
      $assetName = [string]$fileEntry.asset_name
      $assetPath = Join-Path $assetsDir $assetName
      if (-not (Test-Path -LiteralPath $assetPath -PathType Leaf)) {
        throw "Manifest references missing asset: $assetName"
      }
      $actualSize = (Get-Item -LiteralPath $assetPath).Length
      if ($actualSize -ne [int64]$fileEntry.size) {
        throw "Manifest size mismatch for ${assetName}: manifest=$($fileEntry.size), file=$actualSize"
      }
      $actualHash = Get-Sha256Hex -Path $assetPath
      if ($actualHash -ne [string]$fileEntry.sha256) {
        throw "Manifest sha256 mismatch for $assetName"
      }
      if ($null -eq $fileEntry.preserve_if_exists) {
        throw "Manifest file $assetName is missing preserve_if_exists."
      }
    }
  }
} else {
  foreach ($modEntry in @($parsedManifest.mods)) {
    $archiveName = [string]$modEntry.archive_name
    $zipPath = Join-Path $assetsDir $archiveName
    if (-not (Test-Path -LiteralPath $zipPath -PathType Leaf)) {
      throw "Manifest references missing archive: $archiveName"
    }
    $actualSize = (Get-Item -LiteralPath $zipPath).Length
    if ($actualSize -ne [int64]$modEntry.size) {
      throw "Manifest size mismatch for ${archiveName}: manifest=$($modEntry.size), file=$actualSize"
    }
    $actualHash = Get-Sha256Hex -Path $zipPath
    if ($actualHash -ne [string]$modEntry.sha256) {
      throw "Manifest sha256 mismatch for $archiveName"
    }
  }
}

# ---------------------------------------------------------------------------
# 5. Release notes
# ---------------------------------------------------------------------------
$notesPath = Join-Path $releaseDir 'release-notes.md'
$notesText = ''
if (-not [string]::IsNullOrWhiteSpace($NotesFile)) {
  $resolvedNotes = Resolve-FullPath $NotesFile $RepoRoot
  if (-not (Test-Path -LiteralPath $resolvedNotes -PathType Leaf)) {
    throw "Notes file not found: $resolvedNotes"
  }
  $notesText = [System.IO.File]::ReadAllText($resolvedNotes, [System.Text.Encoding]::UTF8)
} elseif (-not [string]::IsNullOrWhiteSpace($Notes)) {
  $notesText = $Notes
} else {
  $lines = @()
  $lines += "# $Tag"
  $lines += ""
  $lines += "Channel: $Channel"
  $lines += "Published at: $publishedAt"
  $lines += ""
  if ($SchemaVersionInt -eq 2) {
    $lines += "| Mod | Version | File | Size | SHA-256 |"
    $lines += "|---|---|---|---|---|"
    foreach ($modEntry in @($parsedManifest.mods)) {
      foreach ($fileEntry in @($modEntry.files)) {
        $lines += ("| {0} | {1} | {2} | {3} | {4} |" -f $modEntry.id, $modEntry.version, $fileEntry.asset_name, $fileEntry.size, $fileEntry.sha256)
      }
    }
  } else {
    $lines += "| Mod | Version | Archive | Size | SHA-256 |"
    $lines += "|---|---|---|---|---|"
    foreach ($modEntry in @($parsedManifest.mods)) {
      $lines += ("| {0} | {1} | {2} | {3} | {4} |" -f $modEntry.id, $modEntry.version, $modEntry.archive_name, $modEntry.size, $modEntry.sha256)
    }
  }
  $notesText = ($lines -join "`n")
}
if (-not $notesText.EndsWith("`n")) { $notesText += "`n" }
[System.IO.File]::WriteAllText(
  $notesPath,
  $notesText,
  (New-Object System.Text.UTF8Encoding($false))
)

# ---------------------------------------------------------------------------
# 6. Publish to GitHub Release (or stop for dry run)
# ---------------------------------------------------------------------------
Write-Host ("[publish] Release tag: {0} | channel: {1} | prerelease: {2}" -f $Tag, $Channel, $isPrerelease)
Write-Host ("[publish] Output directory: {0}" -f $releaseDir)
Write-Host ("[publish] Manifest: {0}" -f $manifestPath)

if ($DryRun) {
  Write-Host '[publish] Dry run complete; skipping GitHub upload and relay sync.'
  return
}

if (-not (Get-Command gh -ErrorAction SilentlyContinue)) {
  throw 'gh CLI not found. Install GitHub CLI or pass -DryRun / -SkipUpload.'
}

if ([string]::IsNullOrWhiteSpace($ReleaseTitle)) {
  $ReleaseTitle = "{0} ({1})" -f $Tag, $Channel
}

$uploadList = @($uploadAssets) + @($manifestPath)
$ghArgs = @('release', 'create', $Tag)
$ghArgs += $uploadList
$ghArgs += @('--repo', $Repo, '--title', $ReleaseTitle, '--notes-file', $notesPath)
if ($isPrerelease) { $ghArgs += '--prerelease' }
if (-not [string]::IsNullOrWhiteSpace($TargetCommitish)) { $ghArgs += @('--target', $TargetCommitish) }

Write-Host ("[publish] Creating GitHub release {0} on {1}..." -f $Tag, $Repo)
$ghOutput = & gh @ghArgs 2>&1
if ($LASTEXITCODE -ne 0) {
  throw ("gh release create failed (exit {0}): {1}" -f $LASTEXITCODE, ($ghOutput -join [Environment]::NewLine))
}
Write-Host ("[publish] Release published: {0}" -f ($ghOutput -join ' '))

if (-not [string]::IsNullOrWhiteSpace($SyncUrl)) {
  $syncEndpoint = $SyncUrl.TrimEnd('/')
  if (-not $syncEndpoint.EndsWith('/admin/sync')) {
    $syncEndpoint = "$syncEndpoint/admin/sync"
  }
  $token = $AdminToken
  if ([string]::IsNullOrWhiteSpace($token)) { $token = $env:UPDATER_ADMIN_TOKEN }
  if ([string]::IsNullOrWhiteSpace($token)) { $token = $env:ADMIN_TOKEN }
  if ([string]::IsNullOrWhiteSpace($token)) {
    Write-Warning '[publish] -SyncUrl provided but no admin token (-AdminToken / UPDATER_ADMIN_TOKEN / ADMIN_TOKEN); skipping relay sync.'
  } else {
    try {
      [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
      $payload = @{ tag = $Tag } | ConvertTo-Json -Compress
      $headers = @{ Authorization = "Bearer $token" }
      $syncResult = Invoke-RestMethod -Method Post -Uri $syncEndpoint -Headers $headers -ContentType 'application/json' -Body $payload -TimeoutSec 180
      Write-Host ("[publish] Relay sync triggered: {0}" -f ($syncResult | ConvertTo-Json -Compress -Depth 6))
    } catch {
      Write-Warning ("[publish] Relay sync request failed (release is published; relay will pick it up via webhook/poll): " + $_.Exception.Message)
    }
  }
}

Write-Host '[publish] Done.'
