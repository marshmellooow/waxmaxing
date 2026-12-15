$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$folder = Join-Path $root 'Reports/Logs/Revier'
$exe = Join-Path $folder 'Revierzeichen.exe'
$atlas = Join-Path $root 'Assets/WaxMaxing/Resources/WaxInterface/Revierzeichen.png'
$seams = Join-Path $root 'Assets/WaxMaxing/Resources/WaxInterface/Wachsarten.png'
[void](New-Item $folder -ItemType Directory -Force)
& "$env:WINDIR/Microsoft.NET/Framework64/v4.0.30319/csc.exe" /nologo /target:exe /r:System.Drawing.dll "/out:$exe" (Join-Path $PSScriptRoot "Revierzeichen.cs")
if ($LASTEXITCODE) {throw 'Der Zeichensatz konnte nicht kompiliert werden.'}
& $exe $atlas $seams
if ($LASTEXITCODE) {throw 'Fehler beim Zeichnen.'}
if (!(Test-Path -LiteralPath "$atlas.meta")) {
    $base = [IO.File]::ReadAllText((Join-Path (Split-Path $atlas) 'Dies.png.meta'))
    $base = $base -replace 'guid: [a-f0-9]+', ("guid: "+[Guid]::NewGuid().ToString("N"))
    $base = $base -replace 'enableMipMap: 0', 'enableMipMap: 1' -replace 'filterMode: 1', 'filterMode: 2'
    [IO.File]::WriteAllText("$atlas.meta", $base)
}
if (!(Test-Path -LiteralPath "$seams.meta")) {
    $base = [IO.File]::ReadAllText("$atlas.meta") -replace 'guid: [a-f0-9]+', ("guid: "+[Guid]::NewGuid().ToString("N"))
    [IO.File]::WriteAllText("$seams.meta", $base)
}
