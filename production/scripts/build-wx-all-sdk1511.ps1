param([Parameter(Mandatory=$true)][ValidateSet('Cuipi','Xiaobing','Bubu','Xbgj','Tianqiong','Gongcheng','Dingfeng','Shilian')][string]$Product,[switch]$ResumeRequiresRestart)
$ErrorActionPreference='Stop'
$workspace='D:/numberBattle'
$entries=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'wx-all-sdk1511-release.json') -Raw | ConvertFrom-Json
$entry=$entries.$Product
$envName=$entry.Env
if($entry.source -and [string]::IsNullOrWhiteSpace([Environment]::GetEnvironmentVariable($envName,'Process'))){throw 'Own-product DataNexus process environment is required'}
$vendorHash=(Get-FileHash -LiteralPath "$workspace/Client/ThirdParty/TencentAdsSDK/index.umd.js" -Algorithm SHA256).Hash
if($vendorHash -ne '1FE7452DAB04C7B26337983022261A92346D9318C5AE29545B7317C50434061F'){throw 'Official SDK hash mismatch'}
$log="$workspace/production/temp/$($Product.ToLowerInvariant())-sdk1511-build.log"
$steps=if($Product -in @('Xiaobing','Cuipi')){'Init,PlayerBuild,UmengInject,TencentAdsInject,AddressablesBuild,PostProcess'}else{'Init,PlayerBuild,TencentAdsInject,AddressablesBuild,PostProcess'}
$argsList=@('-batchmode','-nographics','-projectPath',"$workspace/Client",'-executeMethod','BuildTool.Entry.BuildEntry.Build',
 '-configPath',"Assets/Editor/BuildTool/Configs/BuildToolConfig_WX_$Product.asset",'-buildVersion',$entry.Version,
 '-outputRoot',"BuildOutput$($entry.Suffix)",'-addressablesBuildPath',"BuildArtifacts$($entry.Suffix)/ServerData",
 '-wechatProjectOutputDir',"WXProj$($entry.Suffix)",'-steps',$steps,
 '-uploadToPlatform','false','-logFile',$log)
# New outputs must not already exist. BuildTool Init can clear its output root.
foreach($dir in @("BuildOutput$($entry.Suffix)","BuildArtifacts$($entry.Suffix)","WXProj$($entry.Suffix)")){
 if(Test-Path -LiteralPath "$workspace/Client/$dir"){
  $canResume=$false
  if($ResumeRequiresRestart -and $dir -eq "BuildArtifacts$($entry.Suffix)" -and
     @(Get-ChildItem -LiteralPath "$workspace/Client/$dir" -Recurse -Force -File).Count -eq 0){
   $resumeManifest=Get-Content -LiteralPath "$workspace/Client/BuildOutput$($entry.Suffix)/build-manifest.json" -Raw | ConvertFrom-Json
   $canResume=$resumeManifest.result -eq 'RequiresRestart' -and $resumeManifest.buildVersion -eq $entry.Version -and $resumeManifest.targetPlatform -eq 'WeChat'
  }
  if($ResumeRequiresRestart -and $dir -eq "BuildOutput$($entry.Suffix)"){
   $manifestPath="$workspace/Client/$dir/build-manifest.json"
   $files=@(Get-ChildItem -LiteralPath "$workspace/Client/$dir" -Recurse -Force -File)
   if($files.Count -eq 1 -and $files[0].FullName -eq [IO.Path]::GetFullPath($manifestPath)){
    $manifest=Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
    $canResume=$manifest.result -eq 'RequiresRestart' -and $manifest.buildVersion -eq $entry.Version -and $manifest.targetPlatform -eq 'WeChat'
   }
  }
  if(!$canResume){throw "Output already exists: $dir; inspect before rebuilding"}
 }
}
$process=Start-Process -FilePath 'C:/Program Files/Unity/Hub/Editor/2022.3.52f1c1/Editor/Unity.exe' -ArgumentList $argsList -WindowStyle Hidden -PassThru
Write-Output "$Product build started PID=$($process.Id), log=$log"
