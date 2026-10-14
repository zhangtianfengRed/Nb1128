param([string]$Method='resources/read',[string]$Params='{}',[string]$Label='response')
$ErrorActionPreference='Stop'
$headers=@{Accept='application/json, text/event-stream';'Mcp-Session-Id'='e66e205e07c14c6ea6638543e0199261'}
$body=@{jsonrpc='2.0';id=([DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds());method=$Method;params=($Params|ConvertFrom-Json)}|ConvertTo-Json -Depth 40 -Compress
$raw=(Invoke-WebRequest http://127.0.0.1:8080/mcp -Method Post -Headers $headers -ContentType 'application/json; charset=utf-8' -Body ([Text.Encoding]::UTF8.GetBytes($body)) -TimeoutSec 55).Content
$entries=@($raw -split "`n" | Where-Object {$_ -like 'data:*'} | ForEach-Object {$_.Substring(6)|ConvertFrom-Json})
$result=$entries | Where-Object {$null -ne $_.id} | Select-Object -Last 1
$stamp=Get-Date -Format 'yyyyMMdd-HHmmss-fff'
$artifact=Join-Path $PSScriptRoot ($stamp+'-'+$Label+'.json')
$result|ConvertTo-Json -Depth 80|Out-File -LiteralPath $artifact -Encoding utf8
Write-Output "Evidence: $artifact"
if($result.result.contents){foreach($item in $result.result.contents){$item.text}}
elseif($result.result.content){foreach($item in $result.result.content){if($item.type -eq 'text'){$item.text}}}
else{$result|ConvertTo-Json -Depth 40 -Compress}
