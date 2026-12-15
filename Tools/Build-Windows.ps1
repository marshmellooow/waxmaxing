param(
    [ValidateRange(0,6)][int]$Stage = 6,
    [switch]$Isolated,
    [switch]$WaitForWorkshop,
    [string]$OutputRoot,
    [string]$Editor = "$env:ProgramFiles\Unity\Hub\Editor\6000.3.29f1\Editor\Unity.exe"
)
$ErrorActionPreference = 'Stop'
$project = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
if (!$PSBoundParameters.ContainsKey('Editor') -and !(Test-Path -LiteralPath $Editor)) {
    $Editor = Join-Path $env:LOCALAPPDATA 'Programs\Unity\6000.3.29f1\Editor\Unity.exe'
}
if (!(Test-Path -LiteralPath $Editor)) { throw "Unity-Editor fehlt unter $Editor. Den Pfad mit -Editor angeben." }
$delivery = if($OutputRoot) { [IO.Path]::GetFullPath($OutputRoot) } else { $project }
$logDir = Join-Path $delivery 'Reports\Logs'
[void][IO.Directory]::CreateDirectory($logDir)
$buildLog = Join-Path $logDir "M$Stage-build.log"
$buildProject = $project
. (Join-Path $PSScriptRoot 'Tests/WorkshopIdle.ps1')
if($WaitForWorkshop) { Confirm-FreeWorkshop }
elseif(Get-Process -Name WaxMaxing,Unity,blender -ErrorAction SilentlyContinue) { throw 'Ein Spiel, Unity oder Blender läuft bereits.' }
if($Isolated) {
    $buildProject = Join-Path $env:TEMP ('WaxMaxing-Build-' + [Guid]::NewGuid().ToString('N').Substring(0,12))
    [void][IO.Directory]::CreateDirectory($buildProject)
    foreach($folder in @('Assets','Packages','ProjectSettings')) {
        Copy-Item -LiteralPath (Join-Path $project $folder) -Destination $buildProject -Recurse
    }
}
try {
    if($Stage -eq 6) {
        & (Join-Path $PSScriptRoot 'Tests/CheckRecordings.ps1') -AssetRoot (Join-Path $buildProject 'Assets')
    }
    $process = Start-Process -FilePath $Editor -ArgumentList @('-batchmode','-nographics','-quit','-projectPath',('"{0}"' -f $buildProject),'-buildTarget','Win64','-executeMethod','WaxMaxing.Editor.WindowsBuild.Build','-waxStage',$Stage,'-waxDeliveryRoot',('"{0}"' -f $delivery),'-logFile',('"{0}"' -f $buildLog)) -WindowStyle Hidden -PassThru -Wait
    if($Isolated -and $process.ExitCode -eq 0) {
        # Retain the editor-generated importer settings and GUIDs for newly authored source assets.
        $assetRoot=Join-Path $buildProject 'Assets'
        foreach($meta in (Get-ChildItem -LiteralPath $assetRoot -File -Filter '*.meta' -Recurse)) {
            $target=Join-Path $project $meta.FullName.Substring($buildProject.Length+1)
            if(!(Test-Path -LiteralPath $target) -and (Test-Path -LiteralPath $target.Substring(0,$target.Length-5))) {
                try { [IO.File]::Copy($meta.FullName,$target,$false) }
                catch [IO.IOException] { if(!(Test-Path -LiteralPath $target)) { throw } }
            }
        }
    }
}
finally {
    if($Isolated) {
        $snapshot=(Get-Item -LiteralPath $buildProject)
        $tmp=(Get-Item -LiteralPath $env:TEMP).FullName
        if($snapshot.Parent.FullName -eq $tmp -and $snapshot.Name -match '^WaxMaxing-Build-[0-9a-f]{12}$' -and
            !($snapshot.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
            [IO.Directory]::Delete($snapshot.FullName,$true)
        }
    }
}
$exe = Join-Path $delivery "Builds\M$Stage\Windows\WaxMaxing.exe"
if ($process.ExitCode -ne 0 -or !(Test-Path -LiteralPath $exe)) { throw "Unity-Build fehlgeschlagen. Protokoll: $buildLog" }
$process.Dispose()
$playerLog = Join-Path $logDir "M$Stage-start.log"
if($WaitForWorkshop) { Confirm-FreeWorkshop }
elseif(Get-Process -Name WaxMaxing,Unity,blender -ErrorAction SilentlyContinue) { throw 'Ein Spiel, Unity oder Blender läuft bereits.' }
$player = Start-Process -FilePath $exe -ArgumentList @('-batchmode','-nographics','-waxSilent','-waxSmoke','-logFile',('"{0}"' -f $playerLog)) -WindowStyle Hidden -PassThru
if (!$player.WaitForExit(90000)) { $player.Kill(); throw "Starttest abgelaufen: $playerLog" }
if ($player.ExitCode -ne 0 -or !(Select-String -LiteralPath $playerLog -SimpleMatch 'WAX_TEST_AUDIO listener=0' -Quiet) -or
    !(Select-String -LiteralPath $playerLog -SimpleMatch "WAX_READY_M$Stage" -Quiet) -or (Select-String -LiteralPath $playerLog -Pattern 'Exception:|Shader error' -Quiet)) { throw "Starttest fehlgeschlagen: $playerLog" }
$player.Dispose()
"Windows-Starttest bestanden: WaxMaxing M$Stage"
