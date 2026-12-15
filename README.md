# WaxMaxing · Lichtspiel

<p align="center"><img src="Dokumentation/Spielbilder/Cover.png" alt="WaxMaxing mit Melli und einem goldenen Wachsspan" width="510"></p>

Beginne mit einer Handklinge und einem leeren Rucksack. Schabe Wachs von den Dünen, füttere den Ofen und baue mit deinen Münzen eine Werkstatt auf. Stell eine Flotte zusammen oder verstärke deine eigenen Werkzeuge. Unter einem der 60 möglichen Startplätze wartet ein Schiff auf die Bergung.

**PT06b · Version 0.6.2** für Windows x64, solo und im Koop für bis zu vier Personen. Dieses Repository enthält die Quellen. Eine Anleitung für den eigenen Build steht unter [Projektstart](Dokumentation/Projektstart.md).

[Spielhilfe](Dokumentation/Lichtspiel.md) · [Koop-Kurzanleitung](Dokumentation/Online-Koop-PT06b.txt) · [Playtest](Dokumentation/Playtest.md) · [Änderungen](CHANGELOG.md)

## Die erste Schicht

Beim Öffnen des Spiels führt der Vorspann durch das R ins Hauptmenü. **Esc**, **Leertaste**, **Enter**, ein Linksklick oder **A** am Controller überspringen ihn. Mit **Ruhige Lichteffekte** siehst du beim nächsten Start ein kurzes Standbild.

1. Klicke im Hauptmenü auf das **Plus neben Soloschicht**. Das Spiel speichert sofort ein neues Tal. Mit **Reviere verwalten** wechselst du den Spielstand oder löschst nach einer Vorschau gezielt ein Revier.
2. Starte das Tutorial. Ziehe die Handklinge mit gedrückter linker Maustaste durch helles Wachs. Wirf die volle Tasche mit **E** bei **Ofen 01** ein. Für **65 Münzen** bekommst du an der Werkbank den Handschaber.
3. Halte **X** für das Werkzeugrad. Kurz antippen wechselt zum vorigen Werkzeug. Am Controller hältst du **LB** und zeigst mit dem rechten Stick auf ein Werkzeug.

| [Werkzeugrad](Dokumentation/Spielbilder/Werkzeugrad.png) | [Dochtgabel](Dokumentation/Spielbilder/Dochtgabel.png) |
| --- | --- |
| ![Auswahl der sechs Werkzeuge](Dokumentation/Spielbilder/Werkzeugrad.png) | ![Ein Ring für 8 WU, zwei Ringe für 18 WU](Dokumentation/Spielbilder/Dochtgabel.png) |

## Was kommt danach?

| Ziel | Im Spiel |
| --- | --- |
| Nächste Forschungsstufe verstehen | **Tab → Forschung** zeigt die Gesamtmenge und den Anteil der gesuchten Wachssorte. Schon der Abbau zählt für die ganze Gruppe. |
| Einen Fund ausgraben | Drücke **E** am Messingstab. Folge der Raute und lies die restliche Grabtiefe ab. |
| Eine Dochtgabel nutzen | Lege die Spitze frei und zünde sie mit **E** an. Ziele auf einen Ring und bestätige mit **E**. Folge dem Funken zur Ernte. |
| Fahrzeuge arbeiten lassen | **H → Automatik** erklärt die Freischaltung. Unter **Abbauplan** markiert ihr die Felder auf der Karte. |
| Mit dem ersten Fahrzeug mithalten | **Tab → Meister** bietet drei Handstufen für zusammen 145.000 Münzen. Die Werkpost kann die Tasche bei 75 % leeren. |
| Bis ganz unten abbauen | Auf Stufe 5 schaltet die **Tiefenfräse** für 100.000 Münzen aus der Werkstattkasse die unterste Schicht für Tagebau und Serie frei. |
| Dem Funksignal folgen | **J → Hauptziel** zeigt ab Stufe 3 die Spur. Ab Stufe 5 hilft der Hochtemperaturkern. Am Ende stimmen alle mit **R** für den Start. |
| Eine Mechanik ansehen | **F1** öffnet 17 kurze Lehrfilme. Solo kannst du unter **F8 → Finale proben** den Start ohne Wertung ansehen. |

Die Abschlusskarte zeigt die laufende Nummer im lokalen Profil, Uhrzeit und Revierzeit. Der Gastfragebogen ist während der Testrunde unter **Esc → Mehr → Feedback geben** und nach dem Abheben erreichbar. Es gibt keine öffentliche Rangliste.

## Im Team

Der Host öffnet **Gemeinsam spielen → Online · Code** und gibt den sechsstelligen Code privat weiter. Alle verwenden PT06b. Der Host speichert die Welt. Gäste können gemeinsame Anschaffungen vorschlagen und ihren Anteil einzahlen. Solo und im lokalen Netz lässt sich auch ohne Unity Relay spielen.

Für **Doppelschnecke** braucht ihr **Ofentempo I**, insgesamt **4.400 abgebaute WU** und **430 Münzen in der Werkstattkasse**. Ein gemeinsamer Kauf erhöht das Ofentempo für alle von 2,6 auf 8 WU/s.

## Entwickeln und prüfen

Das Projekt verwendet **Unity 6000.3.29f1** mit URP. Importiere vor dem ersten Start die zwei lizenzierten Modellpakete wie in der [Projektanleitung](Dokumentation/Projektstart.md) beschrieben. Die lokalen Cloud-Kennungen, Testeinladungen, Spielstände und Verwaltungslinks bleiben außerhalb des Repositorys.

```powershell
python Tools/Restore-LocalAssets.py --check
.\Tools\Build-Windows.ps1 -Stage 6 -WaitForWorkshop
.\Tools\Tests\GoldPlayer.ps1 -Player .\Builds\M6\Windows\WaxMaxing.exe -Checks 'Opening,SaveSlots,QuickSolo,Expert,Completion,Feedback' -WaitForWorkshop
```

Ein manueller Test startet im Buildordner mit `.\WaxMaxing.exe -waxSilent`. Lass Editor, Spiel und Blender nacheinander laufen. [Testhinweise](Dokumentation/Projektstart.md) · [Versionsregeln](Dokumentation/Versionierung.md) · [Spielcode](Assets/WaxMaxing/Play) · [Wirtschaft](Assets/WaxMaxing/Domain) · [Gelände](Assets/WaxMaxing/World)

## Entstehung

WaxMaxing ist ein per Vibe Coding mit KI entwickelter Spieltest. Mein Respekt gilt den Entwicklerinnen und Entwicklern, die an jedem Detail feilen, bis sich selbst ein Sprung richtig anfühlt.

[Modelle, Quellen und Lizenzen](Dokumentation/Bausteine.md) · [Klang und Musik](Dokumentation/Werksmusik.md) · [Spotify im Spiel](Dokumentation/Spotify.md) · [Bildquellen](Dokumentation/Bildquellen.md)
