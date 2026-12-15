param(
    [switch]$FromCheckedBuild,
    [switch]$ArchiveOnly,
    [switch]$VerifyArchive,
    [switch]$Isolated,
    [switch]$Online,
    [switch]$RequireFeedback,
    [switch]$Finale,
    [switch]$Fuhrpark,
    [switch]$Revier,
    [switch]$Lichtspiel,
    [switch]$Spotify,
    [string]$OutputName='Gussatelier'
)
$ErrorActionPreference='Stop'
$lichtspielEdition='PT06b'
$lichtspielName='Lichtspiel-'+$lichtspielEdition
if($ArchiveOnly -and (!$FromCheckedBuild -or $VerifyArchive)) { throw 'Für -ArchiveOnly den geprüften Build mit -FromCheckedBuild auswählen.' }
if($VerifyArchive) { $FromCheckedBuild=$true }
if($Online -and !$PSBoundParameters.ContainsKey('OutputName')) { $OutputName='OnlineKoop' }
if($Finale -and !$PSBoundParameters.ContainsKey('OutputName')) { $OutputName='Finale' }
if($Spotify -and $Lichtspiel) { throw 'Bitte nur eine Edition auswählen.' }
if($Spotify -or $Lichtspiel) { $Revier=$true }
if(($Fuhrpark -and $Finale) -or ($Revier -and ($Fuhrpark -or $Finale))) { throw 'Bitte nur eine Edition auswählen.' }
if($Revier -and !$PSBoundParameters.ContainsKey('OutputName')) { $OutputName=if($Lichtspiel){$lichtspielName}else{'Revier'} }
if($Spotify -and !$PSBoundParameters.ContainsKey('OutputName')) { $OutputName='Spotify' }
if($Fuhrpark -and !$PSBoundParameters.ContainsKey('OutputName')) { $OutputName='Fuhrpark' }
if($OutputName -notmatch '^[\p{L}\d][\p{L}\d._-]{0,62}$' -or $OutputName.EndsWith('.')) { throw 'Einen einfachen Ausgabenamen wählen.' }
$project=(Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$work=if($Lichtspiel) { Join-Path $project ("Reports/Logs/"+$lichtspielName) } elseif($Spotify) { Join-Path $project 'Reports/Logs/Spotify' } elseif($Revier) { Join-Path $project 'Reports/Logs/Revier' } elseif($Fuhrpark) { Join-Path $project 'Reports/Logs/Fuhrpark' } elseif($Finale) { Join-Path $project 'Reports/Logs/Finale' } elseif($Online) { Join-Path $project 'Reports/Logs/OnlineKoop' } else { Join-Path $project 'Reports/Logs/Schriftguss' }
$source=Join-Path $work 'Builds/M6/Windows'
$release=Join-Path $project ('Builds/'+$OutputName)
if(!$VerifyArchive -and (Test-Path -LiteralPath $release)) {
    $release+='-'+(Get-Date -Format 'yyyyMMdd-HHmmss')
}
if(!$VerifyArchive -and (Test-Path -LiteralPath $release)) { throw 'Am Ausgabeort ist bereits ein Build vorhanden.' }
. (Join-Path $PSScriptRoot 'Tests/WorkshopIdle.ps1')
function Assert-FreeWorkshop {
    if($Lichtspiel) { Confirm-FreeWorkshop }
    elseif(Get-Process -Name WaxMaxing,Unity,blender -ErrorAction SilentlyContinue) {
        throw 'Spiel, Unity oder Blender ist aktiv. Kein weiteres Programm gestartet.'
    }
}
if(!$ArchiveOnly) { Assert-FreeWorkshop }
if($FromCheckedBuild -and $Lichtspiel) { & (Join-Path $PSScriptRoot 'Tests/CheckRecordings.ps1') }
if(!$FromCheckedBuild) {
    & (Join-Path $PSScriptRoot 'Build-Windows.ps1') -Stage 6 -OutputRoot $work -Isolated:$Isolated -WaitForWorkshop:$Lichtspiel
}
$log=Join-Path $work 'Reports/Logs/M6-start.log'
$exe=Join-Path $source 'WaxMaxing.exe'
if(!(Test-Path -LiteralPath $exe) -or !(Test-Path -LiteralPath $log) -or
   !(Select-String -LiteralPath $log -SimpleMatch 'WAX_TEST_AUDIO listener=0' -Quiet) -or
   !(Select-String -LiteralPath $log -SimpleMatch 'WAX_READY_M6' -Quiet) -or
   (Select-String -LiteralPath $log -Pattern 'Exception:|Shader error' -Quiet) -or
   (Get-Item -LiteralPath $log).LastWriteTimeUtc -lt (Get-Item -LiteralPath $exe).LastWriteTimeUtc) {
    throw 'Kein aktueller Windows-Starttest vorhanden.'
}
if(Get-ChildItem -LiteralPath $source -Directory -Filter '*DoNotShip*' -Recurse) { throw 'Debugsymbole im Lieferordner.' }
if($Revier) {
    $assembly=Join-Path $source 'WaxMaxing_Data/Managed/Assembly-CSharp.dll'
    $stamp=(Get-Item -LiteralPath $log).LastWriteTimeUtc
    if(!(Test-Path -LiteralPath $assembly -PathType Leaf) -or (Get-Item -LiteralPath $assembly).LastWriteTimeUtc -gt $stamp) {
        throw 'Das Spiel wurde nach dem Starttest geändert.'
    }
    $edition=if($Lichtspiel){$lichtspielEdition}else{'PT04'}
    $helpName=if($Lichtspiel){'Lichtspiel'}else{'Wegweiser'}
    $helpSheet="output/pdf/$helpName-$edition.pdf"
    $form="output/pdf/FAQ-und-Feedback-$edition.pdf"
    $instructions="Dokumentation/Online-Koop-$edition.txt"
    foreach($required in @("Dokumentation/$helpName.md",$instructions,'Dokumentation/Spotify.md',$helpSheet,$form)) {
        if(!(Test-Path -LiteralPath (Join-Path $project $required) -PathType Leaf)) { throw "Fehlt im Paket $required" }
    }
}
$windows=Join-Path $release 'Windows'
if($RequireFeedback -and !$Lichtspiel) { throw 'Die Formularprüfung gehört zur Ausgabe Lichtspiel.' }
if($Lichtspiel) {
    # Validate what Unity actually built. A misplaced edit or results link
    # would still leak via the ZIP even when the game refuses to open it.
    $stream=Join-Path $(if($VerifyArchive){$windows}else{$source}) 'WaxMaxing_Data/StreamingAssets'
    $feedback=Join-Path $stream 'Feedback.txt'
    $participant=''
    if(Test-Path -LiteralPath $feedback -PathType Leaf) {
        $participant=[IO.File]::ReadAllText($feedback).Trim()
        if($participant -and $participant -cnotmatch '^https://cryptpad\.fr/form/#/2/form/view/[A-Za-z0-9+_-]{43,44}/?$') {
            throw 'Feedback.txt darf nur einen CryptPad-Teilnahmelink enthalten.'
        }
    }
    if($RequireFeedback -and !$participant) { throw 'Der Teilnahmelink fehlt im Windows-Spiel.' }
    $configured=Join-Path $project 'Assets/StreamingAssets/Feedback.txt'
    $expected=if(Test-Path -LiteralPath $configured){[IO.File]::ReadAllText($configured).Trim()}else{''}
    if(!$VerifyArchive -and $participant -cne $expected) { throw 'Der Teilnahmelink wurde nach dem Build geändert. Bitte neu bauen.' }
    if((Test-Path -LiteralPath $stream) -and (Get-ChildItem -LiteralPath $stream -Recurse -File |
        Where-Object { $_.Name -match 'Verwaltung|Antworten|Administrator|\.wax$|\.bak$|\.wxc$' })) {
        throw 'Lokale Daten in StreamingAssets. Bitte vor dem Verpacken entfernen.'
    }
}
# ArchiveOnly may copy the already tested files while someone plays. It never
# runs a build or a player. VerifyArchive later checks this very same ZIP.
if(!$VerifyArchive) {
[void][IO.Directory]::CreateDirectory($release)
Copy-Item -LiteralPath $source -Destination $windows -Recurse
if($Revier -or $Fuhrpark) {
    if($Revier) {
        Copy-Item -LiteralPath (Join-Path $project "Dokumentation/$helpName.md") -Destination (Join-Path $windows 'SPIELHILFE.md')
        Copy-Item -LiteralPath (Join-Path $project 'Dokumentation/Spotify.md') -Destination $windows
        Copy-Item -LiteralPath (Join-Path $project $helpSheet) -Destination (Join-Path $windows "$helpName.pdf")
    } else {
        Copy-Item -LiteralPath (Join-Path $project 'Dokumentation/Fuhrpark.md') -Destination (Join-Path $windows 'SPIELHILFE.md')
        Copy-Item -LiteralPath (Join-Path $project 'output/pdf/Fuhrpark-PT03.pdf') -Destination (Join-Path $windows 'Fuhrpark.pdf')
        Copy-Item -LiteralPath (Join-Path $project 'Dokumentation/Gussatelier.md') -Destination (Join-Path $windows 'GUSSATELIER.md')
    }
    # Local convenience for listening-sensitive playtests. Keep it outside the
    # shared ZIP. -waxSilent only affects this process, never the saved sliders.
    $silent=@'
@echo off
setlocal
for %%P in (WaxMaxing.exe Unity.exe blender.exe) do (
    tasklist /FI "IMAGENAME eq %%P" /NH | findstr /I /L /C:"%%P" >nul
    if not errorlevel 1 (
        echo %%P ist bereits aktiv. Bitte zuerst beenden.
        pause
        exit /b 1
    )
)
start "" /D "%~dp0Windows" "%~dp0Windows\WaxMaxing.exe" -waxSilent
'@
    [IO.File]::WriteAllText((Join-Path $release 'WaxMaxing-Stumm.cmd'),($silent -replace '\r?\n',"`r`n")+"`r`n",[Text.Encoding]::ASCII)
} else {
    Copy-Item -LiteralPath (Join-Path $project 'Dokumentation/Gussatelier.md') -Destination (Join-Path $windows 'SPIELHILFE.md')
}
if(!$Revier) {
    Copy-Item -LiteralPath (Join-Path $project 'output/pdf/Spielbogen.pdf') -Destination (Join-Path $windows 'Spielbogen.pdf')
}
if($Online -or $Finale -or $Fuhrpark -or $Revier) {
    if(!$Revier) {
        $form=if($Fuhrpark){'output/pdf/FAQ-und-Feedback-PT03.pdf'}else{'output/pdf/FAQ-und-Feedback-PT02.pdf'}
        $instructions=if($Fuhrpark){'Dokumentation/Online-Koop-PT03.txt'}else{'Dokumentation/Online-Koop.txt'}
    }
    Copy-Item -LiteralPath (Join-Path $project $form) -Destination (Join-Path $windows 'FAQ-und-Feedback.pdf')
    $guide=[IO.File]::ReadAllText((Join-Path $project $instructions))
    if($Finale) { $guide=$guide.Replace('PT02','PT02b') }
    [IO.File]::WriteAllText((Join-Path $windows 'ONLINE-KOOP.txt'),$guide)
}
Copy-Item -LiteralPath (Join-Path $project 'Dokumentation/Lizenzen') -Destination (Join-Path $windows 'Lizenzen') -Recurse
Copy-Item -LiteralPath (Join-Path $project 'Dokumentation/Unity-URP-Vorlage-Lizenz.md') -Destination (Join-Path $windows 'Lizenzen')
# Include the original texts for the package versions in this project's lockfile.
# Never copy a package, source folder, or licensed model into the distribution.
$lock=(Get-Content -LiteralPath (Join-Path $project 'Packages/packages-lock.json') -Raw | ConvertFrom-Json).dependencies
$cache=Join-Path $project 'Library/PackageCache'
if(Test-Path -LiteralPath $cache -PathType Container) {
    foreach($package in Get-ChildItem -LiteralPath $cache -Directory) {
        $descriptor=Join-Path $package.FullName 'package.json'
        if(!(Test-Path -LiteralPath $descriptor -PathType Leaf)) { continue }
        $meta=Get-Content -LiteralPath $descriptor -Raw | ConvertFrom-Json
        $name=$meta.name
        if($name -notmatch '^com\.unity\.[a-z0-9._-]+$' -or $lock.$name.version -ne $meta.version) { continue }
        foreach($paper in Get-ChildItem -LiteralPath $package.FullName -File) {
            if($paper.Name -notmatch '^(LICENSE|Third[ _-]?Party[ _-]?Notices)\.(md|txt)$') { continue }
            $shelf=Join-Path $windows ('Lizenzen/Unity/'+$name)
            [void][IO.Directory]::CreateDirectory($shelf)
            Copy-Item -LiteralPath $paper.FullName -Destination $shelf
        }
    }
}
}
$zipName=if($Lichtspiel) { 'WaxMaxing-'+$lichtspielName+'-Win64.zip' } elseif($Spotify) { 'WaxMaxing-Spotify-Win64.zip' } elseif($Revier) { 'WaxMaxing-Wegweiser-PT04-Win64.zip' } elseif($Fuhrpark) { 'WaxMaxing-Fuhrpark-PT03-Win64.zip' } elseif($Finale) { 'WaxMaxing-Finale-PT02b-Win64.zip' } elseif($Online) { 'WaxMaxing-Online-PT02-Win64.zip' } else { 'WaxMaxing-'+$OutputName+'-Windows-x64.zip' }
$zip=Join-Path $release $zipName
Add-Type -AssemblyName System.IO.Compression.FileSystem
if(!$VerifyArchive) { [IO.Compression.ZipFile]::CreateFromDirectory($windows,$zip,[IO.Compression.CompressionLevel]::Optimal,$true) }
$hash=(Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
$sum=$hash+'  '+[IO.Path]::GetFileName($zip)
if(!$VerifyArchive) {
    [IO.File]::WriteAllText(($zip+'.sha256'),($sum+[Environment]::NewLine))
} elseif([IO.File]::ReadAllText($zip+'.sha256').TrimEnd() -cne $sum -or
         (Get-FileHash -LiteralPath (Join-Path $windows 'WaxMaxing_Data/Managed/Assembly-CSharp.dll')).Hash -ne
         (Get-FileHash -LiteralPath (Join-Path $source 'WaxMaxing_Data/Managed/Assembly-CSharp.dll')).Hash) {
    throw 'Die Prüfsumme oder die Spielversion im Archiv weicht ab.'
}
$files=Get-ChildItem -LiteralPath $windows -File -Recurse -Force
$size=($files | Measure-Object Length -Sum).Sum
if($size -gt 500000000) { throw 'Windows-Ordner größer als 500 MB.' }
if($ArchiveOnly) {
    [pscustomobject]@{ Archiv=$zip; SHA256=$hash; Starttest='Ausstehend (-VerifyArchive)' } | Format-List
    return
}
# Extract our own archive under a fresh temporary directory. Verify every
# shipped file and boot from that copy with a throwaway player profile.
$testDir=Join-Path ([IO.Path]::GetTempPath()) ('WaxMaxing-Packtest-'+[Guid]::NewGuid().ToString('N'))
[IO.Compression.ZipFile]::ExtractToDirectory($zip,$testDir)
$copy=Join-Path $testDir 'Windows'
if((Get-ChildItem -LiteralPath $copy -File -Recurse -Force | Measure-Object).Count -ne $files.Count) { throw 'Anzahl der Dateien im Archiv abweichend.' }
foreach($item in $files) {
    $name=$item.FullName.Substring($windows.Length+1)
    if((Get-FileHash -LiteralPath $item.FullName).Hash -ne (Get-FileHash -LiteralPath (Join-Path $copy $name)).Hash) {
        throw "Archivinhalt weicht ab bei $name"
    }
}
Assert-FreeWorkshop
$checked=Join-Path $release 'Packtest.log'
$player=Start-Process -FilePath (Join-Path $copy 'WaxMaxing.exe') -ArgumentList @('-batchmode','-nographics','-waxSilent','-waxSmoke','-logFile',('"{0}"' -f $checked)) -WindowStyle Hidden -PassThru
if(!$player.WaitForExit(90000)) { $player.Kill(); throw 'Zeitüberschreitung beim Archivtest.' }
if($player.ExitCode -ne 0 -or !(Select-String -LiteralPath $checked -SimpleMatch 'WAX_READY_M6' -Quiet) -or
    !(Select-String -LiteralPath $checked -SimpleMatch 'WAX_TEST_AUDIO listener=0' -Quiet) -or
    (Select-String -LiteralPath $checked -Pattern 'Exception:|Shader error' -Quiet)) { throw 'Archivstart fehlgeschlagen.' }
if($Revier) {
    $player.Dispose()
    # Check the relief, HUD, playback sheets and local music overlay on the
    # extracted copy. Spotify uses synthetic tracks. One silent player at a time.
    $visual=@('Atlas','CleanHud','PocketHelp','Spotify')
    if($Lichtspiel) { $visual+='Opening','ToolWheel','Induction','First','Basic','Gamepad','Signs','Quarry','Plumb','WickGuide','Handbook','Master','Expert','SaveSlots','Completion','Feedback','QuickSolo','Refinement','Survey','Journey','GuestMotion','Motor','MotorAuto','Bench','Foley','Arcade','Express','Finale','Handwork','Cast','Orbit','Cinema','Shoulder','Cup' }
    & (Join-Path $PSScriptRoot 'Tests/GoldPlayer.ps1') -Player (Join-Path $copy 'WaxMaxing.exe') -Checks $visual -StopOnFailure -WaitForWorkshop:$Lichtspiel
}
if($Online) {
    # Use one game process with isolated test profiles for the live Relay check.
    Assert-FreeWorkshop
    $relayLog=Join-Path $release 'Relaytest.log'
    $relay=Start-Process -FilePath (Join-Path $copy 'WaxMaxing.exe') -ArgumentList @('-batchmode','-nographics','-waxSilent','-waxRelayCheck','-logFile',('"{0}"' -f $relayLog)) -WindowStyle Hidden -PassThru
    if(!$relay.WaitForExit(240000)) { $relay.Kill(); $relay.WaitForExit(); throw 'Zeitlimit beim Relay-Test erreicht.' }
    if($relay.ExitCode -ne 0 -or (Select-String -LiteralPath $relayLog -Pattern 'WAX_RELAY_FAIL|Exception:|Shader error|Assertion failed' -Quiet)) {
        throw "Relay-Test fehlgeschlagen. Siehe $relayLog"
    }
    foreach($marker in @('WAX_TEST_AUDIO listener=0','WAX_RELAY_HOST dtls=bound codeLength=6','WAX_RELAY_JOIN dtls=bound players=2',
                         'WAX_RELAY_SYNC revision=1 duplicateSafe=True','WAX_RELAY_FOUR players=4 dtls=4',
                         'WAX_RELAY_CLOSED guests=3','WAX_RELAY_REVERSE guestFlow=True localSaveIntact=True',
                         'WAX_RELAY_EXPIRED returnedToLobby=True','WAX_RELAY_PASS reconnect=True saved=True hostClosed=True lanAfterRelay=True')) {
        if(!(Select-String -LiteralPath $relayLog -SimpleMatch $marker -Quiet)) { throw "Fehlender Testnachweis $marker in $relayLog" }
    }
    if($Lichtspiel -and !(Select-String -LiteralPath $relayLog -Pattern 'WAX_RELAY_BAY players=4 seed=\S+ x=\d+ z=\d+' -Quiet)) {
        throw 'Der gemeinsame Fundort wurde mit vier Personen nicht bestätigt.'
    }
    if($Lichtspiel -and !(Select-String -LiteralPath $relayLog -SimpleMatch 'WAX_RELAY_WICK players=4 guestChoice=18 lateChoiceIgnored=True sameYield=True' -Quiet)) {
        throw 'Die gemeinsame Ringwahl und der Ertrag an der Dochtgabel fehlen.'
    }
    if($Lichtspiel -and !(Select-String -LiteralPath $relayLog -SimpleMatch 'WAX_RELAY_CAST players=4 looks=8 grips=True' -Quiet)) {
        throw 'Figuren und Griffe im Online-Koop fehlen.'
    }
    if($Lichtspiel -and !(Select-String -LiteralPath $relayLog -Pattern 'WAX_RELAY_JUMP samples=\d+ peakCm=\d+ corrections=0' -Quiet)) {
        throw 'Sprung des Gastes ohne Positionsrücksetzung über Relay fehlt.'
    }
    if($Lichtspiel -and !(Select-String -LiteralPath $relayLog -Pattern 'WAX_RELAY_JUMP samples=\d+ peakCm=\d+ corrections=0 players=4 mining=True' -Quiet)) {
        throw 'Gastbewegung bei laufendem Abbauplan fehlt im Archivtest.'
    }
    if($Lichtspiel -and !(Select-String -LiteralPath $relayLog -Pattern 'WAX_RELAY_PACK savedPayloadBytes=[1-9]\d*' -Quiet)) {
        throw 'Komprimierte Werkstattdaten über Relay fehlen.'
    }
    if($Lichtspiel -and !(Select-String -LiteralPath $relayLog -SimpleMatch 'WAX_RELAY_FURNACE players=2 blocked=2050 ready=4400 suggested=True paid=430 rate=8000' -Quiet)) {
        throw 'Doppelschnecke im Online-Koop nicht bestätigt.'
    }
    if(($Fuhrpark -or $Revier) -and !(Select-String -LiteralPath $relayLog -SimpleMatch 'WAX_RELAY_MOTOR players=4 equal=True goldLine=True' -Quiet)) {
        throw 'Fahrzeugabgleich über Relay fehlt.'
    }
    if(($Fuhrpark -or $Revier) -and !(Select-String -LiteralPath $relayLog -SimpleMatch 'WAX_RELAY_PLAN players=4 hostOnly=True rejoined=True saved=True site=True' -Quiet)) {
        throw 'Auftragsstand über Relay fehlt.'
    }
    'Online-Koop aus der entpackten ZIP mit vier Profilen bestanden.'
}
$created=Get-Item -LiteralPath $testDir
if($created.FullName -eq [IO.Path]::GetFullPath($testDir) -and
   $created.Parent.FullName -eq (Get-Item -LiteralPath ([IO.Path]::GetTempPath())).FullName.TrimEnd([IO.Path]::DirectorySeparatorChar) -and
   $created.Name -match '^WaxMaxing-Packtest-[a-f0-9]{32}$' -and !($created.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
    [IO.Directory]::Delete($created.FullName,$true)
} else { throw 'Der angelegte Prüfpfad ist unerwartet. Die Kopie bleibt erhalten.' }
[pscustomobject]@{
    Player=(Join-Path $windows 'WaxMaxing.exe')
    WindowsBytes=$size
    GepruefteDateien=$files.Count
    Archiv=$zip
    ArchivBytes=(Get-Item -LiteralPath $zip).Length
    SHA256=$hash
    Starttest='Bestanden'
} | Format-List
