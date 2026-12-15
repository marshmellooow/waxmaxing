param([switch]$MeasureMesh,[switch]$VerifyMeshOutput)
$ErrorActionPreference = 'Stop'
$projectRoot = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$compiler = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
$testExe = Join-Path ([System.IO.Path]::GetTempPath()) ("WaxFieldCheck-" + [Guid]::NewGuid().ToString('N') + '.exe')
$worldDir = Join-Path $projectRoot 'Assets/WaxMaxing/World'
try {
    $strata=Join-Path $worldDir 'DuneStrata.cs'
    $domain=(Get-ChildItem -LiteralPath (Join-Path $projectRoot 'Assets/WaxMaxing/Domain') -File -Filter '*.cs').FullName
    & $compiler /nologo /optimize+ "/out:$testExe" (Join-Path $worldDir 'WaxField.cs') $strata (Join-Path $worldDir 'WaxMesh.cs') (Join-Path $worldDir 'DigSite.cs') (Join-Path $worldDir 'DigSiteFinale.cs') @domain (Join-Path $PSScriptRoot 'WaxFieldCheck.cs')
    if ($LASTEXITCODE -ne 0) { throw 'Wax test compilation failed' }
    if ($MeasureMesh) { & $testExe --measure-mesh } else { & $testExe }
    if ($LASTEXITCODE -ne 0) { throw 'Wax checks failed' }
    if($VerifyMeshOutput) {
        & $compiler /nologo /optimize+ "/out:$testExe" (Join-Path $worldDir 'WaxField.cs') $strata (Join-Path $worldDir 'WaxMesh.cs') @domain (Join-Path $PSScriptRoot 'WaxMeshProbe.cs')
        if($LASTEXITCODE -ne 0) { throw 'Mesh-Referenzprüfung ließ sich nicht kompilieren.' }
        & $testExe
        if($LASTEXITCODE -ne 0) { throw 'Mesh-Referenzprüfung fehlgeschlagen.' }
    }
} finally {
    if (Test-Path -LiteralPath $testExe) { Remove-Item -LiteralPath $testExe }
}
