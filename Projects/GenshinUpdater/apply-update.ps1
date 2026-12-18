param(
    [Parameter(Mandatory = $true)]
    [string]$PlanPath
)

$ErrorActionPreference = 'Stop'
$script:LogPath = $null

function Write-Log {
    param([string]$Message)
    $line = "[{0}] {1}" -f (Get-Date -Format 'yyyy-MM-dd HH:mm:ss.fff'), $Message
    try {
        if ($script:LogPath) {
            [System.IO.File]::AppendAllText($script:LogPath, $line + [System.Environment]::NewLine, (New-Object System.Text.UTF8Encoding($false)))
        }
    } catch { }
    Write-Output $line
}

function Get-RelKey {
    param([string]$Rel)
    if (-not $Rel) { return '' }
    return (($Rel -replace '/', '\').Trim('\')).ToLowerInvariant()
}

function ConvertTo-SafeRelPath {
    param([string]$Rel)
    if (-not $Rel) { return '' }
    $normalized = $Rel.Trim().Replace('\', '/')
    if ($normalized.StartsWith('./')) { $normalized = $normalized.Substring(2) }
    if (-not $normalized) { return '' }
    if ($normalized.StartsWith('/') -or $normalized.Contains(':')) { return '' }
    $segments = $normalized.Split('/')
    foreach ($seg in $segments) {
        if (-not $seg -or $seg -eq '.' -or $seg -eq '..') { return '' }
        if ($seg.EndsWith(' ') -or $seg.EndsWith('.')) { return '' }
        if ($seg.IndexOfAny([System.IO.Path]::GetInvalidFileNameChars()) -ge 0) { return '' }
    }
    return [string]::Join('/', $segments)
}

function New-PreserveSet {
    param($Files)
    $set = @{}
    if ($Files) {
        foreach ($f in @($Files)) {
            $key = ConvertTo-SafeRelPath ([string]$f)
            if (-not $key) { continue }
            $set[(Get-RelKey $key)] = $true
        }
    }
    return $set
}

function Remove-Unpreserved {
    param(
        [string]$Dir,
        [string]$Prefix,
        [hashtable]$Preserve
    )
    $items = @(Get-ChildItem -LiteralPath $Dir -Force)
    foreach ($item in $items) {
        $rel = $item.Name
        if ($Prefix) { $rel = $Prefix + '\' + $item.Name }
        $key = Get-RelKey $rel
        if ($Preserve.ContainsKey($key)) { continue }
        if ($item.PSIsContainer) {
            $hasPreservedDescendant = $false
            foreach ($p in $Preserve.Keys) {
                if ($p.StartsWith($key + '\')) { $hasPreservedDescendant = $true; break }
            }
            if ($hasPreservedDescendant) {
                Remove-Unpreserved -Dir $item.FullName -Prefix $rel -Preserve $Preserve
            } else {
                Remove-Item -LiteralPath $item.FullName -Recurse -Force
            }
        } else {
            Remove-Item -LiteralPath $item.FullName -Force
        }
    }
}

function Copy-Package {
    param(
        [string]$SourceRoot,
        [string]$DestRoot,
        [hashtable]$Preserve,
        [string]$Prefix
    )
    $items = @(Get-ChildItem -LiteralPath $SourceRoot -Force)
    foreach ($item in $items) {
        $rel = $item.Name
        if ($Prefix) { $rel = $Prefix + '\' + $item.Name }
        $key = Get-RelKey $rel
        $destPath = Join-Path $DestRoot $item.Name
        if ($Preserve.ContainsKey($key) -and (Test-Path -LiteralPath $destPath)) {
            Write-Log ("preserve existing " + $key)
            continue
        }
        if ($item.PSIsContainer) {
            if (-not (Test-Path -LiteralPath $destPath)) {
                New-Item -ItemType Directory -Force -Path $destPath | Out-Null
            }
            Copy-Package -SourceRoot $item.FullName -DestRoot $destPath -Preserve $Preserve -Prefix $rel
        } else {
            $parent = Split-Path -Parent $destPath
            if ($parent -and -not (Test-Path -LiteralPath $parent)) {
                New-Item -ItemType Directory -Force -Path $parent | Out-Null
            }
            Copy-Item -LiteralPath $item.FullName -Destination $destPath -Force
        }
    }
}

function Wait-ForGameExit {
    param([int]$ProcessId)
    if ($ProcessId -le 0) { return }
    for ($i = 0; $i -lt 240; $i++) {
        $process = Get-Process -Id $ProcessId -ErrorAction SilentlyContinue
        if (-not $process) {
            Write-Log ("game process " + $ProcessId + " exited")
            Start-Sleep -Milliseconds 400
            return
        }
        Start-Sleep -Milliseconds 250
    }
    Write-Log ("warning: game process " + $ProcessId + " did not exit in time")
}

function Restart-Game {
    param($Plan)
    if (-not $Plan) { return }
    $started = $false
    $steamLaunch = $false
    try { $steamLaunch = [bool]$Plan.steam_launch } catch { $steamLaunch = $false }
    $steamId = ''
    try { $steamId = [string]$Plan.steam_app_id } catch { $steamId = '' }
    if ($steamLaunch -and $steamId) {
        try {
            Start-Process -FilePath ('steam://rungameid/' + $steamId) | Out-Null
            Write-Log ('restart requested via Steam app ' + $steamId)
            $started = $true
        } catch {
            Write-Log ('steam restart failed: ' + $_.Exception.Message)
        }
    }
    if (-not $started) {
        $exe = ''
        try { $exe = [string]$Plan.game_exe } catch { $exe = '' }
        if ($exe -and (Test-Path -LiteralPath $exe)) {
            try {
                $workingDir = ''
                try { $workingDir = [string]$Plan.game_dir } catch { $workingDir = '' }
                if ($workingDir) {
                    Start-Process -FilePath $exe -WorkingDirectory $workingDir | Out-Null
                } else {
                    Start-Process -FilePath $exe | Out-Null
                }
                Write-Log ('restart started game executable ' + $exe)
                $started = $true
            } catch {
                Write-Log ('restart via executable failed: ' + $_.Exception.Message)
            }
        }
    }
    if (-not $started) { Write-Log 'restart failed: no launch method succeeded' }
}

function Expand-PlanString {
    param($Value)
    if ($null -eq $Value) { return '' }
    return [string]$Value
}

$plan = $null
$extractRoot = $null
$waitedForGame = $false

try {
    if (-not (Test-Path -LiteralPath $PlanPath)) { throw ('Plan file not found: ' + $PlanPath) }
    $plan = [System.IO.File]::ReadAllText($PlanPath, [System.Text.Encoding]::UTF8) | ConvertFrom-Json

    $stagingDir = [string]$plan.staging_dir
    if (-not $stagingDir) { throw 'Plan is missing staging_dir' }
    if (-not (Test-Path -LiteralPath $stagingDir)) {
        New-Item -ItemType Directory -Force -Path $stagingDir | Out-Null
    }
    $script:LogPath = Join-Path $stagingDir 'apply.log'
    Write-Log ('apply started: release=' + [string]$plan.release_tag + ' script_pid=' + $PID)

    Add-Type -AssemblyName System.IO.Compression.FileSystem

    $modsDir = [System.IO.Path]::GetFullPath([string]$plan.mods_dir)
    $stagingFull = [System.IO.Path]::GetFullPath($stagingDir)
    $stagingFilesDir = [string]$plan.staging_files_dir
    $mods = @($plan.mods)
    if ($mods.Count -eq 0) { throw 'Plan contains no mods' }

    $gamePid = 0
    try { $gamePid = [int]$plan.game_pid } catch { $gamePid = 0 }
    Wait-ForGameExit -ProcessId $gamePid
    $waitedForGame = $true

    $timestamp = Get-Date -Format 'yyyyMMddHHmmssfff'
    $extractRoot = Join-Path $stagingFull ('extract-' + $timestamp)
    New-Item -ItemType Directory -Force -Path $extractRoot | Out-Null

    $prepared = @()
    foreach ($m in $mods) {
        $id = [string]$m.id
        if ($id -notmatch '^[A-Za-z0-9][A-Za-z0-9_.-]{0,63}$') { throw ('Invalid mod id: ' + $id) }
        $mode = 'zip'
        try {
            $rawMode = Expand-PlanString $m.mode
            if ($rawMode) { $mode = $rawMode.Trim().ToLowerInvariant() }
        } catch { $mode = 'zip' }
        if ($mode -ne 'files' -and $mode -ne 'zip') { throw ('Invalid mode for ' + $id + ': ' + $mode) }

        $target = [System.IO.Path]::GetFullPath((Join-Path $modsDir $id))
        $modsPrefix = $modsDir.TrimEnd('\') + '\'
        if ($target.Length -le $modsPrefix.Length -or -not $target.StartsWith($modsPrefix, [System.StringComparison]::OrdinalIgnoreCase)) {
            throw ('Target escapes mods dir: ' + $target)
        }

        if ($mode -eq 'files') {
            $rawFiles = @($m.files)
            if ($rawFiles.Count -eq 0) { throw ('File-mode mod ' + $id + ' has no files') }
            $targetPrefix = $target.TrimEnd('\') + '\'
            $fileEntries = @()
            foreach ($af in $rawFiles) {
                $relRaw = Expand-PlanString $af.relative_path
                $rel = ConvertTo-SafeRelPath $relRaw
                if (-not $rel) { throw ('Invalid relative path for ' + $id + ': ' + $relRaw) }
                $source = Expand-PlanString $af.source_path
                if (-not $source -or -not (Test-Path -LiteralPath $source -PathType Leaf)) {
                    throw ('Staged file not found for ' + $id + '/' + $rel + ': ' + $source)
                }
                $expectedHash = (Expand-PlanString $af.sha256).ToLowerInvariant()
                if ($expectedHash -notmatch '^[0-9a-f]{64}$') { throw ('Invalid sha256 for ' + $id + '/' + $rel) }
                $actualHash = (Get-FileHash -LiteralPath $source -Algorithm SHA256).Hash.ToLowerInvariant()
                if ($actualHash -ne $expectedHash) { throw ('SHA-256 mismatch for ' + $id + '/' + $rel) }

                $destPath = [System.IO.Path]::GetFullPath((Join-Path $target ($rel -replace '/', '\')))
                if ($destPath.Length -le $targetPrefix.Length -or -not $destPath.StartsWith($targetPrefix, [System.StringComparison]::OrdinalIgnoreCase)) {
                    throw ('File escapes mod dir: ' + $rel)
                }
                $preserveIfExists = $false
                try { $preserveIfExists = [bool]$af.preserve_if_exists } catch { $preserveIfExists = $false }
                $fileEntries += [pscustomobject]@{
                    RelativePath = $rel
                    SourcePath = $source
                    Sha256 = $expectedHash
                    DestPath = $destPath
                    PreserveIfExists = $preserveIfExists
                }
            }
            $prepared += [pscustomobject]@{
                Id = $id
                Mode = 'files'
                Target = $target
                Files = $fileEntries
                Preserve = (New-PreserveSet -Files $m.preserve_files)
                HadTarget = (Test-Path -LiteralPath $target)
                Backup = $null
            }
            Write-Log ('prepared ' + $id + ' (files mode, ' + $fileEntries.Count + ' files)')
            continue
        }

        $archive = [string]$m.archive_path
        if (-not $archive -or -not (Test-Path -LiteralPath $archive -PathType Leaf)) {
            throw ('Archive not found for ' + $id + ': ' + $archive)
        }
        $expectedHash = ([string]$m.sha256).ToLowerInvariant()
        if ($expectedHash -notmatch '^[0-9a-f]{64}$') { throw ('Invalid sha256 for ' + $id) }
        $actualHash = (Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash.ToLowerInvariant()
        if ($actualHash -ne $expectedHash) { throw ('SHA-256 mismatch for ' + $id) }

        $modExtract = Join-Path $extractRoot $id
        if (Test-Path -LiteralPath $modExtract) { Remove-Item -LiteralPath $modExtract -Recurse -Force }
        [System.IO.Compression.ZipFile]::ExtractToDirectory($archive, $modExtract)

        $children = @(Get-ChildItem -LiteralPath $modExtract -Force | Where-Object { $_.Name -ne '__MACOSX' })
        $sourceRoot = $modExtract
        if ($children.Count -eq 1 -and $children[0].PSIsContainer) { $sourceRoot = $children[0].FullName }
        $files = @(Get-ChildItem -LiteralPath $sourceRoot -Recurse -Force -File)
        if ($files.Count -eq 0) { throw ('Archive for ' + $id + ' is empty') }

        $preserve = New-PreserveSet -Files $m.preserve_files
        $prepared += [pscustomobject]@{
            Id = $id
            Mode = 'zip'
            Target = $target
            SourceRoot = $sourceRoot
            Preserve = $preserve
            HadTarget = (Test-Path -LiteralPath $target)
            Backup = $null
        }
        Write-Log ('prepared ' + $id + ' (' + $files.Count + ' files) from ' + $archive)
    }

    $backupRoot = Join-Path (Join-Path $modsDir '_updater_backup') $timestamp
    $touched = New-Object System.Collections.ArrayList
    $failed = $false
    foreach ($item in $prepared) {
        try {
            if ($item.Mode -eq 'files') {
                foreach ($fe in $item.Files) {
                    $dest = $fe.DestPath
                    if ($fe.PreserveIfExists -and (Test-Path -LiteralPath $dest -PathType Leaf)) {
                        Write-Log ('preserve existing ' + $item.Id + '/' + $fe.RelativePath)
                        continue
                    }
                    if (Test-Path -LiteralPath $dest -PathType Container) {
                        throw ('Target path is a directory: ' + $dest)
                    }
                    $backup = $null
                    if (Test-Path -LiteralPath $dest -PathType Leaf) {
                        $backup = Join-Path (Join-Path $backupRoot $item.Id) ($fe.RelativePath -replace '/', '\')
                        $backupParent = Split-Path -Parent $backup
                        if ($backupParent -and -not (Test-Path -LiteralPath $backupParent)) {
                            New-Item -ItemType Directory -Force -Path $backupParent | Out-Null
                        }
                        Copy-Item -LiteralPath $dest -Destination $backup -Force
                    }
                    $fileTouch = [pscustomobject]@{
                        Kind = 'file'
                        ModId = $item.Id
                        RelativePath = $fe.RelativePath
                        DestPath = $dest
                        Backup = $backup
                        HadFile = ($null -ne $backup)
                    }
                    [void]$touched.Add($fileTouch)

                    $parent = Split-Path -Parent $dest
                    if ($parent -and -not (Test-Path -LiteralPath $parent)) {
                        New-Item -ItemType Directory -Force -Path $parent | Out-Null
                    }
                    $tmp = $dest + '.updater_new'
                    if (Test-Path -LiteralPath $tmp) { Remove-Item -LiteralPath $tmp -Force }
                    try {
                        [System.IO.File]::Copy($fe.SourcePath, $tmp, $true)
                        if (Test-Path -LiteralPath $dest -PathType Leaf) {
                            try {
                                [System.IO.File]::Replace($tmp, $dest, $null)
                            } catch {
                                [System.IO.File]::Copy($tmp, $dest, $true)
                                if (Test-Path -LiteralPath $tmp) { Remove-Item -LiteralPath $tmp -Force }
                            }
                        } else {
                            [System.IO.File]::Move($tmp, $dest)
                        }
                    } catch {
                        if (Test-Path -LiteralPath $tmp) {
                            try { Remove-Item -LiteralPath $tmp -Force } catch { }
                        }
                        throw
                    }
                    Write-Log ('updated file ' + $item.Id + '/' + $fe.RelativePath)
                }
                Write-Log ('replaced ' + $item.Id)
                continue
            }

            if ($item.HadTarget) {
                $backup = Join-Path $backupRoot $item.Id
                New-Item -ItemType Directory -Force -Path (Split-Path -Parent $backup) | Out-Null
                Copy-Item -LiteralPath $item.Target -Destination $backup -Recurse -Force
                $item.Backup = $backup
                Write-Log ('backup ' + $item.Id + ' -> ' + $backup)
            }
            [void]$touched.Add($item)
            if (-not (Test-Path -LiteralPath $item.Target)) {
                New-Item -ItemType Directory -Force -Path $item.Target | Out-Null
            }
            Remove-Unpreserved -Dir $item.Target -Prefix '' -Preserve $item.Preserve
            Copy-Package -SourceRoot $item.SourceRoot -DestRoot $item.Target -Preserve $item.Preserve -Prefix ''
            Write-Log ('replaced ' + $item.Id)
        } catch {
            $failed = $true
            Write-Log ('apply failed for ' + $item.Id + ': ' + $_.Exception.Message)
            break
        }
    }

    if ($failed) {
        for ($i = $touched.Count - 1; $i -ge 0; $i--) {
            $item = $touched[$i]
            try {
                if ($item.Kind -eq 'file') {
                    $tmp = $item.DestPath + '.updater_new'
                    if (Test-Path -LiteralPath $tmp) {
                        try { Remove-Item -LiteralPath $tmp -Force } catch { }
                    }
                    if ($item.Backup -and (Test-Path -LiteralPath $item.Backup -PathType Leaf)) {
                        $parent = Split-Path -Parent $item.DestPath
                        if ($parent -and -not (Test-Path -LiteralPath $parent)) {
                            New-Item -ItemType Directory -Force -Path $parent | Out-Null
                        }
                        Copy-Item -LiteralPath $item.Backup -Destination $item.DestPath -Force
                        Write-Log ('rolled back ' + $item.ModId + '/' + $item.RelativePath)
                    } elseif (-not $item.HadFile) {
                        if (Test-Path -LiteralPath $item.DestPath -PathType Leaf) {
                            Remove-Item -LiteralPath $item.DestPath -Force
                        }
                        Write-Log ('removed new file ' + $item.ModId + '/' + $item.RelativePath)
                    }
                    continue
                }
                if ($item.Backup -and (Test-Path -LiteralPath $item.Backup)) {
                    if (Test-Path -LiteralPath $item.Target) {
                        Remove-Item -LiteralPath $item.Target -Recurse -Force
                    }
                    $parent = Split-Path -Parent $item.Target
                    if ($parent -and -not (Test-Path -LiteralPath $parent)) {
                        New-Item -ItemType Directory -Force -Path $parent | Out-Null
                    }
                    Copy-Item -LiteralPath $item.Backup -Destination $item.Target -Recurse -Force
                    Write-Log ('rolled back ' + $item.Id)
                } elseif (-not $item.HadTarget) {
                    if (Test-Path -LiteralPath $item.Target) {
                        Remove-Item -LiteralPath $item.Target -Recurse -Force
                    }
                    Write-Log ('removed partial install ' + $item.Id)
                }
            } catch {
                Write-Log ('rollback failed for ' + $item.Id + ': ' + $_.Exception.Message)
            }
        }
    } else {
        Write-Log 'all mods applied successfully'
        try {
            if ($stagingFilesDir -and (Test-Path -LiteralPath $stagingFilesDir)) {
                Remove-Item -LiteralPath $stagingFilesDir -Recurse -Force
            }
            if ($extractRoot -and (Test-Path -LiteralPath $extractRoot)) {
                Remove-Item -LiteralPath $extractRoot -Recurse -Force
            }
        } catch {
            Write-Log ('cleanup warning: ' + $_.Exception.Message)
        }
    }

    if ($failed) {
        Write-Log '[RESULT] FAILED'
    } else {
        Write-Log '[RESULT] OK'
    }
} catch {
    Write-Log ('fatal: ' + $_.Exception.Message)
    Write-Log '[RESULT] FAILED'
} finally {
    if ($plan -and $waitedForGame) {
        try { Restart-Game -Plan $plan } catch { Write-Log ('restart error: ' + $_.Exception.Message) }
    }
}
