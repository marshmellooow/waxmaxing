param([string]$Player,[ValidateSet('Early','Scale','Campaign','Familiar','Craft')][string]$Scenario='Early')
$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$campaign=$Scenario -in 'Campaign','Familiar','Craft'
$stage=if ($Scenario -eq 'Craft') { 6 } elseif ($campaign) { 5 } elseif ($Scenario -eq 'Scale') { 4 } else { 3 }
$flag=if ($campaign) { '-waxCampaignCheck' } elseif ($Scenario -eq 'Scale') { '-waxScaleCheck' } else { '-waxShiftCheck' }
$marker=if ($campaign) { 'WAX_CAMPAIGN_' } elseif ($Scenario -eq 'Scale') { 'WAX_SCALE_' } else { 'WAX_SHIFT_' }
if (!$Player) {
    $Player=if($stage -eq 6) { Join-Path $root 'Builds/Revier/Windows/WaxMaxing.exe' } else { Join-Path $root "Builds/M$stage/Windows/WaxMaxing.exe" }
}
if (!(Test-Path -LiteralPath $Player -PathType Leaf)) { throw "M$stage-Player fehlt unter $Player." }
$buildFolder=(Get-Item -LiteralPath $Player).Directory.Parent.Name
if($buildFolder -match '^M([0-6])$') { $stage=[int]$Matches[1] }
$folder=Join-Path $root 'Reports/Logs'
[void][IO.Directory]::CreateDirectory($folder)
$log=Join-Path $folder ("M$stage-shift-"+[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss-fff')+'.log')
$paramsForPlayer=@('-batchmode','-nographics','-waxSilent',$flag,'-logFile',('"{0}"' -f $log))
if($Scenario -eq 'Familiar') { $paramsForPlayer+='-waxFamiliar' }
if($Scenario -eq 'Craft') { $paramsForPlayer+='-waxCraft' }
if(Get-Process -Name WaxMaxing,Unity,blender -ErrorAction SilentlyContinue) { throw 'Ein Spiel, Unity oder Blender läuft bereits.' }
$playerProcess=Start-Process -FilePath $Player -ArgumentList $paramsForPlayer -WindowStyle Hidden -PassThru
$timeout=if($campaign){1200000}else{300000}
if (!$playerProcess.WaitForExit($timeout)) {
    $playerProcess.Kill()
    throw "Zeitlimit der Spielprüfung erreicht. Protokoll: $log"
}
$events=Select-String -LiteralPath $log -Pattern ("^"+$marker)
$events | ForEach-Object Line
if ($playerProcess.ExitCode -ne 0 -or !(Select-String -LiteralPath $log -SimpleMatch 'WAX_TEST_AUDIO listener=0' -Quiet) -or
    !($events | Where-Object Line -Match ("^"+$marker+"PASS")) -or
    (Select-String -LiteralPath $log -Pattern ("^"+$marker+"FAIL|Exception:") -Quiet)) {
    throw "Schichttest fehlgeschlagen. Protokoll: $log"
}
if($campaign) {
    $line=($events | Where-Object Line -Match '^WAX_CAMPAIGN_PASS').Line
    $n=@{}
    foreach($match in [regex]::Matches($line,'(pad_mWu|harvested_mWu|deposited_mWu)=(\d+)')) {
        $n[$match.Groups[1].Value]=[long]$match.Groups[2].Value
    }
    if($n.Count -ne 3 -or $n.pad_mWu -le 0 -or $n.harvested_mWu+$n.pad_mWu -ne $n.deposited_mWu -or
       $line -notmatch 'crate=True' -or $line -notmatch 'zone_percent=100/100/100 completed=True') {
        throw "Warenfluss, Fund oder Abschluss nicht vollständig bestätigt. Protokoll: $log"
    }
}
