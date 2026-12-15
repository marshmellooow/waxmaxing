$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$compiler=Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
$sources=(Get-ChildItem -LiteralPath (Join-Path $root 'Assets/WaxMaxing/Play/Spotify') -File -Filter '*.cs').FullName
$output=Join-Path ([IO.Path]::GetTempPath()) ('SpotifyChecks-'+[Guid]::NewGuid().ToString('N')+'.exe')
try {
    & $compiler /nologo /warnaserror+ /optimize+ /platform:x64 /define:WAX_SPOTIFY_TEST /codepage:65001 "/out:$output" @sources (Join-Path $PSScriptRoot 'SpotifyChecks.cs') (Join-Path $PSScriptRoot 'SpotifyCoverCheck.cs')
    if ($LASTEXITCODE) { throw 'Spotify-Prüfung konnte nicht kompiliert werden.' }
    & $output (Join-Path $root 'Assets/WaxMaxing/Resources/WaxPrint/Wachssenke.jpg')
    if ($LASTEXITCODE) { throw 'Spotify-Prüfung fehlgeschlagen.' }
} finally {
    if (Test-Path -LiteralPath $output) { Remove-Item -LiteralPath $output }
}
