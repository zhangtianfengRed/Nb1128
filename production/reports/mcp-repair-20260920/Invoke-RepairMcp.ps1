param([string]$Method='resources/read',[string]$Params='{}',[string]$Label='response')
$ErrorActionPreference='Stop'
$endpoint='http://127.0.0.1:8080/mcp'
$sessionFile=Join-Path $PSScriptRoot 'mcp-session.json'

function New-RepairSession {
    $hello=@{jsonrpc='2.0';id=1;method='initialize';params=@{protocolVersion='2024-11-05';capabilities=@{};clientInfo=@{name='mcp-repair-20260920';version='1.0'}}}|ConvertTo-Json -Depth 8 -Compress
    $response=Invoke-WebRequest $endpoint -Method Post -Headers @{Accept='application/json, text/event-stream'} -ContentType 'application/json' -Body $hello -TimeoutSec 55
    $sessionId=@($response.Headers['mcp-session-id'])[0]
    if([string]::IsNullOrWhiteSpace($sessionId)){throw 'MCP handshake did not return a session'}
    $notifyHeaders=@{Accept='application/json, text/event-stream';'Mcp-Session-Id'=$sessionId}
    $null=Invoke-WebRequest $endpoint -Method Post -Headers $notifyHeaders -ContentType 'application/json' -Body '{"jsonrpc":"2.0","method":"notifications/initialized"}' -TimeoutSec 55
    @{session=$sessionId;created=(Get-Date).ToString('o')}|ConvertTo-Json|Out-File -LiteralPath $sessionFile -Encoding utf8
    return $sessionId
}

$session=if(Test-Path -LiteralPath $sessionFile){(Get-Content -LiteralPath $sessionFile -Raw|ConvertFrom-Json).session}else{New-RepairSession}
$body=@{jsonrpc='2.0';id=([DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds());method=$Method;params=($Params|ConvertFrom-Json)}|ConvertTo-Json -Depth 40 -Compress
for($attempt=0;$attempt -lt 2;$attempt++){
    try {
        $headers=@{Accept='application/json, text/event-stream';'Mcp-Session-Id'=$session}
        $raw=(Invoke-WebRequest $endpoint -Method Post -Headers $headers -ContentType 'application/json; charset=utf-8' -Body ([Text.Encoding]::UTF8.GetBytes($body)) -TimeoutSec 55).Content
        break
    } catch {
        if($attempt -eq 0 -and $_.Exception.Response -and [int]$_.Exception.Response.StatusCode -eq 404){
            $session=New-RepairSession
        } else {throw}
    }
}
$entries=@($raw -split "`n"|Where-Object {$_ -like 'data:*'}|ForEach-Object {$_.Substring(6)|ConvertFrom-Json})
$result=$entries|Where-Object {$null -ne $_.id}|Select-Object -Last 1
if($null -eq $result){throw 'MCP response has no JSON-RPC result'}
$artifact=Join-Path $PSScriptRoot ((Get-Date -Format 'yyyyMMdd-HHmmss-fff')+'-'+$Label+'.json')
$result|ConvertTo-Json -Depth 80|Out-File -LiteralPath $artifact -Encoding utf8
Write-Output "Evidence: $artifact"
if($result.result.contents){foreach($item in $result.result.contents){$item.text}}
elseif($result.result.content){foreach($item in $result.result.content){if($item.type -eq 'text'){$item.text}}}
else{$result|ConvertTo-Json -Depth 40 -Compress}
