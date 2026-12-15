param([ValidateRange(1,850000)][int]$FinalZoneWu=12260,[switch]$CompileOnly)
$ErrorActionPreference='Stop'
$project=(Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$sources=(Get-ChildItem -LiteralPath (Join-Path $project 'Assets/WaxMaxing/Domain') -Filter '*.cs').FullName
$output=Join-Path $env:TEMP ('WaxMaxing-CampaignTiming-'+[Guid]::NewGuid().ToString('N')+'.exe')
try {
    & "$env:WINDIR/Microsoft.NET/Framework64/v4.0.30319/csc.exe" /nologo /optimize+ "/out:$output" @sources (Join-Path $PSScriptRoot 'CampaignTiming.cs')
    if($LASTEXITCODE -ne 0) { throw 'Modell ließ sich nicht kompilieren.' }
    if($CompileOnly) { Write-Output 'CampaignTiming compiled.' }
    else {
        & $output $FinalZoneWu
        if($LASTEXITCODE -ne 0) { throw 'Kampagnenmodell ist steckengeblieben.' }
    }
} finally { if(Test-Path -LiteralPath $output) { Remove-Item -LiteralPath $output } }
