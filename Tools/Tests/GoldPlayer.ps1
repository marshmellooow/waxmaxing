param(
    [string]$Player,
    [string[]]$Checks,
    [switch]$AllFrames,
    [switch]$Temporary,
    [switch]$StopOnFailure,
    [switch]$WaitForWorkshop,
    [string]$StagedCampaign
)
$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
if (!$Player) {
    $choices=@('Builds/Lichtspiel-PT06b/Windows','Reports/Logs/Lichtspiel-PT06b/Builds/M6/Windows',
        'Builds/Lichtspiel-PT06a/Windows','Reports/Logs/Lichtspiel-PT06a/Builds/M6/Windows',
        'Builds/Lichtspiel-PT06/Windows','Reports/Logs/Lichtspiel-PT06/Builds/M6/Windows',
        'Builds/Lichtspiel-PT05c/Windows','Reports/Logs/Lichtspiel-PT05c/Builds/M6/Windows',
        'Builds/Lichtspiel-PT05b/Windows','Reports/Logs/Lichtspiel-PT05b/Builds/M6/Windows',
        'Builds/Lichtspiel-PT05a/Windows','Reports/Logs/Lichtspiel-PT05a/Builds/M6/Windows',
        'Builds/Lichtspiel/Windows','Reports/Logs/Lichtspiel/Builds/M6/Windows',
        'Builds/Revier/Windows','Reports/Logs/Revier/Builds/M6/Windows')
    foreach($path in $choices) {
        $Player=Join-Path $root ($path+'/WaxMaxing.exe')
        if(Test-Path -LiteralPath $Player -PathType Leaf) { break }
    }
}
$exe=(Resolve-Path -LiteralPath $Player).Path
if ((Split-Path -Leaf $exe) -ne 'WaxMaxing.exe') { throw 'Bitte einen gebauten Windows-Player angeben.' }
$available=@(
    'Opening','First','Basic','Gold','Atlas','CleanHud','PocketHelp','Roll','Fracture','Sun','Melt','Bench','Survey','Press','Runner','Master','Expert','SaveSlots','Completion','Feedback','QuickSolo',
    'Forge','Arcade','Quarry','Plumb','Fleet','Colleague','Studio','Honours','Shoulder','Motion',
    'Handbook','Refinement','Gamepad','Interface','Career','Express','Trail','Ride','Skate','Opponent','Cup',
    'Photo','Signs','Motor','MotorCampaign','MotorAuto','Save','Wire','Rehearsal',
    'Handwork','Cast','Cinema','Orbit','Foley','Spotify','GuestMotion','Journey','ToolWheel','Induction','WickGuide','Finale'
)
if (!$Checks) { $Checks=$available }
# Optional checks and media exports are also available on request.
$available+='Portraits','LichtFilm','Primer','WorkshopLessons','Atelier','MotorFilm','PocketFilm','RevierFilm','SpotifyLive','SpotifyRemote','SpotifyFilm','JourneyFilm'
$tests=@()
foreach ($check in $Checks) {
    foreach ($part in $check.Split(',')) {
        $n=[Array]::IndexOf($available,$part.Trim())
        if ($n -lt 0) { throw "Unbekannte Prüfung $part. Möglich sind $($available -join ', ')" }
        if ($available[$n] -notin $tests) { $tests+=$available[$n] }
    }
}
. (Join-Path $PSScriptRoot 'WorkshopIdle.ps1')
function Assert-FreeWorkshop {
    if($WaitForWorkshop) { Confirm-FreeWorkshop }
    elseif (Get-Process -Name WaxMaxing,Unity,blender -ErrorAction SilentlyContinue) {
        throw 'Ein Spiel, Unity-Editor oder Blender ist aktiv. Kein weiteres Programm gestartet.'
    }
}
Assert-FreeWorkshop
$id=[Guid]::NewGuid().ToString('N').Substring(0,8)
$parent=if($Temporary){[IO.Path]::GetTempPath()}else{Join-Path $root 'Reports/Logs'}
$folder=Join-Path $parent ('Goldschicht-'+[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss')+'-'+$id)
[void][IO.Directory]::CreateDirectory($folder)
"Protokolle unter $folder"
$lateChecks='Wire','Save','Rehearsal'
if (@($tests | Where-Object { $_ -in $lateChecks }).Count) {
    if (!$StagedCampaign) {
        Assert-FreeWorkshop
        $log=& (Join-Path $PSScriptRoot 'ShiftPlayer.ps1') -Player $exe -Scenario Craft
        $log | Set-Content -LiteralPath (Join-Path $folder 'Kampagne.txt') -Encoding UTF8
        $hit=[regex]::Match(($log -join [Environment]::NewLine),'WAX_CAMPAIGN_CREW_PROFILE .+[\\/]([0-9a-f]{32})[\\/]Startbereit')
        $StagedCampaign=$hit.Groups[1].Value
    }
    if ($StagedCampaign -notmatch '^[0-9a-f]{32}$') { throw 'Das Testrevier der abgeschlossenen Kampagne fehlt.' }
}
$times=[Diagnostics.Stopwatch]::StartNew()
$results=@()
foreach ($item in $tests) {
    Assert-FreeWorkshop
    $before=$times.Elapsed.TotalSeconds
    $where=Join-Path $folder $item
    [void][IO.Directory]::CreateDirectory($where)
    $log=Join-Path $where 'Player.log'
    $mode=if ($item -eq 'Basic') { 'First' } else { $item }
    $options=@('-waxSilent','-waxOffscreen','-force-d3d11','-screen-width','1280','-screen-height','720','-screen-fullscreen','0',
        '-waxVisualCheck',("-wax"+$mode+'Check'),'-waxUiAudit','-waxVisualDir',('"{0}"' -f $where),'-logFile',('"{0}"' -f $log))
    if (!$AllFrames) { $options+='-waxLeanProof' }
    if ($item -eq 'Basic') { $options+='-waxNoFan' }
    if ($item -in $lateChecks) { $options+='-waxStagedCampaign',$StagedCampaign }
    $proc=Start-Process -FilePath $exe -ArgumentList $options -WindowStyle Hidden -PassThru
    if (!$proc.WaitForExit(360000)) {
        $proc.Kill()
        $proc.WaitForExit()
        throw "Zeitüberschreitung bei $item. Siehe $log"
    }
    # Close our process handle before checking the next launch. Windows
    # can still list an exited Unity player while its last handle is open.
    $exitCode=$proc.ExitCode
    $proc.Dispose()
    if (!(Test-Path -LiteralPath $log -PathType Leaf)) { throw "Keine Protokolldatei bei $item." }
    $errors=@(Select-String -LiteralPath $log -Pattern 'WAX_VISUAL_FAIL|Exception:|Shader error|WAX_TEXT|Assertion failed|error CS|Werkklang fehlt|Can.t play a disabled audio source|AudioClip.*failed to load')
    $ok=$exitCode -eq 0 -and !$errors.Count -and (Select-String -LiteralPath $log -SimpleMatch 'WAX_VISUAL_PASS' -Quiet) -and (Select-String -LiteralPath $log -SimpleMatch 'WAX_TEST_AUDIO listener=0' -Quiet)
    $result=[pscustomobject]@{
        Pruefung=$item
        Bestanden=[bool]$ok
        Sekunden=[math]::Round($times.Elapsed.TotalSeconds-$before,2)
        Hinweis=($errors.Line -join ' | ')
    }
    $results+=$result
    $results | Export-Csv -Encoding UTF8 -LiteralPath (Join-Path $folder 'Ergebnisse.csv')
    "$item  $ok  $($result.Sekunden) s"
    if (!$ok -and $StopOnFailure) { break }
}
$failed=@($results | Where-Object { !$_.Bestanden })
if ($failed.Count) { throw "Prüfungen mit Befund $($failed.Pruefung -join ', '). Siehe $folder" }
"$($results.Count) Prüfungen in Folge bestanden. $folder"
