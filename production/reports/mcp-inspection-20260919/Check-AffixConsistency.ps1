$ErrorActionPreference='Stop'
$refRoot='E:\numberBattle\Client\Assets\Resources\Ref'
$affixes=(Get-Content (Join-Path $refRoot 'tb_affix_ref.json') -Raw|ConvertFrom-Json).datas
$units=(Get-Content (Join-Path $refRoot 'tb_unit_ref.json') -Raw|ConvertFrom-Json).datas
$invalid=@($affixes|Where-Object {
    $_.triggerChance -lt 0 -or $_.triggerChance -gt 1000 -or
    $_.effectType -notin (0..35) -or $_.triggerType -notin (0..27) -or
    $_.targetType -notin (0..7) -or $_.targetCamp -notin (0..3) -or $_.scope -notin (0..3)
})
$candidates=@(foreach($entry in $affixes|Where-Object {$_.effectType -in @(1,2,4,5,6)}) {
    # Use the same desc-first convention as SoliderAffixItem. This is a candidate
    # scan, not a proof of runtime battle behavior.
    $description=if($entry.desc){$entry.desc}else{$entry.name}
    $plain=[regex]::Replace($description,'<[^>]+>','')
    $matches=[regex]::Matches($plain,'([+-]?\d+(?:\.\d+)?)%')
    if($matches.Count -ne 1){continue}
    $textPermille=[math]::Abs([double]$matches[0].Groups[1].Value)*10
    if([math]::Abs($entry.effectPara1) -eq $textPermille){continue}
    [pscustomobject]@{
        Affix=$entry
        TextPermille=$textPermille
        UnitUnlocks=@($units|Where-Object unlockAffixId -eq $entry.id|Select-Object id,name,level,soliderType,unlockAffixId)
        Verification='Static configuration and code-path analysis only; no live attribute mutation.'
    }
})
$result=[pscustomobject]@{Time=(Get-Date).ToString('o');AffixCount=$affixes.Count;InvalidEnumOrChance=$invalid;DescriptionCandidates=$candidates}
$outputPath=Join-Path $PSScriptRoot ((Get-Date -Format 'yyyyMMdd-HHmmss')+'-affix-consistency.json')
$result|ConvertTo-Json -Depth 12|Out-File -LiteralPath $outputPath -Encoding utf8
[pscustomobject]@{AffixCount=$affixes.Count;InvalidCount=$invalid.Count;Candidates=$candidates.Count;Evidence=$outputPath}|ConvertTo-Json
