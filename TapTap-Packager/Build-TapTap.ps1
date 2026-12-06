param(
    [string]$RepoPath,
    [string]$UnityPath,
    [switch]$Preview,
    [string]$RewardedAdUnitId = $env:NB_TAPTAP_REWARDED_AD_UNIT_ID,
    [string]$BannerAdUnitId = $env:NB_TAPTAP_BANNER_AD_UNIT_ID,
    [string]$InterstitialAdUnitId = $env:NB_TAPTAP_INTERSTITIAL_AD_UNIT_ID,
    [switch]$TestAds
)

$ErrorActionPreference = 'Stop'
if ($TestAds) {
    if (!$PSBoundParameters.ContainsKey('RewardedAdUnitId')) { $RewardedAdUnitId = '1081572' }
    if (!$PSBoundParameters.ContainsKey('BannerAdUnitId')) { $BannerAdUnitId = '1081574' }
}
$appId = '1104159'
$cdnRoot = "https://gamecasual.redtianfeng.xyz/xiaobingclg2026/taptap/$appId"
$releasedVersion = [version]'1.0.1'
if (!$RepoPath) {
    $RepoPath = Split-Path -Parent $PSScriptRoot
}
$repo = (Resolve-Path -LiteralPath $RepoPath).Path
$builder = Join-Path $repo 'production\scripts\build-taptap-minigame.ps1'
$buildRoot = Join-Path $repo 'production\taptap-builds'
$releaseRoot = Join-Path $PSScriptRoot 'Releases'
$versionFile = Join-Path $buildRoot ".auto-$appId.version"

if (!(Test-Path -LiteralPath $builder -PathType Leaf)) {
    throw "TapTap project build script not found: $builder"
}

function Get-NextReleaseVersion {
    $latest = $releasedVersion
    if (Test-Path -LiteralPath $versionFile -PathType Leaf) {
        $saved = [version]([IO.File]::ReadAllText($versionFile).Trim())
        if ($saved -gt $latest) { $latest = $saved }
    }
    if (Test-Path -LiteralPath $releaseRoot -PathType Container) {
        foreach ($folder in (Get-ChildItem -LiteralPath $releaseRoot -Directory)) {
            if ($folder.Name -match '^taptap-1104159-(\d+\.\d+\.\d+)$') {
                $candidate = [version]$Matches[1]
                if ($candidate -gt $latest) { $latest = $candidate }
            }
        }
    }
    return '{0}.{1}.{2}' -f $latest.Major, $latest.Minor, ($latest.Build + 1)
}

