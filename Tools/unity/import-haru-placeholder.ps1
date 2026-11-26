[CmdletBinding()]
param(
    [string]$Archive = 'C:\Users\Administrator\Downloads\l2d-models-main.zip'
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem

$ExpectedArchiveHash = 'E372E52445019DA8AAFF4C6C27F73959F7FCE80D6C62766D7E5FF043EC3F7C76'
$ArchivePrefix = 'l2d-models-main/models/Haru/'
$ProjectRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$PlaceholderRoot = Join-Path $ProjectRoot 'Assets\NeonTeahouse\Live2D\Placeholder'
$StagingDir = Join-Path $PlaceholderRoot '.haru-staging'
$FinalDir = Join-Path $PlaceholderRoot 'Haru'

function Assert-SafeEntryPath {
    param([string]$EntryName)
    if ($EntryName -eq '') { return }
    if ([string]::IsNullOrWhiteSpace($EntryName)) { throw 'Empty entry name.' }
    $normalized = $EntryName.Replace('/', '\')
    if ($normalized.StartsWith('\') -or $normalized -match '^[A-Za-z]:') {
        throw "Absolute path rejected: $EntryName"
    }
    if (($normalized -split '\\') -contains '..') {
        throw "Parent traversal rejected: $EntryName"
    }
    if ($normalized.Contains(':')) {
        throw "ADS syntax rejected: $EntryName"
    }
}

$actualHash = (Get-FileHash -LiteralPath $Archive -Algorithm SHA256).Hash
if ($actualHash -ne $ExpectedArchiveHash) {
    throw "Archive hash mismatch: expected $ExpectedArchiveHash, got $actualHash"
}

if (Test-Path -LiteralPath $StagingDir) {
    Remove-Item -LiteralPath $StagingDir -Recurse -Force
}
New-Item -ItemType Directory -Force -Path $StagingDir | Out-Null

$zip = [System.IO.Compression.ZipFile]::OpenRead($Archive)
try {
    $extracted = @()
    foreach ($entry in $zip.Entries) {
        $name = $entry.FullName
        if (-not $name.StartsWith($ArchivePrefix, [System.StringComparison]::OrdinalIgnoreCase)) { continue }
        $relative = $name.Substring($ArchivePrefix.Length)
        Assert-SafeEntryPath $relative
        if ($relative -eq '') { continue }
        $mode = ($entry.ExternalAttributes -shr 16) -band 0xF000
        if ($mode -eq 0xA000) { throw "Symlink entry rejected: $name" }
        if ([string]::IsNullOrEmpty($entry.Name)) { continue }
        if ($entry.Name -like '*.wav') { continue }
        $stagingFull = [System.IO.Path]::GetFullPath($StagingDir).TrimEnd('\') + '\'
        $dest = [System.IO.Path]::GetFullPath((Join-Path $StagingDir $relative))
        if (-not $dest.StartsWith($stagingFull, [System.StringComparison]::OrdinalIgnoreCase)) {
            throw "Resolved path escapes staging: $name"
        }
        $parentDir = Split-Path $dest -Parent
        New-Item -ItemType Directory -Force -Path $parentDir | Out-Null
        $in = $entry.Open()
        try {
            $out = [System.IO.File]::Create($dest)
            try { $in.CopyTo($out) } finally { $out.Dispose() }
        } finally { $in.Dispose() }
        $extracted += $relative
    }
}
finally {
    $zip.Dispose()
}

$model3Path = Join-Path $StagingDir 'Haru.model3.json'
if (-not (Test-Path -LiteralPath $model3Path)) {
    throw 'Haru.model3.json missing after extraction.'
}
$model3 = Get-Content -Raw -LiteralPath $model3Path | ConvertFrom-Json

function Remove-SoundProperties {
    param($Node)
    if ($null -eq $Node) { return }
    if ($Node -is [System.Management.Automation.PSCustomObject]) {
        $props = @($Node.PSObject.Properties.Name)
        foreach ($prop in $props) {
            if ($prop -eq 'Sound') {
                $Node.PSObject.Properties.Remove($prop)
            }
            else {
                Remove-SoundProperties $Node.$prop
            }
        }
    }
    elseif ($Node -is [System.Collections.IEnumerable] -and -not ($Node -is [string])) {
        foreach ($item in $Node) { Remove-SoundProperties $item }
    }
}

Remove-SoundProperties $model3
[System.IO.File]::WriteAllText(
    $model3Path,
    ($model3 | ConvertTo-Json -Depth 100),
    [System.Text.UTF8Encoding]::new($false))

$files = Get-ChildItem -LiteralPath $StagingDir -Recurse -File
function Count-ByPattern([string]$Pattern) {
    @($files | Where-Object { $_.Name -like $Pattern }).Count
}

$counts = [ordered]@{
    Moc3        = Count-ByPattern '*.moc3'
    Model3      = Count-ByPattern '*.model3.json'
    Motion3     = Count-ByPattern '*.motion3.json'
    Expression3 = Count-ByPattern '*.exp3.json'
    Physics3    = Count-ByPattern '*.physics3.json'
    Pose3       = Count-ByPattern '*.pose3.json'
    Cdi3        = Count-ByPattern '*.cdi3.json'
    UserData3   = Count-ByPattern '*.userdata3.json'
    TexturePng  = Count-ByPattern '*.png'
    Wav         = Count-ByPattern '*.wav'
}
$expected = [ordered]@{
    Moc3        = 1
    Model3      = 1
    Motion3     = 27
    Expression3 = 8
    Physics3    = 1
    Pose3       = 1
    Cdi3        = 1
    UserData3   = 1
    TexturePng  = 2
    Wav         = 0
}
foreach ($key in $expected.Keys) {
    if ($counts[$key] -ne $expected[$key]) {
        throw "Validation failed: $key expected $($expected[$key]) got $($counts[$key])"
    }
}

$manifest = [ordered]@{
    archive          = Split-Path $Archive -Leaf
    archiveSha256    = $actualHash
    extractedAtUtc   = (Get-Date).ToUniversalTime().ToString('o')
    counts           = $counts
    files            = [ordered]@{}
}
foreach ($f in ($files | Sort-Object FullName)) {
    $rel = $f.FullName.Substring($StagingDir.Length).TrimStart('\')
    $manifest.files[$rel] = (Get-FileHash -LiteralPath $f.FullName -Algorithm SHA256).Hash
}
[System.IO.File]::WriteAllText(
    (Join-Path $StagingDir 'import-manifest.json'),
    ($manifest | ConvertTo-Json -Depth 10),
    [System.Text.UTF8Encoding]::new($false))

if (Test-Path -LiteralPath $FinalDir) {
    Remove-Item -LiteralPath $FinalDir -Recurse -Force
}
Move-Item -LiteralPath $StagingDir -Destination $FinalDir

"Imported Haru placeholder with $($counts.Moc3) moc3, $($counts.Model3) model3, $($counts.Motion3) motions, $($counts.Expression3) expressions, $($counts.Physics3) physics3, $($counts.Pose3) pose3, $($counts.Cdi3) cdi3, $($counts.UserData3) userdata3, $($counts.TexturePng) textures, $($counts.Wav) audio."