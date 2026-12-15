# Silent exports for the player, portable MP3 collection and original game album.
[CmdletBinding(DefaultParameterSetName='Preview')]
param(
    [string]$OutFile,
    [Parameter(ParameterSetName='Game')][switch]$Album,
    [Parameter(ParameterSetName='Theme')][switch]$Theme,
    [Parameter(ParameterSetName='Evening')][switch]$Spaetschicht
)
$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$report=Join-Path $root 'Reports/Lichtspiel-PT05c'
$radio=Join-Path $root 'Assets/WaxMaxing/Resources/Werksradio'
$cover=Join-Path $radio 'Spaetschicht.png'
$archive=$Album -or $Spaetschicht
if(!$OutFile) {
    $target=if($Album){'WaxMaxing-Werksradio.zip'}elseif($Spaetschicht){'WaxMaxing-Spaetschicht.zip'}elseif($Theme){'Bernstein-am-Fenster.mp3'}else{'Hoerprobe.mp3'}
    $OutFile=Join-Path $report $target
}
$extension=if($archive){'.zip'}else{'.mp3'}
if([IO.Path]::GetExtension($OutFile) -ne $extension){throw "Erwartetes Dateiformat $extension"}
[void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName([IO.Path]::GetFullPath($OutFile)))
# The game reads the lossless cover. For ID3, use a small JPEG attachment.
$art=@('-c:v','mjpeg','-q:v','3','-pix_fmt','yuvj444p','-disposition:v','attached_pic','-id3v2_version','3',
       '-metadata:s:v','title=WaxMaxing','-metadata:s:v','comment=Cover (front)')
$culture=[Globalization.CultureInfo]::InvariantCulture
function Format-RadioTime([double]$seconds){
    $s=[int][Math]::Round($seconds)
    $mask=if($s -ge 3600){'h\:mm\:ss'}else{'mm\:ss'}
    [timespan]::FromSeconds($s).ToString($mask)
}
function Write-QuietSong([string]$source,[string]$destination,[string]$title,[string]$genre,[string]$number){
    $record=if($Theme){'Lichtspiel'}else{'Spätschicht'}
    & ffmpeg.exe -y -hide_banner -loglevel error -nostdin -threads 1 -i $source -threads 1 -i $cover -map 0:a:0 -map 1:v:0 @art -filter_threads 1 -af 'volume=0.28' -c:a libmp3lame -b:a 192k -threads 1 -map_metadata -1 -metadata "title=$title" -metadata "genre=$genre" -metadata "track=$number" -metadata 'artist=WaxMaxing Werksradio' -metadata "album=$record" $destination
    if($LASTEXITCODE -ne 0){throw "MP3-Export fehlgeschlagen für $title"}
}
if($Theme) {
    Write-QuietSong (Join-Path $radio 'Bernstein.ogg') $OutFile 'Bernstein am Fenster' 'Dünenfunk' '1'
    return
}
if($archive) {
    Add-Type -AssemblyName System.IO.Compression
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $scores=Import-Csv -Encoding UTF8 (Join-Path $report 'Musik.csv')
    if($Spaetschicht){$scores=@($scores|Where-Object {$_.station -in 'Lo-Fi','Jazz'})}
    if(($Spaetschicht -and $scores.Count -ne 12) -or ($Album -and $scores.Count -ne 26)){
        throw 'Bitte zuerst MusikChecks.py auf dem vollständigen Spielstand der Musik ausführen.'
    }
    $base=if($Spaetschicht){'Spätschicht'}else{'Werksradio'}
    $list=@('#EXTM3U')
    $lists=@{'Lo-Fi'=@('#EXTM3U');'Jazz'=@('#EXTM3U')}
    $titles=@("WaxMaxing · $base",'')
    if($Spaetschicht){
        $titles+='Alle zwölf Lieder sind etwa 11 dB leiser als die exportierten Spielaufnahmen.'
        $titles+='Öffne Spätschicht.m3u8 für das Album oder Lo-Fi.m3u8 und Jazz.m3u8 für je einen Sender.'
    }else{
        $titles+='Die vollständigen Spielaufnahmen vor Anwendung des Musikreglers.'
        $titles+='Öffne Werksradio.m3u8 für die vollständige Reihenfolge.'
    }
    $titles+=''
    $songs=@()
    $total=0.0
    foreach($score in $scores){
        $clip=$score.track
        $source=if($clip -eq 'sunrise'){Join-Path $root 'Assets/WaxMaxing/Resources/Werkklang/sunrise.wav'}else{Join-Path $radio "$clip.ogg"}
        if((Get-FileHash -LiteralPath $source).Hash -ne $score.sha256) { throw "Abweichende Musikversion $clip" }
        $title=$score.title
        $station=$score.station
        $seconds=[double]::Parse($score.seconds,$culture)
        $total+=$seconds
        $number=($songs.Count+1).ToString('00')
        if($Spaetschicht){
            $outName=if($clip -eq 'Magnetband'){'Bernstein-auf-Band'}elseif($clip -eq 'NachAcht'){'Bernstein-nach-acht'}else{$clip}
            $mp3=Join-Path $report "$outName.mp3"
            Write-QuietSong $source $mp3 $title $station "$number/12"
            $source=$mp3
        }
        $name="$number - $title"+[IO.Path]::GetExtension($source)
        $entry=@(('#EXTINF:'+[int][Math]::Round($seconds)+",$station - $title"),$name)
        $list+=$entry
        if($lists.ContainsKey($station)){$lists[$station]+=$entry}
        $titles+="$number   "+(Format-RadioTime $seconds)+"   $station   ·   $title"
        $songs+=,@($source,$name)
    }
    $titles+=''
    $titles+='Gesamtlänge   '+(Format-RadioTime $total)
    $lists["$base.m3u8"]=$list
    $lists['Titel.txt']=$titles
    $staged=[IO.Path]::GetFullPath($OutFile)+'.'+[guid]::NewGuid().ToString('N')+'.part'
    $zip=[IO.Compression.ZipFile]::Open($staged,[IO.Compression.ZipArchiveMode]::Create,[Text.Encoding]::UTF8)
    try {
        $songs+=,@((Join-Path $root 'Dokumentation/Lizenzen/Musik.txt'),'Mitwirkende.txt')
        $songs+=,@($cover,'cover.png')
        foreach($song in $songs){
            [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$song[0],"$base/"+$song[1],[IO.Compression.CompressionLevel]::NoCompression)
        }
        foreach($file in $lists.Keys){
            $leaf=if($file -in 'Lo-Fi','Jazz'){"$file.m3u8"}else{$file}
            $writer=[IO.StreamWriter]::new($zip.CreateEntry("$base/$leaf").Open(),[Text.UTF8Encoding]::new($false))
            try {foreach($line in $lists[$file]){$writer.WriteLine($line)}} finally {$writer.Dispose()}
        }
    } finally { $zip.Dispose() }
    Move-Item -LiteralPath $staged -Destination ([IO.Path]::GetFullPath($OutFile)) -Force
    $titles
    return
}

