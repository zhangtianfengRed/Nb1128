$ErrorActionPreference='Stop'
$root='E:\numberBattle\Client\Assets\Resources\Ref'
$tables=@{}
Get-ChildItem -LiteralPath $root -Filter '*.json' | ForEach-Object {
    $tables[$_.BaseName]=@((Get-Content -LiteralPath $_.FullName -Raw | ConvertFrom-Json).datas)
}
$checks=@(
    @('tb_card_ref','skillID','tb_skill_ref'),
    @('tb_choice_ref','itemId','tb_card_ref'),
    @('tb_item_ref','affixId','tb_affix_ref'),
    @('tb_level_ref','nextId','tb_level_ref'),
    @('tb_level_ref','dropId','tb_drop_ref'),
    @('tb_level_ref','unlockFragmentId','tb_item_ref'),
    @('tb_level_ref','passRewardItemId','tb_item_ref'),
    @('tb_guide_ref','nextId','tb_guide_ref'),
    @('tb_guide_ref','backId','tb_guide_ref'),
    @('tb_unit_ref','itemId','tb_item_ref'),
    @('tb_unit_ref','unlockAffixId','tb_affix_ref'),
    @('tb_unit_ref','skill','tb_skill_ref'),
    @('tb_unit_ref','skill2','tb_skill_ref'),
    @('tb_unit_ref','skill3','tb_skill_ref'),
    @('tb_unit_ref','skill4','tb_skill_ref')
)
1..10|ForEach-Object {$checks+=,@('tb_Strategy_ref',('unit'+$_),'tb_unit_ref')}
$results=@(foreach($check in $checks){
    $ids=@{}; foreach($row in $tables[$check[2]]){$ids[[string]$row.id]=$true}
    $positive=@($tables[$check[0]]|Where-Object {$_.$($check[1]) -gt 0})
    $expectedTerminal=@(if($check[0] -eq 'tb_guide_ref' -and $check[1] -eq 'nextId'){$positive|Where-Object {$_.nextId -gt 100050}})
    $missing=@(foreach($row in $positive){
        if($check[0] -eq 'tb_guide_ref' -and $check[1] -eq 'nextId' -and $row.nextId -gt 100050){continue}
        $value=$row.$($check[1]);if(-not $ids.ContainsKey([string]$value)){
            [pscustomobject]@{SourceId=$row.id;Value=$value}
        }
    })
    [pscustomobject]@{Table=$check[0];Field=$check[1];Target=$check[2];Checked=$positive.Count;ExpectedTerminalCount=$expectedTerminal.Count;Missing=$missing}
})
$artifact=Join-Path $PSScriptRoot ((Get-Date -Format 'yyyyMMdd-HHmmss')+'-config-references.json')
$results|ConvertTo-Json -Depth 8|Out-File -LiteralPath $artifact -Encoding utf8
$results|Select-Object Table,Field,Target,Checked,@{n='MissingCount';e={$_.Missing.Count}}|Format-Table
Write-Output $artifact
