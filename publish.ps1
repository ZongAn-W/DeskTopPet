$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot 'src/DesktopPet/DesktopPet.csproj'
$output = Join-Path $PSScriptRoot 'publish/win-x64-current'
dotnet publish $project -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o $output
if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE"
}
$videoSource = Join-Path $PSScriptRoot 'videos'
$videoDestination = Join-Path $output 'Assets/Video'
New-Item -ItemType Directory -Force -Path $videoDestination | Out-Null

# Only the clips referenced by VideoClipCatalog are runtime assets. The other clips in videos/
# belong to the retired sprite pipeline and must not be copied into the distribution.
$runtimeClips = 'appear.mov', 'disappear.mov', 'idle-blink.mov', 'sigh.mov'
foreach ($clip in $runtimeClips) {
    $source = Join-Path $videoSource $clip
    if (-not (Test-Path -LiteralPath $source -PathType Leaf)) {
        throw "Missing runtime video asset: $source"
    }
    Copy-Item -LiteralPath $source -Destination (Join-Path $videoDestination $clip) -Force
}

# Earlier versions copied every *.mov file. Prune those builds' unused top-level clips so an
# existing publish directory converges to the same lean layout.
$obsoleteClips = 'stand-right.mov', 'turn-right.mov', 'turn.mov', 'walk-loop.mov',
    'walk-right.mov', 'walk-start.mov', 'walk-stop.mov'
foreach ($clip in $obsoleteClips) {
    $stale = Join-Path $videoDestination $clip
    if (Test-Path -LiteralPath $stale -PathType Leaf) {
        Remove-Item -LiteralPath $stale -Force
    }
}
$leftWalkSource = Join-Path $PSScriptRoot 'src/DesktopPet/Assets/Video/LeftWalk'
$leftWalkDestination = Join-Path $videoDestination 'LeftWalk'
if (Test-Path $leftWalkSource) {
    New-Item -ItemType Directory -Force -Path $leftWalkDestination | Out-Null
    Get-ChildItem -LiteralPath $leftWalkSource -Filter *.mov -File | Copy-Item -Destination $leftWalkDestination -Force
}
$ffmpegSource = Join-Path $PSScriptRoot 'tools/ffmpeg.exe'
if (Test-Path $ffmpegSource) {
    New-Item -ItemType Directory -Force -Path $videoDestination | Out-Null
    Copy-Item -LiteralPath $ffmpegSource -Destination (Join-Path $videoDestination 'ffmpeg.exe') -Force
}
Write-Host "Published self-contained Windows x64 build to $output"
