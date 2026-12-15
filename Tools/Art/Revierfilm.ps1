param([Parameter(Mandatory=$true)][string]$Capture)
# Encode the offscreen RevierFilm directly, with optional German closed captions.
$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$dir=(Resolve-Path -LiteralPath $Capture).Path
$source=Join-Path $dir 'Wegweiser.mjpg'
$log=Join-Path $dir 'Player.log'
if(!(Test-Path -LiteralPath $source -PathType Leaf) -or
   !(Select-String -LiteralPath $log -SimpleMatch 'WAX_TEST_AUDIO listener=0' -Quiet) -or
   !(Select-String -LiteralPath $log -SimpleMatch 'WAX_VISUAL_PASS' -Quiet) -or
   !(Select-String -LiteralPath $log -SimpleMatch '648 Bilder bei 24 Hz' -Quiet)) { throw 'Geprüfte Aufnahme fehlt.' }
if (Get-Process -Name WaxMaxing,Unity,blender -ErrorAction SilentlyContinue) { throw 'Spiel, Editor oder Blender ist aktiv.' }
$destination=Join-Path $root 'Reports/Revier/Filme'
[void][IO.Directory]::CreateDirectory($destination)
$subtitle=Join-Path $PSScriptRoot 'Wegweiser.de.srt'
$file=Join-Path $destination 'Wegweiser.mp4'
& ffmpeg -y -v error -threads 1 -filter_threads 1 -f mjpeg -framerate 24 -i $source -i $subtitle `
    -map 0:v:0 -map 1:s:0 -an -vf 'scale=in_range=full:out_range=tv,format=yuv420p' `
    -c:v libx264 -preset fast -crf 15 -threads 1 -c:s mov_text -metadata:s:s:0 language=deu `
    -disposition:s:0 0 -metadata 'title=WaxMaxing · Wegweiser' -movflags +faststart $file
if($LASTEXITCODE -ne 0) {throw 'Der Film ließ sich nicht schreiben.'}
$info=(& ffprobe -v error -show_streams -show_format -of json $file | Out-String | ConvertFrom-Json)
$picture=$info.streams[0]
if($LASTEXITCODE -ne 0 -or $info.streams.Count -ne 2 -or $picture.codec_name -ne 'h264' -or
   $picture.nb_frames -ne 648 -or $picture.width -ne 1280 -or $picture.height -ne 720 -or
   $picture.avg_frame_rate -ne '24/1' -or $info.streams[1].codec_name -ne 'mov_text' -or
   $info.streams[1].tags.language -ne 'deu' -or [math]::Abs([double]$info.format.duration-27) -gt .01) {
   throw 'Bildfolge oder Untertitel unvollständig.'
}
Get-Item -LiteralPath $file | Select-Object Name,Length