$buildLock = $null
$staging = $null
try {
    if (!$Preview) {
        New-Item -ItemType Directory -Path $buildRoot -Force | Out-Null
        $lockPath = Join-Path $buildRoot ".auto-$appId.lock"
        try {
            $buildLock = [IO.File]::Open($lockPath, 'OpenOrCreate', 'ReadWrite', 'None')
        }
        catch [IO.IOException] {
            throw 'Could not acquire the TapTap build lock. Check for another running build and try again.'
        }
    }

    $version = Get-NextReleaseVersion
    $uploadName = 'v{0}-{1}' -f $version, (Get-Date -Format 'yyyyMMdd')
    $cdnUrl = "$cdnRoot/$uploadName/"
    $destination = Join-Path $releaseRoot "taptap-$appId-$version"
    Write-Host "App ID: $appId | Version: $version"
    Write-Host "Output: $destination"
    Write-Host "CDN URL: $cdnUrl"
    if ($TestAds) { Write-Host "Test ad units: rewarded=$RewardedAdUnitId, banner=$BannerAdUnitId" }
    if ($Preview) { return }

    $previous = @(Get-ChildItem -LiteralPath $buildRoot -Directory -Filter "$version-*" |
        Select-Object -ExpandProperty FullName)
    $buildArgs = @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', $builder,
        '-AppId', $appId, '-CdnUrl', $cdnUrl, '-Version', $version)
    if ($UnityPath) { $buildArgs += @('-UnityPath', $UnityPath) }
    if ($RewardedAdUnitId) { $buildArgs += @('-RewardedAdUnitId', $RewardedAdUnitId) }
    if ($BannerAdUnitId) { $buildArgs += @('-BannerAdUnitId', $BannerAdUnitId) }
    if ($InterstitialAdUnitId) { $buildArgs += @('-InterstitialAdUnitId', $InterstitialAdUnitId) }
    & powershell.exe @buildArgs
    if ($LASTEXITCODE -ne 0) { throw "TapTap build failed. Check the build log printed above." }

    $runs = @(Get-ChildItem -LiteralPath $buildRoot -Directory -Filter "$version-*" |
        Where-Object { $_.FullName -notin $previous })
    if ($runs.Count -ne 1) { throw "Expected one new build directory for $version, found $($runs.Count)." }
    $export = Join-Path $runs[0].FullName 'export'
    $webgl = Join-Path $export 'webgl'
    $startup = @(Get-ChildItem -LiteralPath $webgl -File |
        Where-Object { $_.Name -match '\.webgl\.data\.unityweb\.bin\.(br|txt)$' -and $_.Length -gt 0 })
    if ($startup.Count -eq 0) { throw "No CDN startup data found in $webgl." }
    $streaming = Join-Path $webgl 'StreamingAssets'
    if (!(Test-Path -LiteralPath (Join-Path $streaming 'aa\catalog.json') -PathType Leaf)) {
        throw 'No Addressables catalog found in the CDN export.'
    }

    New-Item -ItemType Directory -Path $releaseRoot -Force | Out-Null
    $staging = Join-Path $releaseRoot ('.staging-' + [guid]::NewGuid().ToString('N'))
    $packages = Join-Path $staging 'packages'
    $resources = Join-Path $staging "cdn\$uploadName"
    New-Item -ItemType Directory -Path $packages, $resources | Out-Null
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    foreach ($name in @('game.zip', 'game_wasm_split.zip')) {
        $packagePath = Join-Path $export $name
        $zip = [IO.Compression.ZipFile]::OpenRead($packagePath)
        try {
            $entry = $zip.Entries | Where-Object Name -eq 'game.js' | Select-Object -First 1
            if (!$entry) { throw "$name is missing game.js." }
            $reader = [IO.StreamReader]::new($entry.Open())
            try { $config = $reader.ReadToEnd() }
            finally { $reader.Dispose() }
            if (!$config.Contains($cdnUrl.TrimEnd('/')) -or $config -notmatch "APPID\s*:\s*['""]$appId['""]") {
                throw "$name does not reference the expected App ID and CDN URL."
            }
        }
        finally { $zip.Dispose() }
        Copy-Item -LiteralPath $packagePath -Destination $packages
    }
    foreach ($file in $startup) { Copy-Item -LiteralPath $file.FullName -Destination $resources }
    Copy-Item -LiteralPath $streaming -Destination $resources -Recurse
    $assets = Join-Path $webgl 'Assets'
    if (Test-Path -LiteralPath $assets -PathType Container) {
        Copy-Item -LiteralPath $assets -Destination $resources -Recurse
    }
    [IO.Directory]::Move($staging, $destination)
    $staging = $null
    $pendingVersion = "$versionFile.pending"
    [IO.File]::WriteAllText($pendingVersion, $version)
    if ([IO.File]::Exists($versionFile)) {
        $versionBackup = "$versionFile.previous"
        [IO.File]::Replace($pendingVersion, $versionFile, $versionBackup)
    }
    else {
        [IO.File]::Move($pendingVersion, $versionFile)
    }
    Write-Host "TapTap ZIPs: $(Join-Path $destination 'packages')"
    Write-Host "Upload this whole folder to the CDN: $(Join-Path $destination "cdn\$uploadName")"
}
finally {
    if ($staging -and (Test-Path -LiteralPath $staging -PathType Container)) {
        $resolved = (Resolve-Path -LiteralPath $staging).Path
        $parent = (Resolve-Path -LiteralPath $releaseRoot).Path
        if ((Split-Path -Parent $resolved) -eq $parent -and (Split-Path -Leaf $resolved) -match '^\.staging-[0-9a-f]{32}$') {
            Remove-Item -LiteralPath $resolved -Recurse -Force
        }
    }
    if ($buildLock) { $buildLock.Dispose() }
}
