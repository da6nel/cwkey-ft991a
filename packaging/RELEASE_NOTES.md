## CWKey 0.9.11 FT-991A Edition – DA6NEL

**Telegrafie lesen, senden und loggen – mit einem einzigen USB-Kabel am Yaesu FT-991A.** Deutsche Oberfläche, deutsche Zeugnisklassen, kostenlos und quelloffen.

### ✨ Neu in 0.9.11
- **🔔 WWA-Alarm für den World Wide Award (01.–31.01.2027):** Alarmleiste über dem Wasserfall zeigt die Sonderstationen (DA0WWA, GB2WWA, II1WWA … – alle 96 der Teamseite), die gerade **in CW** gemeldet werden und **heute auf diesem Band noch fehlen**. Klick = Frequenz und Rufzeichen übernehmen. Quellen: Reverse Beacon Network, eigener DX-Cluster, eigener Decoder. Fenster **„Liste ›“** mit allen gemeldeten Stationen, „heute gearbeitet“ je Band und **vorläufigen Punkten** (gewertet wird nur, was auf hamaward.cloud steht). Liste bearbeitbar, weitere Aktionen (z. B. WWA im Juni) per „Neue Aktion (Kopie)“.
- **🩺 Einrichtung prüfen** unter **⚙ › Funkgerät:** Treiber, Enhanced-Port, Verbindung, Menüs CW MEMORY/059/060 (nur gelesen), Audio und Empfangspegel mit Ampel und Lösung. **Probe senden (5 W)** misst Leistung, SWR und ALC und prüft, ob der Decoder mitliest. Bei „Nur Audio“: **Mithören prüfen**.
- **📟 Frequenzfeld als Funkgeräte-Display:** Anzeigefelder für CAT, RX, TX, Betriebsart, SPLIT und Band, darunter Schnittstelle und Abstimmschritt. Ohne Verbindung steht dort **OFFLINE**, beim Verbinden **CONNECTING**; beim Senden wird die Beleuchtung rötlich und zeigt **ON AIR, Leistung, SWR und Sendezeit**. In allen vier Stilen (⚙ › Anzeige).
- Das Setup legt **Handbuch und Einrichtungsanleitung** ins Startmenü (statt des alten Original-Handbuchs).
- **„Schon gearbeitet“** als roter Balken im QSO-Assistenten.
- **Rufzeichen-Vorschläge** ohne Wörter aus der eigenen Sendung (FT991A, G5RV …).
- **Pitch-Marken** im Wasserfall länger – dort sitzt das Signal genau richtig.
- **Einrichtungsanleitung** als eigene PDF mit Schnellstart-Seite.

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

🇫🇷 *Version française : textes en français, images de l’interface anglaise. Le programme lui-même est en allemand, anglais ou italien ; choisir « English » à l’installation.*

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
