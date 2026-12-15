$ErrorActionPreference = 'Stop'
$project = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$sources = (Get-ChildItem -LiteralPath (Join-Path $project 'Assets/WaxMaxing/Domain') -Filter '*.cs').FullName
$checks = Join-Path $PSScriptRoot 'EconomyChecks.cs'
$output = Join-Path ([IO.Path]::GetTempPath()) ("WaxMaxing.EconomyChecks." + [Guid]::NewGuid().ToString('N') + ".exe")
$compiler = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
try {
    & $compiler /nologo /warn:4 /warnaserror+ /optimize+ "/out:$output" @sources $checks
    if ($LASTEXITCODE -ne 0) { throw "C#-Kompilierung fehlgeschlagen ($LASTEXITCODE)." }
    & $output
    if ($LASTEXITCODE -ne 0) { throw "Wirtschaftsprüfung fehlgeschlagen ($LASTEXITCODE)." }
} finally {
    if (Test-Path -LiteralPath $output) { Remove-Item -LiteralPath $output }
}
