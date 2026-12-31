# CWKey FT-991A Edition

CW-Programm (lesen, senden, loggen) für den Yaesu FT-991A, C# / .NET 8 mit Avalonia.
Weiterentwicklung von CWKey (IZ0JNY). Funktionen: siehe README.md und Handbuch.

## Achtung: main veröffentlicht

Jeder Push auf `main`, auch ein Merge, baut alles und veröffentlicht das Release als „Latest“.
Der Tag steht fest in `.github/workflows/build.yml`. Bleibt er gleich, wird das
bestehende Release überschrieben. Nie direkt auf `main` pushen.

Ein Push auf `franzoesisch` veröffentlicht die Testversion (Vorabversion, nie „Latest“,
nur Windows). Auch ihr Tag steht fest in `build.yml`.

## Aufbau

- `src/HfSunSdr.Core`: Dekoder (`Dsp`, `Morse`), CAT (`Yaesu`), Logbuch (`Logging`), Einstellungen
- `src/HfSunSdr.App`: Oberfläche. `MainWindow` ist auf `MainWindow.*.cs` verteilt
- `src/HfSunSdr.Cli`: Kommandozeile, auch für Geschwindigkeitstests
- `tests/HfSunSdr.Tests`: xUnit, testet nur Core
- `tools/UiShot`: Bildschirmfotos ohne Funkgerät
- `tools/manual/build_handbook.py`: baut die Handbuch-PDFs

Das Projekt heißt intern noch `HfSunSdr`. Auch der Einstellungsordner `HF-Sun-SDR`
bleibt so, sonst verlieren Nutzer beim Update ihre Einstellungen.

## Befehle

```
dotnet test -c Release
dotnet run -c Release --project tools/UiShot -- design shots
python3 tools/manual/build_handbook.py    # braucht playwright und pypdf
dotnet run -c Release --project tools/UiShot -- erklaer shots && python3 tools/manual/erklaerbilder.py shots    # Erklärbilder, braucht auch pillow
```

UiShot nimmt mit `UISHOT_LANG=en` englische Bilder auf. Ein Push auf `design` erzeugt
die Bilder auf GitHub und legt sie in den Zweig `screens`, ohne Installer und Release.

## Oberfläche

Änderungen an der Oberfläche erst als Entwurf zeigen und auf Freigabe warten.

## Regeln im Code

- Texte der Oberfläche: `Lang.T(italienisch, englisch, deutsch, französisch)`, immer alle vier angeben.
- `InvariantGlobalization` ist an: keine Kulturen wie `de-DE` verwenden, das schlägt fehl.
- Neue Kommentare auf Deutsch. Italienische Kommentare bleiben stehen.
- Commits auf Deutsch. Copyright- und Lizenzhinweise (GPL-3.0) erhalten.

## Senden: nur auf ausdrücklichen Auftrag ändern

- Lizenzwächter: `src/HfSunSdr.Core/Rig/License.cs`, `src/HfSunSdr.App/MainWindow.License.cs`
- SWR-Abschaltung: `SwrLimit`, `src/HfSunSdr.Core/Rig/SwrGuard.cs`, `src/HfSunSdr.App/MainWindow.Highlights.cs`

Jeder neue Weg zum Senden muss durch die Lizenzprüfung.
Tests ohne Funkgerät sagen nichts über das Verhalten am echten FT-991A. Das offen sagen.

`settings.json` und Sicherungen (`*.cwkbak`) können Zugangsdaten enthalten: nie einchecken.

## Neue Version

README und Release-Beschreibung beschreiben nur die aktuelle Version: keine Abschnitte „Neu in …“, kein „(neu)“.

1. `Directory.Build.props`: `<Version>`
2. `.github/workflows/build.yml`: `tag_name` und `name` im Job `release`; für eine Testversion
   im Job `release-test`, dort auch der Dateiname des Setups
3. `packaging/RELEASE_NOTES.md` und `README.md`; für eine Testversion `packaging/RELEASE_NOTES_TEST.md`
4. `docs/handbuch`, `docs/handbuch-fr`: Titelseite und Text
5. `docs/einrichtung`, `docs/einrichtung-fr`: Titelseite
6. `tools/manual/build_handbook.py`: Fußzeilen, danach PDFs neu bauen. Erklärbilder neu bauen
7. Mit `grep -rnI "<alte Version>" .` nach Resten suchen

Inhaltliche Änderungen an Handbuch und Anleitung immer in Deutsch und Französisch.
