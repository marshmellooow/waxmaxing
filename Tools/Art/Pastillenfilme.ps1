param([ValidateSet("Alle","Gleitwachs","Spaltwachs","Glockenwachs")][string]$Film="Alle")
# Optional silent clips for the playtest organizer. Read the actual 8 x 12
# in-game frame sheets in Unity's bottom-up UV order. No game or editor.
$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$res=Join-Path $root 'Assets/WaxMaxing/Resources'
$folder=Join-Path $root 'Reports/Revier/Filme'
[void][IO.Directory]::CreateDirectory($folder)
$font=($env:WINDIR -replace '\\','/' -replace ':','\:')+'/Fonts/calibrib.ttf'
$ink='0x241C26'
$silk='0xFFF4DC'
$gold='0xFFBB55'
$sea='0x83E6D0'
$pages=@(
    @{Name='Gleitwachs'; Number='01'; Units='30 s auf Kufen'; Middle='Abfahrt'; End='Bremsen'; Result=62; Freeze=42; Finish=71
      Act='Fahre bergab und lenke mit A und D.'; After='Halte S zum Bremsen.'},
    @{Name='Spaltwachs'; Number='02'; Units='3 Platten'; Middle='Zwei Rinnen'; End='Platte lösen'; Result=52; Freeze=43; Finish=54
      Act='Schneide zwei Rinnen im Abstand von etwa 50 cm.'; After='Die Platte dazwischen löst sich. Mit der Gabelklinge reicht ein Schnitt.'},
    @{Name='Glockenwachs'; Number='03'; Units='3 Suchringe'; Middle='Suchring'; End='Echo'; Result=62; Freeze=44; Finish=81
      Act='Schabe Wachs ab. Der goldene Ring sucht im Umkreis von 24 m.'; After='Der türkise Kreis zeigt den nächsten Schatz oder Docht.'}
)
function New-FilmCaption([string]$Value,[string]$X,[int]$Y,[int]$Pixels,[string]$Color,[string]$Range='1') {
    "drawtext=fontfile='$font':ft_load_flags=no_bitmap:text='$Value':fontcolor=${Color}:fontsize=${Pixels}:x=${X}:y=${Y}:enable='$Range'"
}
foreach($page in $pages) {
    $name=$page.Name
    if($Film -ne 'Alle' -and $name -ne $Film) {continue}
    $source=Join-Path $res ('Lehrfilme/'+$name+'.jpg')
    $file=Join-Path $folder ($name+'.mp4')
    $number=$page.Number
    $last=$page.Result
    $ranges=@('lt(n,18)',"between(n,18,$($last-1))","gte(n,$last)")
    $labels=@('Aktivieren',$page.Middle,$page.End)
    $v=@('vflip','untile=8x12','vflip','settb=expr=1/15','setpts=N',
        'scale=960:540:flags=lanczos','format=yuv444p',"pad=1280:720:284:72:color=$ink",
        "drawbox=x=281:y=69:w=966:h=546:color=0x985F42:t=3",
        "drawbox=x=0:y=0:w=1280:h=5:color=${gold}:t=fill",
        (New-FilmCaption 'W E R K S T A T T W I S S E N' 284 27 19 $gold),
        (New-FilmCaption "PASTILLEN     /     $number" '1244-text_w' 27 19 $sea),
        (New-FilmCaption $name 32 197 34 $silk),
        (New-FilmCaption $page.Units 33 246 27 $sea))
    for($i=0;$i -lt 3;$i++) {
        $y=331+$i*78
        $ok=$ranges[$i]
        $v+="drawbox=x=32:y=$y`:w=225:h=57:color=0x40303A:t=fill"
        $v+="drawbox=x=32:y=$y`:w=225:h=57:color=${gold}:t=fill:enable='$ok'"
        $label="0$($i+1)     "+$labels[$i]
        $v+=New-FilmCaption $label 49 ($y+19) 23 $silk "not($ok)"
        $v+=New-FilmCaption $label 49 ($y+19) 23 $ink $ok
    }
    $v+=New-FilmCaption 'Mit E einstecken. Mit V aktivieren.' '(w-text_w)/2' 648 30 $silk $ranges[0]
    $v+=New-FilmCaption $page.Act '(w-text_w)/2' 648 30 $silk $ranges[1]
    $v+=New-FilmCaption $page.After '(w-text_w)/2' 648 30 $silk $ranges[2]
    # Hold the explanatory keyframes. All real movement keeps its in-game speed.
    $graph='[0:v]'+($v -join ',')+'[page];[1:v]scale=222:-1:flags=lanczos[logo];[page][logo]overlay=32:71:format=yuv444,'+
        "settb=expr=1/15,setpts='N+18*gt(N,6)+15*gt(N,$($page.Freeze))+24*gt(N,$($page.Finish))',fps=15,format=yuv420p[out]"
    & ffmpeg -y -hide_banner -loglevel error -threads 1 -filter_complex_threads 1 -i $source -i (Join-Path $res 'WaxPrint/Wordmark.png') -filter_complex $graph -map '[out]' -an -c:v libx264 -preset veryfast -crf 16 -threads 1 -movflags +faststart -metadata "title=WaxMaxing · $name" $file
    if($LASTEXITCODE) {throw "Filmexport fehlgeschlagen für $name"}
    $check=& ffprobe -v error -show_entries stream=codec_type,width,height,nb_frames,duration -of json $file | ConvertFrom-Json
    $track=$check.streams[0]
    if($LASTEXITCODE -or $check.streams.Count -ne 1 -or $track.codec_type -ne 'video' -or
       $track.width -ne 1280 -or $track.height -ne 720 -or $track.nb_frames -ne 153) {
        throw ("Unerwartetes Filmformat für $name "+($check|ConvertTo-Json -Compress))
    }
    "$name    $($track.nb_frames) Bilder, $($track.duration) s, ohne Tonspur."
}
