# Use -Mono with a standalone mono executable to compare both lookups on that runtime.
param([string]$Mono)
$ErrorActionPreference='Stop'
$project=(Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$sources=(Get-ChildItem -LiteralPath (Join-Path $project 'Assets/WaxMaxing/Domain') -Filter '*.cs').FullName
$output=Join-Path ([IO.Path]::GetTempPath()) ('WaxMaxing-FinaleTiming-'+[Guid]::NewGuid().ToString('N')+'.exe')
try {
    & "$env:WINDIR/Microsoft.NET/Framework64/v4.0.30319/csc.exe" /nologo /warnaserror+ /optimize+ /codepage:65001 "/out:$output" @sources (Join-Path $PSScriptRoot 'FinaleTiming.cs')
    if($LASTEXITCODE) { throw 'FinaleTiming konnte nicht kompiliert werden.' }
    if($Mono) { & $Mono $output } else { & $output }
    if($LASTEXITCODE) { throw 'FinaleTiming fehlgeschlagen.' }
} finally {
    if(Test-Path -LiteralPath $output) { Remove-Item -LiteralPath $output }
}
