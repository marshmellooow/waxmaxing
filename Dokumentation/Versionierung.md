# Versionen und Commits

## Projekt einrichten

Prüfe einmalig im neuen Klon die Dateien unter `.githooks` und `Tools/Git`. Führe dann im Projektordner `.\Tools\Configure-Git.ps1` aus. Das Skript richtet die Git-Filter und Projekthooks nur für diesen Checkout ein. Es behält vorhandene Hooks und die eingestellte Git-Identität bei. Integriere bei eigenen Hooks auch die Prüfungen unter `.githooks`.

Prüfe vor dem ersten Commit mit `git var GIT_AUTHOR_IDENT` und `git var GIT_COMMITTER_IDENT`, welche Angaben öffentlich sichtbar werden. Für GitHub empfiehlt sich die in den Kontoeinstellungen angezeigte Noreply-Adresse.

Die Projekthooks prüfen den Betreff, bekannte private Pfade und sensible Daten im Index. Der Filter entfernt beim Vormerken der Unity-Einstellungen die lokale Projekt- und Organisationskennung aus der Git-Kopie. Die Zuordnung zum eigenen Unity-Projekt bleibt im Arbeitsordner erhalten. Vor einem Update der Unity-Einstellungen die Zuordnung lokal sichern und danach kontrollieren.

## Kleine, nachvollziehbare Änderungen

Ein Commit fasst genau eine fachliche Änderung samt zugehöriger Tests zusammen. Vor dem Commit die relevanten Prüfungen ausführen, Dateien gezielt vormerken und `git diff --cached` prüfen. Tests bleiben stumm. Pro Betreff sind bis zu 80 Zeichen vorgesehen.

| Beispiel | Zweck |
| --- | --- |
| `feat(werkstatt): Ergänze Tiefenfräse für den Tagebau` | Spielfunktion |
| `fix(koop): Erhalte Sprunghöhe des Gasts` | Fehlerbehebung |
| `test(spielstand): Prüfe doppelte Abschlüsse` | Zusätzliche Abdeckung |
| `docs(spielhilfe): Erkläre das Werkzeugrad` | Anleitung |

`build`, `chore`, `perf`, `refactor`, `style`, `ci` und `revert` sind ebenfalls zulässig. Verwende kleine Buchstaben und Bindestriche für den Bereich. Kennzeichne inkompatible Änderungen mit `!` vor dem Doppelpunkt. Keine Personennamen, Kontakte, privaten Dateipfade oder persönlichen Signaturen in Commits und Tags.

## Freigaben

1. Die technische Version steht als `bundleVersion` in `ProjectSettings/ProjectSettings.asset`. Jede veröffentlichte Fassung erhält genau einen unveränderlichen, annotierten Git-Tag `vMAJOR.MINOR.PATCH`. Die erste öffentliche Fassung ist `v0.6.1` mit der Testkennung **PT06a**.
2. Erhöhe PATCH für Korrekturen, MINOR für eine neue Funktionsrunde und MAJOR für eine bewusst inkompatible Hauptversion. Bis 1.0 können sich Speicherformat und Protokoll ändern. Dokumentiere die konkreten Auswirkungen inklusive Sicherung und Wiederbeitritt immer in `CHANGELOG.md`.
3. Behalte die kurze Testkennung im Spiel, den Paketnamen und die Anleitungen synchron. Netzwerkprotokoll und Speicherformat werden gesondert geprüft. Für Koop gilt dieselbe Spielversion auf allen Geräten.
4. Prüfe vor dem Push `git status --short`, `git log --format=fuller`, `git ls-files` und alle zur Veröffentlichung vorgesehenen Änderungen. Kontrolliere auch Bilder, Binärmetadaten und den Tag. Der Projektfilter schützt ausschließlich die vorgesehenen Felder. Bei einem Fund zuerst den lokalen Verlauf bereinigen.
5. Baue und prüfe das Windows-Paket, erstelle den Tag für den geprüften Commit und übertrage ausschließlich `main` und diesen Tag. Prüfe danach, dass der entfernte Branch und der aufgelöste Tag denselben Commit bezeichnen.
