param(
    [ValidatePattern('^(?!(?:CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])(?:\.|$))[A-Za-z0-9](?:[A-Za-z0-9._-]{0,62}[A-Za-z0-9_-])?$')]
    [string]$Version = ('browser-' + (Get-Date -Format 'yyyyMMdd-HHmmss')),
    [string]$OutputRoot,
    [string]$UnityPath
)

$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
$project = Join-Path $repo 'Client'
if (!$OutputRoot) {
    $OutputRoot = Join-Path $repo 'production/webgl-builds'
}
if (![IO.Path]::IsPathRooted($OutputRoot)) {
    $OutputRoot = Join-Path $repo $OutputRoot
}
$output = [IO.Path]::GetFullPath($OutputRoot)
$projectPrefix = $project.TrimEnd('\') + '\'
if ($output.Equals($project, 'OrdinalIgnoreCase') -or $output.StartsWith($projectPrefix, 'OrdinalIgnoreCase')) {
    throw 'Choose an output directory outside Client so BuildTool cannot clean existing builds.'
}

$editorVersion = (Select-String -LiteralPath (Join-Path $project 'ProjectSettings/ProjectVersion.txt') -Pattern '^m_EditorVersion: (\S+)').Matches[0].Groups[1].Value
if (!$UnityPath) {
    $UnityPath = @(
        (Join-Path $env:ProgramFiles "Unity/Hub/Editor/$editorVersion/Editor/Unity.exe")
        'D:/unity/Editor/Unity.exe'
    ) | Where-Object { Test-Path -LiteralPath $_ -PathType Leaf } | Select-Object -First 1
}
if (!$UnityPath -or !(Test-Path -LiteralPath $UnityPath -PathType Leaf)) {
    throw "Unity $editorVersion was not found. Pass -UnityPath with the full path to Unity.exe."
}
$UnityPath = (Resolve-Path -LiteralPath $UnityPath).Path
if (!(Test-Path -LiteralPath (Join-Path (Split-Path $UnityPath) 'Data/PlaybackEngines/WebGLSupport'))) {
    throw "Install WebGL Build Support for $UnityPath."
}

$run = Join-Path $output $Version
New-Item -ItemType Directory -Path $output -Force | Out-Null
if (Test-Path -LiteralPath $run) {
    throw "An output already exists at $run. Choose a different -Version."
}
New-Item -ItemType Directory -Path $run | Out-Null
$player = Join-Path $run 'player'
$staging = Join-Path $run 'addressables'
$log = Join-Path $run 'build.log'
$buildArgs = @(
    '-batchmode', '-nographics', '-quit', '-projectPath', ('"' + $project + '"'),
    '-buildTarget', 'WebGL', '-executeMethod', 'BuildTool.Entry.BuildEntry.Build',
    '-configPath', 'Assets/Editor/BuildTool/Configs/BuildToolConfig_WX_Xiaobing.asset',
    '-targetPlatform', 'WebGL', '-buildVersion', $Version, '-cdnProvider', 'None',
    '-addressablesLoadMode', 'Builtin', '-steps', 'Init,AddressablesBuild,PlayerBuild,PostProcess',
    '-uploadToPlatform', 'false', '-outputRoot', ('"' + $player + '"'),
    '-addressablesBuildPath', ('"' + $staging + '"'), '-logFile', ('"' + $log + '"')
)
Write-Host "Building $Version. Log: $log"
$process = Start-Process -FilePath $UnityPath -ArgumentList $buildArgs -WindowStyle Hidden -Wait -PassThru
if ($process.ExitCode -ne 0) {
    if ((Test-Path -LiteralPath $log) -and
        (Select-String -LiteralPath $log -Pattern 'another Unity instance|multiple Unity instances|project is already open' -Quiet)) {
        Write-Error "This Unity project is already open. Close the Client project in Unity and retry with a new version. See $log." -ErrorAction Continue
        exit $process.ExitCode
    }
    Write-Error "Unity exited with code $($process.ExitCode). See $log." -ErrorAction Continue
    exit $process.ExitCode
}
if (!(Select-String -LiteralPath $log -SimpleMatch '[BuildTool][SUCCESS]' -Quiet)) {
    throw "BuildTool did not report success. See $log."
}

$package = Join-Path $player "WebGL/$Version"
$html = Get-Content -LiteralPath (Join-Path $package 'index.html') -Raw
$references = @([regex]::Matches($html, '"(Build/[^"]+)"') | ForEach-Object { $_.Groups[1].Value })
if ($html -notmatch '100dvh' -or !($references | Where-Object { $_ -match '\.wasm(?:[.][a-z0-9]+)?$' })) {
    throw "The portrait template or Wasm reference is missing. See $log."
}
foreach ($file in $references) {
    if ((Get-Item -LiteralPath (Join-Path $package $file)).Length -le 0) {
        throw "An empty player file was generated: $file"
    }
}
$aa = Join-Path $package 'StreamingAssets/aa'
$settings = Get-Content -LiteralPath (Join-Path $aa 'settings.json') -Raw | ConvertFrom-Json
$catalog = Get-Content -LiteralPath (Join-Path $aa 'catalog.json') -Raw | ConvertFrom-Json
$runtimePrefix = '{UnityEngine.AddressableAssets.Addressables.RuntimePath}/'
$bundleIds = @($catalog.m_InternalIds | Where-Object { $_ -match '\.bundle$' })
if ($settings.m_buildTarget -ne 'WebGL' -or $bundleIds.Count -eq 0) {
    throw "The package has no valid WebGL Addressables manifest. See $log."
}
foreach ($id in $bundleIds) {
    if (!$id.StartsWith($runtimePrefix, 'Ordinal')) {
        throw "Expected a same-origin Addressables bundle: $id"
    }
    $bundle = Join-Path $aa $id.Substring($runtimePrefix.Length)
    if ((Get-Item -LiteralPath $bundle).Length -le 0) {
        throw "An empty Addressables bundle was generated: $bundle"
    }
}

Write-Host "Validated $($references.Count) player files and $($bundleIds.Count) Addressables bundles."
Write-Host "Upload this entire folder to your CDN: $package"
Write-Host "Entry page: $(Join-Path $package 'index.html')"
