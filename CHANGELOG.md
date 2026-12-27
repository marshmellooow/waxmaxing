# Änderungen an WaxMaxing

## Noch nicht veröffentlicht

- Werkstätten mit vielen Konten oder wartenden Ofenchargen brauchen im Koop weniger Daten. Bei kleinen Änderungen an großen Kontoständen sendet der Host nur die geänderten Teile, wenn der Gast das unterstützt. Das spart auch dann Daten, wenn sich Abbaumeldungen und Ofenberichte abwechseln oder sich die Zahl der Ofenchargen ändert. Der Gast kann mehrere schnelle Änderungen im selben Bild verarbeiten. Aufwendige Änderungen verteilt er nach einer Netzpause auf mehrere Bilder. Währenddessen bestätigt er bereits empfangene Pakete, damit der Host weitersenden kann. Bereitschaftsmeldungen und Gruppenwechsel bleiben in der gesendeten Reihenfolge. Beim Wiederbeitritt und nach einer Reparatur erhalten Gäste weiterhin den vollständigen Werkstattstand. Spielstände, Sicherungen und Netzwerkversion **11** bleiben unverändert.

## 0.6.2 · Lichtspiel PT06b · 15. Dezember 2026

- Beim Programmstart führt ein 4,5 Sekunden langer Studiovorspann direkt ins Hauptmenü. Während der Schriftzug stillsteht, lädt die Werkstatt. Die Einstellung **Ruhige Lichteffekte** ersetzt die Kamerafahrt durch ein kurzes Standbild.
- **Esc**, **Leertaste**, **Enter**, ein Linksklick oder **A**, **B** und **Menü** am Controller überspringen den Vorspann. Die Eingabe löst keine Menüaktion aus.
- Spielstände und Netzwerkprotokoll **11** bleiben gegenüber PT06a unverändert. Bestehende Reviere und Sicherungen bleiben erhalten. Beende die Schicht vor dem Update und entpacke PT06b in einen neuen Ordner. Im Koop öffnen alle PT06b. Der Host lädt das Revier und teilt zum Wiederbeitritt den neuen Code.

## 0.6.1 · Lichtspiel PT06a · 15. Dezember 2026

Erste öffentliche Quellfassung. Sie enthält die bisherigen Schichten und die Änderungen seit dem lokalen Test PT06.

### Schicht und Abschluss

- Ein Plus im Hauptmenü startet eine neue, sofort gespeicherte Soloschicht. In der Revierverwaltung gibt es Vorschau, Anlegen, Wechsel und bestätigtes Löschen. Gesperrte oder während der Vorschau geänderte Dateien sind geschützt.
- Nach dem Start zeigt die Abschlusskarte die lokale Nummer je Profil, Datum, Uhrzeit und Revierzeit. Sie enthält einen Dank an die Testgruppe, den Hinweis auf vollständiges Vibe Coding mit KI und die Möglichkeit, Feedback zu geben. Die Schnittstelle für eine später bestätigte Steam-Nummer ist vorbereitet. Derzeit werden keine Platzierungen übertragen.
- Das Gastformular ist in der Testrunde über das Pausenmenü und nach dem Abheben erreichbar. Der separate PDF-Bogen lässt sich offline ausfüllen.
- Einstieg, oberer Absatz und Geländer des Schiffs tragen und begrenzen die Figur auch bei freigelegtem Boden.
- Ist der Startplatz belegt, führt die Tiefenkrabbe direkt zum Auftrag, der die Bergung blockiert. Ein Abbruch braucht eine zweite Bestätigung.

### Handarbeit und Flotte

- Sechs zusätzliche Ausbauten unter **Tab → Meister**. Kraftgriff, Schwungrad und Meisterantrieb kosten zusammen 145.000 Münzen. Der Lastenrahmen vergrößert die Tasche, die Ofenstraße erhöht die Schmelzrate und die Tiefenfräse erlaubt Abbau bis zum Grund.
- Die Werkpost kann ab 75 % Taschenfüllung abholen. Größere Einzahlungen in die Werkstattkasse fragen vor der Buchung nach.
- Die Dochtgabel zeigt direkt am Weg die Ausbeute von 8 oder 18 WU. Die erste Bestätigung im Koop gilt für alle. Am Fundlot erklärt die Grabtiefe den nächsten Schritt. F1 bietet insgesamt 17 Lehrfilme.

### Spielstände und Koop

- Für gemeinsame Schichten verwenden alle dieselbe Fassung mit Netzwerkprotokoll **11**. Die Person, die hostet, behält die Welt. Beim Beitritt werden Fundort und laufende Aufträge übernommen.
- Bestehende Reviere behalten ihren Fundort. Bei älteren Spielständen beginnt die Revierzeit mit dem Update. Lade eine Sicherung vor einem Versionswechsel nur mit der zugehörigen Fassung. Neue Ausbauten und neue Formate können ältere Programme überfordern.
- Wiederholte Startmeldungen und das Laden eines abgeschlossenen Reviers erhöhen die lokale Nummer nicht. Generalproben, Testschichten, neue exportierte Übungsstände und Zeitrennen sind von der Zählung ausgenommen. Alte manuell erstellte Übungsstände ohne Markierung sind technisch gewöhnliche Reviere.

[Spielhilfe](Dokumentation/Lichtspiel.md) · [Import und Build](Dokumentation/Projektstart.md) · [Versionsregeln](Dokumentation/Versionierung.md)
