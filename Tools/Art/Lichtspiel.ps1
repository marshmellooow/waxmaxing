param([Parameter(Mandatory=$true)][string]$Capture,[switch]$Fortschritt)
# Encode the offscreen LichtFilm directly, with optional German closed captions.
$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$dir=(Resolve-Path -LiteralPath $Capture).Path
$name=if($Fortschritt){'Fortschritt'}else{'Lichtspiel'}
$frames=if($Fortschritt){576}else{2160}
$rate=if($Fortschritt){24}else{30}
$source=Join-Path $dir ($name+'.mjpg')
$log=Join-Path $dir 'Player.log'
if(!(Test-Path -LiteralPath $source -PathType Leaf) -or
   !(Select-String -LiteralPath $log -SimpleMatch 'WAX_TEST_AUDIO listener=0' -Quiet) -or
   !(Select-String -LiteralPath $log -SimpleMatch 'WAX_VISUAL_PASS' -Quiet) -or
   !(Select-String -LiteralPath $log -SimpleMatch "$frames Bilder bei $rate Hz" -Quiet)) { throw 'Gepruefte Aufnahme fehlt.' }
if (Get-Process -Name WaxMaxing,Unity,blender -ErrorAction SilentlyContinue) { throw 'Spiel, Editor oder Blender ist aktiv.' }
$destination=if($Fortschritt){Join-Path $root 'Reports/Lichtspiel-PT05a/Filme'}else{Join-Path $root 'Reports/Lichtspiel/Filme'}
[void][IO.Directory]::CreateDirectory($destination)
$subtitle=Join-Path $PSScriptRoot ($name+'.de.srt')
$file=Join-Path $destination ($name+'.mp4')
& ffmpeg -y -v error -threads 1 -filter_threads 1 -f mjpeg -framerate $rate -i $source -i $subtitle `
    -map 0:v:0 -map 1:s:0 -an -vf 'scale=in_range=full:out_range=tv,format=yuv420p' `
    -c:v libx264 -preset fast -crf 15 -threads 1 -c:s mov_text -metadata:s:s:0 language=deu `
    -disposition:s:0 0 -metadata "title=WaxMaxing / $name" -movflags +faststart $file
if($LASTEXITCODE -ne 0) {throw 'Film konnte nicht gespeichert werden.'}
$info=(& ffprobe -v error -show_streams -show_format -of json $file | Out-String | ConvertFrom-Json)
$picture=$info.streams[0]
if($LASTEXITCODE -ne 0 -or $info.streams.Count -ne 2 -or $picture.codec_name -ne 'h264' -or
   $picture.nb_frames -ne $frames -or $picture.width -ne 1280 -or $picture.height -ne 720 -or
   $picture.avg_frame_rate -ne "$rate/1" -or $info.streams[1].codec_name -ne 'mov_text' -or
   $info.streams[1].tags.language -ne 'deu' -or [math]::Abs([double]$info.format.duration-($frames/$rate)) -gt .01) {
   throw 'Bildfolge oder Untertitel unvollstaendig.'
}
Get-Item -LiteralPath $file | Select-Object Name,Length
