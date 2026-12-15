# WaxMaxing aus dem Quellcode starten

Die öffentliche Fassung enthält das Unity-Projekt, die eigenen Modelle, Spielgrafiken, Musik, Skripte und Tests. Zwei lizenzierte Modellpakete, lokale Unity-Zuordnungen und der Teilnahme-Link der Testrunde bleiben beim jeweiligen Entwickler. Die fertige Test-ZIP enthält das spielbare Ergebnis. Für die ZIP ist kein Import nötig.

## 1 · Werkzeuge

Installiere **Unity 6000.3.29f1** mit Windows Build Support und Python 3.9 oder neuer. Die Befehle unten laufen in PowerShell im Projektordner. Sind mehrere Python-Versionen installiert, funktioniert auch `py -3` anstelle von `python`. Aktiviere für eigene Commits nach Durchsicht der Skripte die [lokalen Git-Regeln](Versionierung.md).

## 2 · Modelle aus dem eigenen Unity-Konto beziehen

| Paket | Verwendete Version | Inhalt im Projekt |
| --- | --- | --- |
| [Low-poly Industrial Pack](https://assetstore.unity.com/packages/3d/props/low-poly-industrial-pack-397642) | Donthrukat 1.0 | Zehn Hallenobjekte, das gemeinsame Modell, ein URP-Material und der Farbatlas |
| [Star Sparrow Modular Spaceship](https://assetstore.unity.com/packages/3d/vehicles/space/star-sparrow-modular-spaceship-73167) | Ebal Studios 6.0 | Variante 26 in Weiß samt Mesh, Material, Texturen, Shader und Untergraphen |

1. Nimm die Pakete über das eigene Konto in **My Assets** auf. Beachte die Lizenz der jeweiligen Angebotsseite. [Bausteine und Prüfsummen](Bausteine.md) dokumentiert die Versionen.
2. Lade beide Originalpakete im [Unity Package Manager](https://docs.unity.com/en-us/engine/6000.0/manual/packages-list/managing-packages-window/upm-ui-actions-ap/upm-ui-import) unter **My Assets → Download** herunter. Verwende dafür bei Bedarf ein leeres Projekt. Den anschließenden Komplettimport überspringen, damit keine doppelten GUIDs entstehen. Schließe Unity.
3. Starte den selektiven Import aus dem geklonten Projekt.

```powershell
python Tools/Restore-LocalAssets.py
python Tools/Restore-LocalAssets.py --check
```

Der Import sucht unter Windows im Unity-Cache `%APPDATA%\Unity\Asset Store-5.x`. Mit `--cache "D:\Unity-Pakete"` kannst du ein anderes Verzeichnis mit den beiden Originaldateien angeben. Die SHA-256-Werte beider Pakete müssen mit den dokumentierten Versionen übereinstimmen. Fehlt eine Datei oder weicht eine bereits vorhandene lokale Datei ab, meldet das Skript die Ursache und lässt die Dateien unverändert.

Das Skript stellt **31 Assets und 31 zugehörige .meta-Dateien** her, setzt die Hallenobjekte auf das mitgelieferte URP-Material und aktualisiert das Schiffsmaterial für diese Unity-Version. Die vier Zielordner `Art/Donthrukat`, `Resources/Industrial`, `Resources/Finale` und `ThirdParty/StarSparrow` unter `Assets/WaxMaxing` sind vom Git-Export ausgeschlossen. Die Prüfoption vergleicht alle 62 Dateien bytegenau.

## 3 · Lokal bauen und stumm prüfen

Öffne das Projekt im Unity Hub, lasse die Paketauflösung und den Erstimport fertig werden und schließe den Editor wieder. Die Versionen der Unity-Pakete stehen in [manifest.json](../Packages/manifest.json) und [packages-lock.json](../Packages/packages-lock.json). Für den Windows-Build reicht das vorhandene Spielmaterial. Eine Neuberechnung der Blender-Modelle und Musik ist optional.

```powershell
.\Tools\Build-Windows.ps1 -Stage 6 -WaitForWorkshop
.\Tools\Tests\GoldPlayer.ps1 -Player .\Builds\M6\Windows\WaxMaxing.exe -Checks 'Opening,QuickSolo,SaveSlots,Completion,Feedback' -WaitForWorkshop
```

Falls Unity an einem anderen Ort installiert ist, übergib den Pfad zur Unity.exe mit `-Editor`. Das erste Skript startet nach dem Build einen stummen Starttest. Der zweite Befehl prüft die Menüs, Spielstände und das Finale nacheinander in isolierten Profilen. Für einen eigenen Test aus dem Ordner `Builds\M6\Windows` den Befehl `.\WaxMaxing.exe -waxSilent` verwenden.

Der Test `Opening` prüft den Programmstart, den Übergang zum Menü, das Überspringen und die Darstellung mit ruhigen Lichteffekten. Mit `-AllFrames` prüft er zusätzlich 4:3 und 21:9. Der Vorspann nutzt den Druckbogen und die Bildfolge in `Resources/Auftakt.bytes`. Er benötigt keinen separaten Videoplayer.

## 4 · Optionale Dienste

- **Online-Koop** benötigt eine eigene Unity-Cloud-Zuordnung unter [Edit → Project Settings → Services](https://docs.unity.com/en-us/engine/6000.3/manual/unity-editor/editor-settings-reference/comp-manager-group/services-settings) und den Zugang zu Authentication und [Relay](https://docs.unity.com/en-us/mps-sdk). Solo und Direkt / LAN laufen unabhängig davon. Alle Mitglieder der Online-Gruppe verwenden denselben Build und dasselbe Cloud-Projekt. Die Zuordnung wird beim Vormerken in Git entfernt.
- **Feedback** liest beim Start einen CryptPad-Teilnahmelink aus `Assets/StreamingAssets/Feedback.txt`. Lege den Ordner und die Textdatei bei Bedarf lokal an. Kopiere ausschließlich den Link für Teilnehmende hinein, ohne weiteren Text. Ein bereits gebautes Spiel liest `Windows/WaxMaxing_Data/StreamingAssets/Feedback.txt`. Fehlt ein gültiges Ziel, kann `FAQ-und-Feedback.pdf` neben der EXE als Alternative dienen. Fehlen beide Ziele, öffnet das Spiel keine externe Seite. Verwaltungslinks und Antworten gehören ausschließlich in private Ablagen.
- **Lokale Ausgaben** unter `Builds`, `Reports` und `output` entstehen außerhalb der Versionsverwaltung. Ältere Prüfberichte und Anhänge in der Projektdokumentation verweisen teilweise auf diese lokalen Ausgaben.

## 5 · Testmaterial und Windows-Archiv

Für den bebilderten Leitfaden und die leere PDF mit Formularfeldern werden unter Windows die Schriftarten Calibri, Georgia und Consolas sowie ReportLab und pypdf benötigt. In der Testrunde wurden ReportLab 4.4.9 und pypdf 6.21.4 verwendet. Alle benötigten Bilder liegen unter [Spielbilder](Spielbilder). Der Befehl für die Probe legt die ausgefüllte Testkopie getrennt unter `tmp/pdfs` ab.

```powershell
python -m pip install reportlab==4.4.9 pypdf==6.21.4
python Tools/Playtest/Playtest.py --lichtspiel-pt06b --sample
.\Tools\Build-Goldschicht.ps1 -Lichtspiel
python Tools/Playtest/Playtest.py --lichtspiel-pt06b --kit
```

Der Pakettest entpackt das Archiv, vergleicht alle Dateien bytegenau und führt die einzelnen Spielprüfungen nacheinander stumm aus. Mit eigener Unity-Zuordnung ergänzt `-Online` einen Relay-Test mit vier Profilen in einem Prozess. Die Option `-RequireFeedback` stellt sicher, dass ein gültiger CryptPad-Teilnahmelink im Paket enthalten ist. Funktionen für Online-Koop und das Gastformular lassen sich unabhängig prüfen.

Die ZIP für die Spielenden liegt in `Builds/Lichtspiel-PT06b`. Die Vorlagen für Testleitung und Einladung kommen aus [Testrunde](Testrunde). Das Skript ergänzt im lokalen Materialpaket vorhandene historische Spielaufnahmen. Nur das Spielarchiv an die Gruppe weitergeben. Vor dem Ersetzen einer Ausgabe die frühere Fassung archivieren. Der Paketbau weicht bei belegtem Ziel auf einen Zeitstempel aus.
