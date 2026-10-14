param()
$ErrorActionPreference = 'Stop'
$evidenceFiles = Get-ChildItem -LiteralPath $PSScriptRoot -File | Where-Object {
    $_.Extension -in '.png','.json','.data' -and $_.Name -notlike '*manifest*'
}
$manifestRows = @($evidenceFiles | Sort-Object Name | ForEach-Object {
    $evidenceFile = $_
    $jsonValid = $null
    if ($evidenceFile.Extension -eq '.json') {
        try {
            $rawJson = Get-Content -LiteralPath $evidenceFile.FullName -Raw
            if ([string]::IsNullOrWhiteSpace($rawJson)) { throw 'Empty JSON' }
            $null = $rawJson | ConvertFrom-Json
            $jsonValid = $true
        } catch { $jsonValid = $false }
    }
    [pscustomobject]@{
        Name = $evidenceFile.Name
        Bytes = $evidenceFile.Length
        LastWriteTime = $evidenceFile.LastWriteTime.ToString('o')
        SHA256 = (Get-FileHash -LiteralPath $evidenceFile.FullName -Algorithm SHA256).Hash
        JsonValid = $jsonValid
    }
})
$manifest = [pscustomobject]@{
    GeneratedAt = (Get-Date).ToString('o')
    Status = 'Snapshot; running sample files may change; regenerate at closeout'
    Files = $manifestRows
}
$manifest | ConvertTo-Json -Depth 5 | Out-File -LiteralPath (Join-Path $PSScriptRoot 'evidence-manifest.json') -Encoding utf8
[pscustomobject]@{
    Count = $manifestRows.Count
    TotalBytes = ($manifestRows | Measure-Object Bytes -Sum).Sum
    InvalidJson = @($manifestRows | Where-Object { $_.JsonValid -eq $false } | Select-Object -ExpandProperty Name)
} | ConvertTo-Json -Depth 3
