# Fetches what source/ needs and git hasn't got, out of the last release (latest.zip): the sounds, the leashes' models and the heart's pictures that are in
# the plugin. The props' models are in a release of their own: those on source/Props/props.list go into props/. Once after a clone. What's there already is
# left as it is.
#   tests\assets.ps1
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$source = Join-Path $root 'source'
Add-Type -AssemblyName System.IO.Compression.FileSystem

function Save-Asset([string] $folder, [string] $name, [IO.Stream] $from) {
    $to = Join-Path $source $folder $name
    if (Test-Path $to) { return }
    New-Item -ItemType Directory -Force (Split-Path $to) | Out-Null
    $file = [IO.File]::Create($to)
    try { $from.CopyTo($file) } finally { $file.Dispose() }
    $script:got[$folder]++
}

$got = [ordered]@{ Sounds = 0; LeashFiles = 0; HeartUi = 0 }
$zip = [IO.Compression.ZipFile]::OpenRead((Join-Path $root 'latest.zip'))
try {
    $dll = [IO.MemoryStream]::new()
    $packed = $zip.GetEntry('GrabbySlappy.dll').Open()
    try { $packed.CopyTo($dll) } finally { $packed.Dispose() }
} finally { $zip.Dispose() }

# (by the names GrabbySlappy.csproj gives them. The pictures of PropUi are in git and have the same beginning)
$plugin = [Reflection.Assembly]::Load($dll.ToArray())
foreach ($full in $plugin.GetManifestResourceNames()) {
    if ($full -notmatch '^GrabbySlappy\.(Sounds|Leash|Ui)\.(.+)$') { continue }
    $folder, $name = @{ Sounds = 'Sounds'; Leash = 'LeashFiles'; Ui = 'HeartUi' }[$Matches[1]], $Matches[2]
    if ($folder -eq 'HeartUi' -and (Test-Path (Join-Path $source 'PropUi' $name))) { continue }
    $from = $plugin.GetManifestResourceStream($full)
    try { Save-Asset $folder $name $from } finally { $from.Dispose() }
}

# (the plugin's own way of getting them is source/PropDownload.cs. Each is held against the list, as there)
$list = Get-Content (Join-Path $source 'Props\props.list')
$release = $list[1].Substring('release '.Length)
$props = Join-Path $root 'props'
New-Item -ItemType Directory -Force $props | Out-Null
$new = 0
foreach ($line in $list | Select-Object -Skip 2) {
    $type, $id, $size, $loose, $sha = $line.Split(' ')
    $to = Join-Path $props "${type}_$id.prop"
    if (Test-Path $to) { continue }
    Invoke-WebRequest "https://github.com/CandyAppleUwU/SlappyGrabby/releases/download/$release/${type}_$id.prop" -OutFile "$to.part"
    if ((Get-FileHash "$to.part" -Algorithm SHA256).Hash -ne $sha) { Remove-Item "$to.part"; throw "$type isn't what the list says" }
    Move-Item "$to.part" $to
    $new++
}
Write-Host "props: $($new ? "$new files written" : 'all there already')"
foreach ($folder in $got.Keys) { Write-Host "source\${folder}: $($got[$folder] ? "$($got[$folder]) files written" : 'all there already')" }
