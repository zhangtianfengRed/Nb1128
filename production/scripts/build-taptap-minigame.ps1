param(
    [ValidatePattern('^[a-zA-Z0-9_-]+$')]
    [string]$AppId,
    [string]$CdnUrl,
    [ValidatePattern('^\d+\.\d+\.\d+$')]
    [string]$Version = '1.0.0',
    [string]$UnityPath,
    [switch]$VerifySdk,
    [string]$RewardedAdUnitId = $env:NB_TAPTAP_REWARDED_AD_UNIT_ID,
    [string]$InterstitialAdUnitId = $env:NB_TAPTAP_INTERSTITIAL_AD_UNIT_ID,
    [string]$BannerAdUnitId = $env:NB_TAPTAP_BANNER_AD_UNIT_ID
)

$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
$project = Join-Path $repo 'Client'
$settingsPath = Join-Path $project 'ProjectSettings/ProjectSettings.asset'
$unityLock = Join-Path $project 'Temp/UnityLockfile'
if (Test-Path -LiteralPath $unityLock) {
    try {
        $lockProbe = [IO.File]::Open($unityLock, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::None)
        $lockProbe.Dispose()
    }
    catch [IO.FileNotFoundException] {
        # Unity closed after the existence check.
    }
    catch [IO.IOException] {
        throw 'Close the Client project in Unity before running this tool.'
    }
}
if (Test-Path -LiteralPath (Join-Path $project 'Assets/WX-WASM-SDK-V2')) {
    throw 'TapTap and the WeChat Unity SDK must be in separate projects.'
}
if (!$VerifySdk) {
    if (!$AppId) { $AppId = Read-Host 'TapTap mini-game AppID' }
    if ($AppId -notmatch '^[a-zA-Z0-9_-]+$') { throw 'Enter the mini-game AppID from the TapTap developer console.' }
    if (!$CdnUrl) { $CdnUrl = Read-Host 'Version-specific HTTPS CDN directory' }
    $uri = $null
    if (![Uri]::TryCreate($CdnUrl, [UriKind]::Absolute, [ref]$uri) -or
        $uri.Scheme -ne 'https' -or $uri.UserInfo -or $uri.Query -or $uri.Fragment) {
        throw 'Enter an HTTPS CDN directory URL without credentials, query parameters, or fragments.'
    }
    $CdnUrl = $uri.AbsoluteUri.TrimEnd('/') + '/'
}

$editorVersion = (Select-String -LiteralPath (Join-Path $project 'ProjectSettings/ProjectVersion.txt') -Pattern '^m_EditorVersion: (\S+)').Matches[0].Groups[1].Value
if (!$UnityPath) {
    $UnityPath = @(
        (Join-Path $env:ProgramFiles "Unity/Hub/Editor/$editorVersion/Editor/Unity.exe")
        'D:/unity/Editor/Unity.exe'
    ) | Where-Object { Test-Path -LiteralPath $_ -PathType Leaf } | Select-Object -First 1
}
if (!$UnityPath -or !(Test-Path -LiteralPath $UnityPath -PathType Leaf)) {
    throw "Unity $editorVersion was not found. Use -UnityPath to specify Unity.exe."
}
$UnityPath = (Resolve-Path -LiteralPath $UnityPath).Path
if (!(Test-Path -LiteralPath (Join-Path (Split-Path $UnityPath) 'Data/PlaybackEngines/WebGLSupport'))) {
    throw "Install Unity WebGL Build Support for $UnityPath."
}

