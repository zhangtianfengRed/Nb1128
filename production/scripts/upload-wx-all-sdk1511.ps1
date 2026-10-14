param(
 [Parameter(Mandatory=$true)][ValidateSet('Xiaobing','Cuipi','Bubu','Xbgj','Tianqiong','Gongcheng','Dingfeng','Shilian','Yiqichong','Zhenqian','Shouxin')][string]$Product,
 [Parameter(Mandatory=$true)][ValidateSet('CDN','Platform')][string]$Phase,
 [string]$PrivateKeyPath
)
$ErrorActionPreference='Stop'
$workspace=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$entries=[IO.File]::ReadAllText((Join-Path $PSScriptRoot 'wx-all-sdk1511-release.json'),[Text.Encoding]::UTF8) | ConvertFrom-Json
$entry=$entries.$Product
$gate=Join-Path $PSScriptRoot 'wx-all-sdk1511-cdn-gate.cjs'
if($Phase -eq 'CDN'){
 if([string]::IsNullOrWhiteSpace($env:WECHAT_STATIC2_OSS_ACCESS_KEY_ID) -or [string]::IsNullOrWhiteSpace($env:WECHAT_STATIC2_OSS_ACCESS_KEY_SECRET)){
  throw 'Explicit authorized static2 OSS environment required; no generic/CSV fallback.'
 }
 & node $gate $Product upload
 if($LASTEXITCODE -ne 0){throw 'CDN upload/integrity gate failed'}
}else{
 & node $gate $Product verify
 if($LASTEXITCODE -ne 0){throw 'CDN integrity gate failed; no platform upload'}
 if([string]::IsNullOrWhiteSpace($PrivateKeyPath) -or [IO.Path]::GetFileName($PrivateKeyPath) -ne ('private.'+$entry.appid+'.key')){throw 'Explicit matching product private key path required'}
 if(!(Test-Path -LiteralPath $PrivateKeyPath -PathType Leaf)){throw 'Product upload private key absent'}
 $oldNodePath=$env:NODE_PATH
 try{
  $env:NODE_PATH=Join-Path $workspace 'Client/UserSettings/BuildTool/WeChatCi/upload-runtime/node_modules'
  $description=if($entry.source){$entry.name+'：SDK 1.5.11 更新'}else{$entry.name+'：最新微信版本，独立配置'}
  & node (Join-Path $workspace 'Client/Assets/Editor/BuildTool/Editor/WeChatMiniprogramCiUploader.js') --appid $entry.appid --projectPath (Join-Path $workspace ('Client/WXProj'+$entry.suffix+'/minigame')) --privateKeyPath $PrivateKeyPath --version $entry.version --desc $description --robot 12 --type miniGame --es6 1
  if($LASTEXITCODE -ne 0){throw 'WeChat platform upload failed'}
 }finally{$env:NODE_PATH=$oldNodePath}
}
