## CWKey 0.9.12 FT-991A Edition – DA6NEL

**Telegrafie lesen, senden und loggen – mit einem einzigen USB-Kabel am Yaesu FT-991A.** Oberfläche auf Deutsch, Englisch, Italienisch und jetzt auch Französisch, deutsche Zeugnisklassen, kostenlos und quelloffen.

### ✨ Neu in 0.9.12
- **🇫🇷 Französisch als vierte Sprache:** im ganzen Programm und im Installer. Umschalten unter **⚙ › Anzeige › „Lingua / Language / Sprache / Langue“**, danach CWKey neu starten.
- **🖥️ Vollbild:** mit **F11** oder dem Knopf ⛶ oben rechts. **Esc** bleibt allein für den Sende-Stopp.
- **🔵 DX-Alarm mit eigener Wunschliste:** Knopf **„DX“**, eine Station je Zeile, auch mit Platzhaltern (`VP8*`). Wird eine davon in CW gemeldet und fehlt sie auf diesem Band noch im Log, erscheint eine blaue Leiste. Klick = Frequenz und Rufzeichen übernehmen. Nur optisch, kein Ton.
- **🎨 Farben für gearbeitete Stationen:** Rufzeichen sind **grün** (neu), **gelb mit ✓** (auf einem anderen Band gearbeitet) oder **rot mit ⚠** (auf diesem Band schon gearbeitet), auch im Wasserfall und im Skimmer.
- **🎧 Aufnahme öffnen:** CWKey dekodiert WAV- und MP3-Dateien, auch ohne Funkgerät.
- **⏱️ Tempo vom Funkgerät:** Das WPM-Feld übernimmt das Tempo des FT-991A und folgt, wenn du es am Gerät verstellst.
- **📟 Anzeige:** neues S-Meter **„Flachinstrument“**, beleuchtetes Bernstein-LCD. Änderungen unter ⚙ › Anzeige sind sofort zu sehen, nur die Sprache braucht einen Neustart.
- **⬆️ Update-Leiste:** Neue Versionen meldet CWKey künftig oben im Fenster, mit „Herunterladen“ und „Was ist neu?“.
- **Neues Logo**, Knöpfe in Großbuchstaben, abgedunkeltes Hauptfenster hinter Logbuch und Listen.

### 🔧 Verbessert
- **CQ-Automatik** wartet auf das ganze Rufzeichen (EA8ARI statt „EA8A“) und verlängert die Pause, solange noch Text ankommt.
- **Lange CW-Texte** über 49 Zeichen: CWKey wartet vor jedem weiteren Stück, bis das Gerät fertig gesendet hat. Dazwischen entsteht eine kurze Pause.
- **SWR-Abschaltung:** Ein einzelner falscher Messwert bricht das Senden nicht mehr ab. Zwei Messungen hintereinander über der Grenze stoppen es weiterhin.
- **AFC** pausiert bei Split, bei XIT und während des Sendens.
- **S-Meter:** Der Zeiger ragt nicht mehr über das Zifferblatt hinaus.

**🔔 Nicht vergessen:** Der **World Wide Award** läuft vom 01. bis 31.01.2027. Der WWA-Alarm zeigt, welche Sonderstationen gerade in CW gemeldet sind und heute auf diesem Band noch fehlen.

*Dank an Ivan IZ0JNY (Aufnahmen öffnen, Regeln der CQ-Automatik) und Yasu JI0VIF (Tempo vom Gerät, AFC-Pause, Erfahrungen mit der CQ-Automatik).*

### 📦 Dateien
| Datei | Für |
|---|---|
| **CWKey-Setup.exe** | Windows 10/11 (64 Bit) – einfach über die alte Version installieren, Einstellungen bleiben |
| CWKey-x86_64.AppImage | Linux |
| CWKey-macOS-AppleSilicon.zip / -Intel.zip | macOS |
| **CWKey-FT991A-Einrichtung.pdf** | Installationsanleitung Schritt für Schritt (Deutsch) |
| **CWKey-FT991A-Handbuch.pdf** | Handbuch (Deutsch) |
| **CWKey-FT991A-Erklaerbilder.pdf** | Erklärbilder zum Drucken: jede Taste und Anzeige nummeriert und kurz erklärt (Deutsch) |
| CWKey-FT991A-Erklaerbild-1-Hauptfenster.png / -2-Skimmer.png / -3-Contest.png | dieselben Erklärbilder einzeln als Bild |
| 🇫🇷 **CWKey-FT991A-Guide-Installation-FR.pdf** | **Französische Fassung** der Einrichtungsanleitung · *Guide d’installation en français* |
| 🇫🇷 **CWKey-FT991A-Manuel-FR.pdf** | **Französische Fassung** des Handbuchs · *Manuel en français* |

🇫🇷 *Interface en français : choisir « Français » à l’installation ou plus tard dans ⚙. Les deux PDF en français montrent encore l’interface anglaise. Hors d’Allemagne, laisser la classe de licence sur « non choisie ».*

### 🚀 In fünf Minuten startklar
1. Yaesu-Treiber **„FT-991A USB Driver (Virtual COM Port Driver)“** installieren – **vor** dem ersten Anstecken.
2. FT-991A per USB (A auf B) anschließen; im Geräte-Manager die Nummer des **Enhanced COM Port** notieren.
3. Am FT-991A: **031 CAT RATE = 38400**, **021 CW MEMORY 5 = TEXT**, **060 PC KEYING = OFF**.
4. CWKey › ⚙ › Funkgerät: Yaesu FT-991A, CAT direkt, Enhanced-Port, 38400, Audio „USB Audio CODEC“, CW senden „Keyer des Geräts“; ⚙ › Operator mit Rufzeichen und Zeugnisklasse; speichern.
5. **⚙ › Funkgerät › „Einrichtung prüfen“** – alles grün? Dann viel Spaß!

Windows warnt beim Setup: „Weitere Informationen“ › „Trotzdem ausführen“.

**Hilfe:** `cwkey-log.txt` (Dokumente › CWKey) mit Bildschirmfoto und Uhrzeit an DA6NEL – bitte nicht die `settings.json` (Zugangsdaten).

Alle Funktionen, Bilder und Geräte-Einstellungen: **[README](https://github.com/da6nel/cwkey-ft991a#readme)** · Infoseite **[da6nel.darc.de/cwkey](https://da6nel.darc.de/cwkey)**

73 de DA6NEL
