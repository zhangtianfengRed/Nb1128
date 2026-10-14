param([int]$TargetProcessId = 35428, [int]$DurationMinutes = 20)
$ErrorActionPreference = 'Stop'
$runStart = Get-Date
$runEnd = $runStart.AddMinutes($DurationMinutes)
$samples = [System.Collections.Generic.List[object]]::new()
$outputPath = Join-Path $PSScriptRoot ('process-samples-' + $runStart.ToString('yyyyMMdd-HHmmss') + '.json')
do {
    $sampleTime = Get-Date
    $unityProcess = Get-Process -Id $TargetProcessId -ErrorAction SilentlyContinue
    if ($null -eq $unityProcess) {
        $samples.Add([pscustomobject]@{ Time=$sampleTime.ToString('o'); ProcessId=$TargetProcessId; Exists=$false })
        $samples | ConvertTo-Json -Depth 5 | Out-File -LiteralPath $outputPath -Encoding utf8
        Write-Output ('PROCESS_EXITED ' + $sampleTime.ToString('o'))
        break
    }
    $sample = [pscustomobject]@{
        Time=$sampleTime.ToString('o'); ProcessId=$TargetProcessId; Exists=$true
        Responding=$unityProcess.Responding; WorkingSetBytes=$unityProcess.WorkingSet64
        PrivateBytes=$unityProcess.PrivateMemorySize64; CpuSeconds=$unityProcess.CPU
        Handles=$unityProcess.HandleCount; ThreadCount=$unityProcess.Threads.Count
    }
    $samples.Add($sample)
    $samples | ConvertTo-Json -Depth 5 | Out-File -LiteralPath $outputPath -Encoding utf8
    Write-Output ($sample | ConvertTo-Json -Compress)
    if ((Get-Date) -ge $runEnd) { break }
    Start-Sleep -Seconds 55
} while ($true)
Write-Output ('EVIDENCE ' + $outputPath)
