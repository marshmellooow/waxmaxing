param([Parameter(Mandatory)][string]$Capture,[switch]$FoundryOnly,[switch]$MotorsOnly,[switch]$PastillesOnly,[switch]$WorkshopOnly)
$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$target=Join-Path $root 'Assets/WaxMaxing/Resources/Lehrfilme'
$source=(Resolve-Path -LiteralPath $Capture).Path
$log=Join-Path $source 'Player.log'
if(!(Select-String -LiteralPath $log -SimpleMatch 'WAX_VISUAL_PASS' -Quiet)) { throw 'Keine erfolgreich abgeschlossene Spieleraufnahme.' }
$names=@('Kante','Faecher','Ofen','Talpost','Hitze','Fahrspur','Flugteam','Tallicht','Klingenguss','Zeitrennen','Kufen')
if($FoundryOnly){ $names=@('Ofen','Tallicht','Klingenguss') }
if($MotorsOnly){ $names=@('Fuhrpark') }
if($PastillesOnly -or $WorkshopOnly){
    if(!(Select-String -LiteralPath $log -SimpleMatch 'WAX_TEST_AUDIO listener=0' -Quiet)) { throw 'Die stumme Aufnahme fehlt.' }
    $names=if($WorkshopOnly){@('Werkzeugwahl','Dochtgabel')}else{@('Gleitwachs','Spaltwachs','Glockenwachs')}
}
$height=if($PastillesOnly -or $WorkshopOnly){3456}else{1728}
foreach($name in $names) {
    $file=Join-Path $source ($name+'.jpg')
    $size=& ffprobe -v error -select_streams v:0 -show_entries stream=width,height -of csv=p=0 $file
    if($LASTEXITCODE -ne 0 -or $size -ne "4096,$height") { throw "Ungültiger Bildstreifen $name" }
}
[void][IO.Directory]::CreateDirectory($target)
$config=[IO.File]::ReadAllText((Join-Path $root 'Assets/WaxMaxing/Resources/Werksradio/Skala.png.meta'))
$config=$config.Replace('maxTextureSize: 2048','maxTextureSize: 4096').Replace('textureCompression: 0','textureCompression: 1')
$config=$config.Replace('alphaIsTransparency: 1','alphaIsTransparency: 0').Replace('alphaUsage: 1','alphaUsage: 0')
foreach($name in $names) {
    $file=Join-Path $source ($name+'.jpg')
    $asset=Join-Path $target ($name+'.jpg')
    $meta=$asset+'.meta'
    Copy-Item -LiteralPath $file -Destination $asset -Force
    if(![IO.File]::Exists($meta)) {
        $contents=$config -replace 'guid: [0-9a-f]{32}',('guid: '+[Guid]::NewGuid().ToString('N'))
        [IO.File]::WriteAllText($meta,$contents)
    }
}
Write-Output "$($names.Length) Lehrfilme mit jeweils $(8*$height/288) Bildern importiert."
