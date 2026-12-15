# Local to this checkout. Only run after reviewing .githooks and Tools/Git.
$ErrorActionPreference='Stop'
function Set-WaxRepositoryOption([string]$Name,[string]$Value) {
    git config --local $Name $Value
    if ($LASTEXITCODE -ne 0) { throw "Git option failed: $Name" }
}
Push-Location (Join-Path $PSScriptRoot '..')
try {
    if (!(Test-Path -LiteralPath '.git')) { throw 'No Git checkout found.' }
    Set-WaxRepositoryOption user.useConfigOnly 'true'
    $currentHooks=git config --get core.hooksPath
    if (!$currentHooks) { Set-WaxRepositoryOption core.hooksPath '.githooks' }
    elseif ($currentHooks -ne '.githooks') {
        Write-Warning 'Existing hooks retained. Check that they also run the project hooks in .githooks.'
    }
    Set-WaxRepositoryOption core.longpaths 'true'
    Set-WaxRepositoryOption core.autocrlf 'false'
    Set-WaxRepositoryOption filter.wax-settings.clean 'sh Tools/Git/clean-settings'
    Set-WaxRepositoryOption filter.wax-settings.smudge 'cat'
    Set-WaxRepositoryOption filter.wax-settings.required 'true'
    'WaxMaxing Git settings installed in this checkout.'
}
finally { Pop-Location }
