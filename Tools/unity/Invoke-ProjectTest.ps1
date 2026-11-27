param(
    [Parameter(Mandatory=$true)][string]$Filter,
    [Parameter(Mandatory=$true)][string]$OutputPath,
    [ValidateSet('editor','playmode')][string]$Mode = 'editor',
    [ValidateSet('testName','assembly','category')][string]$FilterType = 'testName',
    [ValidateRange(30,1200)][int]$TimeoutSeconds = 600
)
$ErrorActionPreference = 'Stop'
$testProject = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..')).TrimEnd('\')
$testOutput = [IO.Path]::GetFullPath((Join-Path $testProject $OutputPath))
if (-not $testOutput.StartsWith((Join-Path $testProject 'Work')+'\',[StringComparison]::OrdinalIgnoreCase)) { throw 'Test evidence must be under this project Work directory.' }
$testCli = if ($env:UNITY_CLI_PATH) { $env:UNITY_CLI_PATH } else { Join-Path $env:LOCALAPPDATA 'Unity/bin/unity.exe' }
$testLock = [IO.File]::Open((Join-Path $testProject 'Work/.unity-project-test.lock'),[IO.FileMode]::OpenOrCreate,[IO.FileAccess]::ReadWrite,[IO.FileShare]::None)
try {
$prior = & $testCli command test status --project-path $testProject --caller plugin --skill unity-pipeline --format json | ConvertFrom-Json
if ($prior.success -and $prior.data.result.status -eq 'running') { throw 'Another Unity test run is active; wait for or inspect that run before starting this one.' }
$preflightCode = 'var dirty=new System.Collections.Generic.List<string>();for(int i=0;i<UnityEngine.SceneManagement.SceneManager.sceneCount;i++){var s=UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);if(s.isDirty)dirty.Add(s.path+" ("+s.name+")");}return new{compiling=UnityEditor.EditorApplication.isCompiling,failed=UnityEditor.EditorUtility.scriptCompilationFailed,dirty=dirty.ToArray()};'
$preflight = & $testCli command script eval --code $preflightCode --project-path $testProject --caller plugin --skill unity-pipeline --format json | ConvertFrom-Json
if (-not $preflight.success -or -not $preflight.data.result.success) { throw 'Unity preflight could not be read.' }
$state = $preflight.data.result.result
if ($state.compiling -or $state.failed) { throw 'Finish or repair compilation before tests.' }
if ($state.dirty.Count -gt 0) { throw ('Tests would open a scene-save dialog; explicitly handle these scenes first: '+($state.dirty -join ', ')) }
$started = & $testCli command test run --project-path $testProject --mode $Mode --filter $Filter --filter_type $FilterType --include_explicit false --async_tests true --caller plugin --skill unity-pipeline --format json
$start = $started | ConvertFrom-Json
if (-not $start.success) { throw $started }
Write-Output ('Started '+$Mode+' '+$Filter)
$testTimer = [Diagnostics.Stopwatch]::StartNew()
while ($testTimer.Elapsed.TotalSeconds -lt $TimeoutSeconds) {
    Start-Sleep -Seconds 2
    $raw = & $testCli command test status --project-path $testProject --caller plugin --skill unity-pipeline --format json
    $status = $raw | ConvertFrom-Json
    if (-not $status.success) { continue } # Domain reload temporarily removes the descriptor.
    if ($status.data.result.status -eq 'running') { continue }
    [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($testOutput)) | Out-Null
    $raw | Set-Content -LiteralPath $testOutput -Encoding utf8
    $result = $status.data.result
    $result | Select-Object status,duration,summary | ConvertTo-Json -Depth 4
    if ($result.status -ne 'completed' -or $result.summary.total -lt 1) { throw 'The test run did not complete with selected tests.' }
    $result.results | Where-Object Status -eq 'Failed' | Select-Object FullName,Message | ConvertTo-Json -Depth 3
    if ($result.summary.failed -gt 0) { exit 1 }
    exit 0
}
throw ('Test run exceeded observation timeout of '+$TimeoutSeconds+' seconds; inspect Unity before starting another test run.')
} finally { $testLock.Dispose() }
