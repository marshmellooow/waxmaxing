param([ValidateRange(2,4)][int]$Spieler = 2)
$ErrorActionPreference = 'Stop'
$project = Split-Path -Parent $PSScriptRoot
$exe = Join-Path $project 'Builds\Gussatelier\Windows\WaxMaxing.exe'
if (!(Test-Path -LiteralPath $exe -PathType Leaf)) { $exe = Join-Path $project 'Builds\Goldschicht\Windows\WaxMaxing.exe' }
if (!(Test-Path -LiteralPath $exe -PathType Leaf)) { $exe = Join-Path $project 'Builds\M6\Windows\WaxMaxing.exe' }
if (!(Test-Path -LiteralPath $exe -PathType Leaf)) { throw "Lokaler Windows-Build fehlt unter $exe" }
function Test-WorkshopPort {
    $network=[Net.NetworkInformation.IPGlobalProperties]::GetIPGlobalProperties()
    return $network.GetActiveUdpListeners().Port -contains 7777
}
if (Test-WorkshopPort) { throw 'UDP 7777 ist bereits belegt. Eine laufende lokale Schicht zuerst beenden.' }
for ($seat=1; $seat -le $Spieler; $seat++) {
    $log=Join-Path $env:TEMP ("WaxMaxing-Lokal-"+$PID+"-"+$seat+".log")
    $arguments = @('-waxLocalSeat',$seat,'-screen-fullscreen',0,'-screen-width',960,'-screen-height',640,'-logFile',('"{0}"' -f $log))
    $process = Start-Process -FilePath $exe -ArgumentList $arguments -WindowStyle Normal -PassThru
    Write-Output $process
    if ($seat -eq 1) {
        $deadline = (Get-Date).AddSeconds(60)
        while (!(Test-WorkshopPort)) {
            if ($process.HasExited -or (Get-Date) -gt $deadline) { throw 'Der lokale Host konnte die Werkstatt nicht öffnen.' }
            Start-Sleep -Milliseconds 300
        }
    }
}
