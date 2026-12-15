param([ValidateRange(0,128)][int]$Worlds=0,[switch]$Meister)
$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$compiler=Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
$domain=(Get-ChildItem -LiteralPath (Join-Path $root 'Assets/WaxMaxing/Domain') -File -Filter '*.cs').FullName
$sources=@('WaxField','DuneStrata','WaxProspector','DigSite','DigSiteFinale','MotorWorks','MotorProspect','MotorGates') | ForEach-Object {Join-Path $root "Assets/WaxMaxing/World/$_.cs"}
$output=Join-Path ([IO.Path]::GetTempPath()) ('MotorChecks-'+[Guid]::NewGuid().ToString('N')+'.exe')
try {
    & $compiler /nologo /warnaserror+ /optimize+ "/out:$output" @domain @sources (Join-Path $PSScriptRoot 'MotorChecks.cs') (Join-Path $PSScriptRoot 'MeisterChecks.cs')
    if($LASTEXITCODE -ne 0) { throw 'MotorChecks compilation failed.' }
    if($Meister){ & $output "Meister" } else { & $output $Worlds }
    if($LASTEXITCODE -ne 0) { throw 'MotorChecks failed.' }
} finally {
    if(Test-Path -LiteralPath $output) { Remove-Item -LiteralPath $output }
}
