param(
    [Parameter(Mandatory=$true)][string]$Capture,
    [string]$OutFile,
    [ValidateRange(1,8)][int]$Threads = 3,
    [switch]$Atelier
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
if (!$OutFile) {
    $OutFile = if ($Atelier) { Join-Path $root 'Reports/Gussatelier/Gussatelier.mp4' } else { Join-Path $root 'Reports/Goldschicht/Kerzental.mp4' }
}
$target = [System.IO.Path]::GetFullPath($OutFile)
if ([System.IO.Path]::GetExtension($target) -ne '.mp4') { throw 'Als Ausgabe eine MP4-Datei wählen.' }
if (Get-Process -Name Unity,WaxMaxing,blender -ErrorAction SilentlyContinue) {
    throw 'Die Aufnahme zuerst abschließen. Video und Spiel laufen hier nacheinander.'
}
$ffmpeg = (Get-Command ffmpeg.exe -CommandType Application -ErrorAction Stop).Source
$ffprobe = (Get-Command ffprobe.exe -CommandType Application -ErrorAction Stop).Source
$source = (Resolve-Path -LiteralPath $Capture).Path
$mjpeg = Join-Path $source 'Kerzental.mjpg'
$pcm = Join-Path $source 'Mischpult.f32'
$music = Join-Path $root 'Assets/WaxMaxing/Resources/Werksradio/Eilschicht.ogg'
$parts = ((Get-Content -LiteralPath (Join-Path $source 'Mischpult.txt') -Raw).Trim() -split '\s+')
$rate,$channels,$frames,$fps,$samples = $parts | ForEach-Object { [int]$_ }
$expected = if ($Atelier) {1054} else {1029}
if ($frames -ne $expected -or $fps -ne 30 -or $rate -lt 22050 -or $channels -notin @(1,2,4,5,6,8) -or
    [math]::Abs($samples/$rate - $frames/$fps) -gt .09 -or (Get-Item -LiteralPath $pcm).Length -ne $samples*4*$channels) {
    throw "Bild- oder Tonspur unvollständig. Der Filmschnitt braucht die vollständige Aufnahme mit $expected Bildern."
}
[void][System.IO.Directory]::CreateDirectory([System.IO.Path]::GetDirectoryName($target))
# The cuts follow sixteen bars of the original 112 BPM theme. The player
# records only the acoustic scene so the backing track can bridge the cuts.
$filter = '[0:v]scale=in_range=full:out_range=tv:out_color_matrix=bt709,format=yuv420p,fade=in:d=0.46,fade=out:st=33.46:d=0.8[v];' +
    '[1:a]aresample=48000,aformat=channel_layouts=stereo,volume=0.94,apad[fx];' +
    '[2:a]aresample=48000,volume=0.72[m];' +
    '[fx][m]amix=inputs=2:normalize=0,alimiter=limit=0.93:latency=1,afade=t=in:d=0.25,afade=t=out:st=32.78:d=1.48[a]'
$ambience = @('-i',$music)
$duration = '34.3'
$name = 'Kerzental'
if ($Atelier) {
    # Keep the original in-game radio, ladle movement and the two liquid sounds.
    $ambience = @()
    $duration = '35.13333333'
    $name = 'Gussatelier'
    $filter = '[0:v]scale=in_range=full:out_range=tv:out_color_matrix=bt709,format=yuv420p,fade=in:d=0.28,fade=out:st=34.41:d=0.72[v];' +
        '[1:a]aresample=48000,aformat=channel_layouts=stereo,volume=1.42,alimiter=limit=0.93:latency=1,' +
        'afade=t=in:d=0.25,afade=t=out:st=34.08:d=1.05,apad[a]'
}
$arguments = @(
    '-hide_banner','-loglevel','error','-y','-threads','2','-filter_complex_threads','2',
    '-f','mjpeg','-framerate',"$fps",'-i',$mjpeg,
    '-f','f32le','-ar',"$rate",'-ac',"$channels",'-i',$pcm
) + $ambience + @(
    '-filter_complex',$filter,'-map','[v]','-map','[a]','-t',$duration,
    '-c:v','libx264','-preset','fast','-crf','17','-threads',"$Threads",'-color_primaries','bt709',
    '-colorspace','bt709','-color_trc','bt709','-c:a','aac','-b:a','192k','-movflags','+faststart',$target
)
& $ffmpeg @arguments
if ($LASTEXITCODE -ne 0) { throw 'Fehler beim Mischen der Spielaufnahme.' }
$streams=(& $ffprobe -v error -show_entries stream=codec_type,codec_name,width,height,nb_frames,duration -of json $target | ConvertFrom-Json).streams
$video=$streams | Where-Object codec_type -eq 'video'
$sound=$streams | Where-Object codec_type -eq 'audio'
if ([int]$video.nb_frames -ne $expected -or $sound.codec_name -ne 'aac' -or
    [math]::Abs([double]$sound.duration - [double]$video.duration) -gt .05) {
    throw 'Der fertige Film hat eine abweichende Bildzahl oder Tonlänge.'
}
"$name | $($video.width) × $($video.height) | $($video.nb_frames) Bilder | $($sound.duration) s | $target"
