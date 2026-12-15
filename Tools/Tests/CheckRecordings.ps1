# Fail before Unity imports an old recording or a duplicate from a sync conflict.
# The list is stamped by MusikChecks.py only after checking every transition.
param([string]$AssetRoot)
$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
if(!$AssetRoot) { $AssetRoot=Join-Path $root 'Assets' }
$res=Join-Path $AssetRoot 'WaxMaxing/Resources'
$manifest=Join-Path $root 'Tools/Art/Werksmusik/Drucke.sha256'
$expected=@{}
foreach($line in Get-Content -LiteralPath $manifest -Encoding UTF8) {
    if($line -notmatch '^([a-f0-9]{64})  (Werksradio/[a-z0-9]+\.ogg|Werkklang/sunrise\.wav)$') {
        throw 'Drucke.sha256 ist beschädigt.'
    }
    $key=$Matches[2]
    if($expected.ContainsKey($key)) { throw "Doppelter Eintrag $key" }
    $expected[$key]=$Matches[1]
}
$files=@(Get-ChildItem -LiteralPath (Join-Path $res 'Werksradio') -File -Filter '*.ogg')
if($files.Count -ne 25 -or $expected.Count -ne $files.Count+1 -or !$expected.ContainsKey('Werkklang/sunrise.wav')) {
    throw 'Unerwartete Anzahl von Radioaufnahmen. Bitte auf Synchronisierungskopien prüfen.'
}
foreach($entry in $expected.GetEnumerator()) {
    $file=Join-Path $res $entry.Key
    if(!(Test-Path -LiteralPath $file -PathType Leaf) -or
       (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash -ne $entry.Value) {
        throw ("Andere Musikfassung gefunden in "+$entry.Key+". Bitte den Export vergleichen oder nach einer gewollten Änderung MusikChecks.py --stamp ausführen.")
    }
}
"Alle $($expected.Count) geprüften Musikdateien stimmen mit dem Export überein."
