$ErrorActionPreference = 'Stop'
$project = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$domain = (Get-ChildItem -LiteralPath (Join-Path $project 'Assets/WaxMaxing/Domain') -Filter '*.cs').FullName
$network = Join-Path $project 'Assets/WaxMaxing/Network'
$root = Join-Path ([IO.Path]::GetTempPath()) ('WaxMaxing-NetChecks-' + [Guid]::NewGuid().ToString('N'))
$null = New-Item -ItemType Directory -Path $root
$exe = Join-Path $root 'NetChecks.exe'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
try {
    & $compiler /nologo /warnaserror+ /optimize+ "/out:$exe" (Join-Path $network 'CoopProtocol.cs') (Join-Path $network 'CoopIdentity.cs') (Join-Path $project 'Assets/WaxMaxing/World/WaxField.cs') (Join-Path $project 'Assets/WaxMaxing/World/DuneStrata.cs') @domain (Join-Path $PSScriptRoot 'NetChecks.cs')
    if ($LASTEXITCODE -ne 0) { throw 'Netzwerkpruefung konnte nicht kompiliert werden.' }
    & $exe $root
    if ($LASTEXITCODE -ne 0) { throw 'Netzwerkpruefung fehlgeschlagen.' }
} finally {
    # All test artifacts are generated regular files immediately inside this unique folder.
    Get-ChildItem -LiteralPath $root -File | ForEach-Object { Remove-Item -LiteralPath $_.FullName }
    foreach ($number in 0..4) {
        $profile = Join-Path $root ('identity' + $number)
        $privateKey = Join-Path $profile 'coop-profile.key'
        if (Test-Path -LiteralPath $privateKey) { Remove-Item -LiteralPath $privateKey }
        if (Test-Path -LiteralPath $profile) { Remove-Item -LiteralPath $profile }
    }
    Remove-Item -LiteralPath $root
}
