param(
    [Parameter(Mandatory=$true)][string]$PlayerPath,
    [Parameter(Mandatory=$true)][string]$OutputDirectory,
    [ValidateRange(5,14400)][int]$DurationSeconds = 120,
    [ValidateRange(1280,3840)][int]$Width = 1920,
    [ValidateRange(720,2160)][int]$Height = 1080
)
$ErrorActionPreference = 'Stop'
$player = (Resolve-Path -LiteralPath $PlayerPath).Path
$output = [IO.Path]::GetFullPath($OutputDirectory)
$projectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..')).TrimEnd('\')
if (-not $output.StartsWith($projectRoot + '\', [StringComparison]::OrdinalIgnoreCase)) { throw 'Evidence must stay inside this project.' }
if ([IO.Path]::GetExtension($player) -ne '.exe') { throw 'Expected a Windows Player executable.' }
$diskRoot = [IO.Path]::GetPathRoot($output)
if ([IO.DriveInfo]::new($diskRoot).AvailableFreeSpace -lt 12GB) { throw 'Less than 12 GiB free; refusing to start a long test.' }
[IO.Directory]::CreateDirectory($output) | Out-Null
$logPath = Join-Path $output 'player.log'
$savePath = Join-Path $output 'isolated-save'
$csvPath = Join-Path $output 'process-samples.csv'
$reportPath = Join-Path $output 'result.json'
if ((Test-Path -LiteralPath $logPath) -or (Test-Path -LiteralPath $reportPath)) { throw 'Use a fresh evidence directory; existing runs are never overwritten.' }
$argsForPlayer = '-screen-fullscreen 0 -screen-width ' + $Width + ' -screen-height ' + $Height +
    ' -logFile "' + $logPath + '" --neon-save-directory "' + $savePath + '"'
$timer = [Diagnostics.Stopwatch]::StartNew()
# Prepare evidence before launching a process that needs supervision.
$writer = [IO.StreamWriter]::new($csvPath, $false, [Text.UTF8Encoding]::new($false))
$process = $null
$started = $null
$buffer = [byte[]]::new(65536)
$position = [long]0
$carry = ''
$rateWindow = [Diagnostics.Stopwatch]::StartNew()
$counts = @{}
$hotSignature = ''
$hotWindows = 0
$prewarmedPrivate = [long]0
$peakPrivate = [long]0
$peakLog = [long]0
$samples = 0
$reason = 'duration-complete'
$forced = $false
$monitorFailure = $null
try {
    $writer.WriteLine('elapsedSeconds,privateBytes,workingSetBytes,logBytes,diskFreeBytes')
    $writer.Flush()
    # A visible Player is needed for the authorized game inspection.
    $process = Start-Process -FilePath $player -ArgumentList $argsForPlayer -WorkingDirectory (Split-Path $player) -PassThru
    $started = $process.StartTime.ToUniversalTime()
    $timer.Restart()
    while ($timer.Elapsed.TotalSeconds -lt $DurationSeconds) {
        $process.Refresh()
        if ($process.HasExited) { $reason = 'player-exited'; break }
        $private = $process.PrivateMemorySize64
        $free = [IO.DriveInfo]::new($diskRoot).AvailableFreeSpace
        $logBytes = if (Test-Path -LiteralPath $logPath) { (Get-Item -LiteralPath $logPath).Length } else { 0 }
        $peakPrivate = [Math]::Max($peakPrivate, $private)
        $peakLog = [Math]::Max($peakLog, $logBytes)
        if ($timer.Elapsed.TotalSeconds -ge 60 -and $prewarmedPrivate -eq 0) { $prewarmedPrivate = $private }
        $writer.WriteLine(('{0:F3},{1},{2},{3},{4}' -f $timer.Elapsed.TotalSeconds,$private,$process.WorkingSet64,$logBytes,$free))
        $writer.Flush()
        $samples++
        if ($logBytes -ge 256MB) { $reason = 'log-limit'; break }
        # Do not spend tens of seconds reading stale log data while an error flood grows.
        if ($logBytes - $position -gt 1MB) { $reason = 'log-reader-overrun'; break }
        if ($free -lt 10GB) { $reason = 'disk-limit'; break }
        if ($private -ge 8GB -or ($prewarmedPrivate -gt 0 -and $private -gt $prewarmedPrivate + 2GB)) { $reason = 'memory-limit'; break }
        if ($logBytes -gt $position) {
            $stream = [IO.File]::Open($logPath, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::ReadWrite)
            try {
                [void]$stream.Seek($position, [IO.SeekOrigin]::Begin)
                $n = $stream.Read($buffer, 0, $buffer.Length)
                $position += $n
                $textChunk = $carry + [Text.Encoding]::UTF8.GetString($buffer,0,$n)
                $lines = $textChunk.Split([char]10)
                $carry = $lines[-1]
                if ($carry.Length -gt 4096) { $carry = $carry.Substring($carry.Length-4096) }
                for ($i=0; $i -lt $lines.Length-1; $i++) {
                    if ($lines[$i] -match '^([A-Za-z.]*Exception)[: ]') {
                        $signature = $matches[1]
                        if (-not $counts.ContainsKey($signature)) { $counts[$signature] = 0 }
                        $counts[$signature]++
                        if ($signature -eq 'OutOfMemoryException') { $reason='out-of-memory'; break }
                    }
                }
            } finally { $stream.Dispose() }
        }
        if ($reason -eq 'out-of-memory') { break }
        if ($rateWindow.Elapsed.TotalSeconds -ge 1) {
            $hot = @($counts.GetEnumerator() | Where-Object { $_.Value / $rateWindow.Elapsed.TotalSeconds -ge 20 } | Sort-Object Value -Descending)
            if ($hot.Count -gt 0) {
                if ($hotSignature -eq $hot[0].Key) { $hotWindows++ } else { $hotSignature=$hot[0].Key; $hotWindows=1 }
            } else { $hotWindows=0; $hotSignature='' }
            if ($hotWindows -ge 2) { $reason='repeated-exceptions'; break }
            $counts.Clear(); $rateWindow.Restart()
        }
        Start-Sleep -Milliseconds 250
    }
} catch { $reason='monitor-error'; $monitorFailure=$_.Exception.Message }
finally {
    try { $writer.Dispose() }
    catch { $monitorFailure = 'Evidence writer: ' + $_.Exception.Message }
    finally {
        if ($null -ne $process) {
            $process.Refresh()
            if (-not $process.HasExited) {
                [void]$process.CloseMainWindow()
                if (-not $process.WaitForExit(2000)) {
                    $still = Get-Process -Id $process.Id -ErrorAction SilentlyContinue
                    if ($still -and $still.StartTime.ToUniversalTime() -eq $started) {
                        Stop-Process -Id $still.Id -ErrorAction Stop
                        $forced=$true
                        [void]$process.WaitForExit(2000)
                    }
                }
            }
        }
    }
    [pscustomobject]@{
        player=$player; pid=if($process){$process.Id}else{$null}; startedUtc=if($started){$started.ToString('o')}else{$null};
        durationSeconds=$timer.Elapsed.TotalSeconds; requestedSeconds=$DurationSeconds;
        stopReason=$reason; forcedStop=$forced; monitorFailure=$monitorFailure;
        sampleCount=$samples; peakPrivateBytes=$peakPrivate; peakSampledLogBytes=$peakLog;
        finalLogBytes=if(Test-Path -LiteralPath $logPath){(Get-Item -LiteralPath $logPath).Length}else{0};
        freeBytes=[IO.DriveInfo]::new($diskRoot).AvailableFreeSpace;
        saveDirectory=$savePath; viewport=@($Width,$Height);
        scope='Process memory and log monitoring only; no frame timing, visual, audio or full-playthrough verdict.'
    } | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $reportPath -Encoding utf8
}
Get-Content -LiteralPath $reportPath -Raw