# Whole phrases starting on the downbeat. Alternate the two stations.
# Clip, BPM, beats, start bar (zero-based), number of bars, station, title
$tracks=@(
    @('Magnetband',74,4,16,4,'Lo-Fi','Bernstein auf Band'),
    @('NachAcht',128,4,4,8,'Jazz','Bernstein nach acht'),
    @('Dachrinne',69,4,16,4,'Lo-Fi','Regen am Gießhof'),
    @('Gleiscafe',116,4,20,4,'Jazz','Café am Gleis'),
    @('Gleislicht',82,4,16,4,'Lo-Fi','Letzte Bahn nach West'),
    @('Messing',144,4,24,8,'Jazz','Zwölf Takte Messing')
)
function Format-Seconds([double]$value){ $value.ToString('0.000000',[Globalization.CultureInfo]::InvariantCulture) }
$inputs=@()
$graph=@()
$timeline=@('Leise Hörprobe · WaxMaxing · Spätschicht','')
$cursor=0
$mix='s0'
for($i=0;$i -lt $tracks.Count;$i++){
    $clip,$bpm,$beats,$startBar,$bars,$station,$song=$tracks[$i]
    $bar=60.0*$beats/$bpm
    $join=if($i -eq 0){0.0}else{.23}
    $seconds=$bar*$bars+$join
    $start=$bar*$startBar-$join
    $inputs+='-threads','1','-ss',(Format-Seconds $start),'-i',(Join-Path $radio "$clip.ogg")
    $graph+="[$i`:a]atrim=duration=$(Format-Seconds $seconds),asetpts=PTS-STARTPTS[s$i]"
    if($i){
        $graph+="[$mix][s$i]acrossfade=d=0.23:c1=hsin:c2=hsin[m$i]"
        $mix='m'+$i
    }
    $timeline+=[timespan]::FromSeconds([math]::Round($cursor)).ToString('mm\:ss')+"   "+$station+"   ·   "+$song
    $cursor+=$bars*$bar
}
$graph+="[$mix]volume=.28,afade=in:d=0.09,afade=out:st=$(Format-Seconds ($cursor-.71)):d=0.71[out]"
& ffmpeg.exe -y -hide_banner -loglevel error -nostdin -filter_complex_threads 1 @inputs -threads 1 -i $cover -filter_complex ($graph -join ';') -map '[out]' -map "$($tracks.Count):v:0" -map_metadata -1 @art -c:a libmp3lame -b:a 192k -threads 1 -metadata 'artist=WaxMaxing Werksradio' -metadata 'album=Spätschicht' -metadata 'title=Lo-Fi und Jazz · Leise Hörprobe' $OutFile
if($LASTEXITCODE -ne 0){throw 'Der Werksradio-Mix ist fehlgeschlagen.'}
$timeline | Set-Content -LiteralPath ([IO.Path]::ChangeExtension($OutFile,'.txt')) -Encoding UTF8
$timeline
