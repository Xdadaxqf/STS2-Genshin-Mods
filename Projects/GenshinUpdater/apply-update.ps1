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

function New-PreserveSet {
    param($Files)
    $set = @{}
    if ($Files) {
        foreach ($f in @($Files)) {
            $s = [string]$f
            if (-not $s) { continue }
            if ([System.IO.Path]::IsPathRooted($s)) { continue }
            $key = Get-RelKey $s
            if (-not $key) { continue }
            if (($key.Split([char]'\')) -contains '..') { continue }
            $set[$key] = $true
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

        $target = [System.IO.Path]::GetFullPath((Join-Path $modsDir $id))
        $modsPrefix = $modsDir.TrimEnd('\') + '\'
        if ($target.Length -le $modsPrefix.Length -or -not $target.StartsWith($modsPrefix, [System.StringComparison]::OrdinalIgnoreCase)) {
            throw ('Target escapes mods dir: ' + $target)
        }

        $preserve = New-PreserveSet -Files $m.preserve_files
        $prepared += [pscustomobject]@{
            Id = $id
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
