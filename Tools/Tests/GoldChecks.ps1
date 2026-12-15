$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$compiler=Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
$domain=(Get-ChildItem -LiteralPath (Join-Path $root 'Assets/WaxMaxing/Domain') -File -Filter '*.cs').FullName
$output=Join-Path ([IO.Path]::GetTempPath()) ('GoldChecks-'+[Guid]::NewGuid().ToString('N')+'.exe')
try {
    & $compiler /nologo /warnaserror+ /optimize+ "/out:$output" @domain (Join-Path $root 'Assets/WaxMaxing/World/WaxField.cs') (Join-Path $root 'Assets/WaxMaxing/World/DuneStrata.cs') (Join-Path $root 'Assets/WaxMaxing/World/WaxProspector.cs') (Join-Path $PSScriptRoot 'GoldChecks.cs')
    if($LASTEXITCODE -ne 0) { throw 'GoldChecks compilation failed.' }
    & $output
    if($LASTEXITCODE -ne 0) { throw 'GoldChecks failed.' }
} finally {
    if(Test-Path -LiteralPath $output) { Remove-Item -LiteralPath $output }
}
