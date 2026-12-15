# PT05 to PT05a and back, or PT05a to PT05b with -Music, PT05b to PT05c with -Jazz, PT05c to PT06b with -Expedition.
# Only the pure economy / terrain code runs. No Unity process or player data.
param([switch]$Music,[switch]$Jazz,[switch]$Expedition)
$ErrorActionPreference='Stop'
$root=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
$oldName=if($Expedition){'Lichtspiel-PT05c'}elseif($Jazz){'Lichtspiel-PT05b'}elseif($Music){'Lichtspiel-PT05a'}else{'Lichtspiel'}
$newName=if($Expedition){'Lichtspiel-PT06b'}elseif($Jazz){'Lichtspiel-PT05c'}elseif($Music){'Lichtspiel-PT05b'}else{'Lichtspiel-PT05a'}
$before=Join-Path $root "Builds/$oldName/Windows/WaxMaxing_Data/Managed"
$after=Join-Path $root "Builds/$newName/Windows/WaxMaxing_Data/Managed"
$compiler=Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
$dotnet=(Get-Command dotnet.exe -CommandType Application -ErrorAction Stop | Select-Object -First 1).Source
$base=(Get-Item -LiteralPath ([IO.Path]::GetTempPath())).FullName.TrimEnd([IO.Path]::DirectorySeparatorChar)
$work=Join-Path $base ('WaxMaxing-SaveCheck-'+[Guid]::NewGuid().ToString('N'))
$prior=Join-Path $work $oldName
$current=Join-Path $work $newName
$runtime=Join-Path $work 'Check.runtimeconfig.json'

function Invoke-WaxSaveProbe([string]$Folder,[string]$Mode,[string]$Destination) {
    & $dotnet exec --runtimeconfig $runtime (Join-Path $Folder 'Check.dll') $Mode $Destination
    if($LASTEXITCODE) {throw "Spielstandtest fehlgeschlagen ($Mode)."}
}

[void](New-Item -ItemType Directory -Path $work)
try {
    [void][IO.Directory]::CreateDirectory($prior)
    [void][IO.Directory]::CreateDirectory($current)
    $assembly='Assembly-CSharp.dll'
    Copy-Item -LiteralPath (Join-Path $before $assembly) -Destination $prior
    Copy-Item -LiteralPath (Join-Path $after $assembly) -Destination $current
    $check=Join-Path $prior 'Check.dll'
    # Windows ships the compiler. Use the player's netstandard facade only
    # at compile time. The .NET 8 runtime supplies the implementation.
    $api=Join-Path $before 'netstandard.dll'
    $game=Join-Path $prior $assembly
    & $compiler /nologo /target:exe /warnaserror+ /optimize+ /platform:x64 /codepage:65001 "/r:$api" "/r:$game" "/out:$check" (Join-Path $PSScriptRoot 'SaveUpgradeChecks.cs')
    if($LASTEXITCODE) { throw 'Spielstandtest konnte nicht kompiliert werden.' }
    Copy-Item -LiteralPath $check -Destination $current
    [IO.File]::WriteAllText($runtime,'{"runtimeOptions":{"tfm":"net8.0","rollForward":"LatestMajor","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}')
    Invoke-WaxSaveProbe $prior 'write' $work
    Invoke-WaxSaveProbe $current 'upgrade' $work
    Invoke-WaxSaveProbe $prior 'read' $work
    $a=Join-Path $prior 'Offers.txt'
    $b=Join-Path $current 'Offers.txt'
    Invoke-WaxSaveProbe $prior 'offers' $a
    Invoke-WaxSaveProbe $current 'offers' $b
    if((Get-FileHash -LiteralPath $a).Hash -ne (Get-FileHash -LiteralPath $b).Hash) {
        throw 'Freigaben, Konten oder Kaufentscheidungen weichen voneinander ab.'
    }
    "PASS $oldName / $newName exact purchase decisions and account balances"
} finally {
    $own=Get-Item -LiteralPath $work
    if($own.Parent.FullName -eq $base -and $own.FullName -eq $work -and $own.Name -match '^WaxMaxing-SaveCheck-[a-f0-9]{32}$' -and !($own.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        Remove-Item -LiteralPath $own.FullName -Recurse -Force
    }
}