$run = Join-Path $repo ('production/taptap-builds/' + $Version + '-' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
New-Item -ItemType Directory -Path $run | Out-Null
$log = Join-Path $run 'build.log'
$export = Join-Path $run 'export'
$method = if ($VerifySdk) { 'Verify' } else { 'Build' }
$env:NB_TAPTAP_APP_ID = $AppId
$env:NB_TAPTAP_CDN = $CdnUrl
$env:NB_TAPTAP_EXPORT = $export
$env:NB_TAPTAP_VERSION = $Version
$env:NB_TAPTAP_REWARDED_AD_UNIT_ID = $RewardedAdUnitId
$env:NB_TAPTAP_INTERSTITIAL_AD_UNIT_ID = $InterstitialAdUnitId
$env:NB_TAPTAP_BANNER_AD_UNIT_ID = $BannerAdUnitId

# Only replace the selected define lines. Unity and the exporter may persist other settings.
$definesPattern = [regex]'(?m)^(    (?:WebGL|Standalone): )([^\r\n]*)'
$blocked = @('DOUYIN_MINIGAME','TTSDK_MIX_ENGINE','WECHAT_MINIGAME','WEIXINMINIGAME')
$settings = [IO.File]::ReadAllText($settingsPath)
$originalDefines = @{}
$definesSectionPattern = [regex]'(?ms)^  scriptingDefineSymbols:\s*\r?\n.*?(?=^  \S|\z)'
$buildSettings = $definesSectionPattern.Replace($settings, [Text.RegularExpressions.MatchEvaluator]{
    param($section)
    $definesPattern.Replace($section.Value, [Text.RegularExpressions.MatchEvaluator]{
        param($entry)
        $key = $entry.Groups[1].Value
        $originalDefines[$key] = $entry.Groups[2].Value
        $key + (($entry.Groups[2].Value.Split(';') | Where-Object { $_ -notin $blocked }) -join ';')
    })
})
if (!$originalDefines.ContainsKey('    WebGL: ')) {
    throw 'Unity WebGL scripting defines could not be located.'
}

$buildArgs = @(
    '-batchmode', '-nographics', '-quit', '-projectPath', ('"' + $project + '"'),
    '-buildTarget', 'WebGL', '-executeMethod', "BuildTool.Entry.TapTapMiniGameBuild.$method",
    '-logFile', ('"' + $log + '"')
)
try {
    if ($buildSettings -cne $settings) {
        [IO.File]::WriteAllText($settingsPath, $buildSettings)
    }
    Write-Host "TapTap $method. Log: $log"
    $process = Start-Process -FilePath $UnityPath -ArgumentList $buildArgs -WindowStyle Hidden -Wait -PassThru
    if ($process.ExitCode -ne 0) {
        throw "Unity exited with code $($process.ExitCode). See $log."
    }
}
finally {
    if ($buildSettings -cne $settings) {
        $after = [IO.File]::ReadAllText($settingsPath)
        $restored = $definesSectionPattern.Replace($after, [Text.RegularExpressions.MatchEvaluator]{
            param($section)
            $definesPattern.Replace($section.Value, [Text.RegularExpressions.MatchEvaluator]{
                param($entry)
                $key = $entry.Groups[1].Value
                if ($originalDefines.ContainsKey($key)) { return $key + $originalDefines[$key] }
                return $entry.Value
            })
        })
        [IO.File]::WriteAllText($settingsPath, $restored)
    }
}

if ($VerifySdk) {
    if (!(Select-String -LiteralPath $log -SimpleMatch '[TapTapMiniGame][VERIFIED]' -Quiet)) {
        throw "TapTap SDK verification did not complete. See $log."
    }
    Write-Host "TapTap SDK verified. See $log."
    exit 0
}

Add-Type -AssemblyName System.IO.Compression.FileSystem
foreach ($name in @('game.zip', 'game_wasm_split.zip')) {
    $zipPath = Join-Path $export $name
    $zip = [IO.Compression.ZipFile]::OpenRead($zipPath)
    try {
        $manifest = $zip.Entries | Where-Object { $_.Name -eq 'game.json' } | Select-Object -First 1
        if (!$manifest -or !$manifest.Length) { throw "$name does not contain a game.json." }
        $entry = $zip.Entries | Where-Object { $_.Name -eq 'game.js' } | Select-Object -First 1
        if (!$entry -or !$entry.Length) { throw "$name does not contain a game.js." }
        $reader = [IO.StreamReader]::new($manifest.Open())
        try { $game = $reader.ReadToEnd() | ConvertFrom-Json }
        finally { $reader.Dispose() }
        $expectsSplit = $name -eq 'game_wasm_split.zip'
        if (!$game.convertToolVersion -or $game.isWasmSplitSupport -ne $expectsSplit) {
            throw "$name has an invalid TapTap exporter manifest."
        }
    }
    finally { $zip.Dispose() }
}
$webgl = Join-Path $export 'webgl'
$entryData = Get-ChildItem -LiteralPath $webgl -File | Where-Object { $_.Name -match '(?:^|\.)webgl\.data\.unityweb\.bin\.(br|txt)$' -and $_.Length -gt 0 }
if (!$entryData) { throw "The TapTap CDN initial data file is missing from $webgl." }
$catalogPath = Join-Path $webgl 'StreamingAssets/aa/catalog.json'
$catalog = Get-Content -LiteralPath $catalogPath -Raw | ConvertFrom-Json
$prefix = '{UnityEngine.AddressableAssets.Addressables.RuntimePath}/'
$bundles = @($catalog.m_InternalIds | Where-Object { $_ -match '\.bundle$' })
if ($bundles.Count -eq 0) { throw "No Addressables bundles were recorded in $catalogPath." }
foreach ($id in $bundles) {
    if (!$id.StartsWith($prefix, 'Ordinal')) { throw "Unexpected Addressables bundle reference: $id" }
    $file = Join-Path (Split-Path $catalogPath) $id.Substring($prefix.Length)
    if ((Get-Item -LiteralPath $file).Length -le 0) { throw "Empty Addressables bundle: $file" }
}
Write-Host "TapTap ZIPs and $($bundles.Count) CDN resource bundles validated: $export"
Write-Host "CDN directory: $CdnUrl"
