$ErrorActionPreference = 'Stop'
$root = 'E:\numberBattle'
$backupRoot = Join-Path $root 'production/reports/mcp-repair-20260920/content-baseline'
$paths = @(
 'Client/Assets/Resources/Ref/tb_guide_ref.json',
 'Client/Assets/Resources/Ref/tb_affix_ref.json',
 'Client/Assets/Resources/Ref/tb_sound_ref.json',
 'xls(1)/xls/Guide.xlsx','xls(1)/xls/Affix.xlsx','xls(1)/xls/Sound.xlsx',
 'Client/Assets/Src/Game/Modules/Com/Sound/SoundMgr.cs',
 'Client/Assets/Src/Game/Modules/Com/UI/View/DouyinSidebarTaskView.cs',
 'Client/Assets/Src/Game/Modules/Com/UI/View/NaoSidebarBranding.cs',
 'Client/Assets/Resources/Prefab/Com/UI/DouyinSidebarTaskUI.prefab',
 'Client/Assets/AddressableAssetsData/AssetGroups/Audio.asset'
)
$records = foreach ($relative in $paths) {
 $source = Join-Path $root $relative
 $dest = Join-Path $backupRoot $relative
 if (Test-Path -LiteralPath $dest) { throw "Baseline already exists: $dest" }
 New-Item -ItemType Directory -Force (Split-Path $dest) | Out-Null
 Copy-Item -LiteralPath $source -Destination $dest
 [pscustomobject]@{path=$relative;sha256=(Get-FileHash -LiteralPath $source -Algorithm SHA256).Hash;bytes=(Get-Item -LiteralPath $source).Length}
}
$records | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $backupRoot 'manifest.json') -Encoding utf8
