## CWKey 0.9.14 FT-991A Edition – DA6NEL

**Telegrafie lesen, senden und loggen – mit einem einzigen USB-Kabel am Yaesu FT-991A.** Oberfläche auf Deutsch, Englisch, Italienisch und Französisch, deutsche Zeugnisklassen, kostenlos und quelloffen.

### ✨ Neu in 0.9.14: der QSO-Assistent
![QSO-Assistent: Station aus dem Log, im QSO, nach 73](https://raw.githubusercontent.com/da6nel/cwkey-ft991a/main/docs/vorschau/qso-assistent.png)

- **📒 Dein Log hilft mit:** Steht die Station schon im Log, zeigt der rote Balken auch, wann und auf welchem Band ihr zuletzt gefunkt habt. Name, QTH und Locator werden gleich eingetragen, auch ohne QRZ.com und ohne Internet. „alle 3 ›“ öffnet das Logbuch mit genau diesen QSOs.
- **👂 Mehr aus dem Text:** QTH mit mehreren Wörtern („BAD ISCHL“), „QTH NR DRESDEN“, „UR SIGS 579“ und der **Locator**. Er ist jetzt ein eigenes Feld, bestimmt die Entfernung und geht mit ins Log.
- **✅ Woher kommt das?** Über jedem Feld steht „gehört 2×“, „aus Log“ oder „QRZ.com“. Es gilt, was am häufigsten gleich gelesen wurde. Ein **gestrichelter Rand** heißt: erst einmal gehört, lieber noch prüfen. Was du selbst schreibst, bleibt stehen.
- **📶 Rapport vorschlagen:** Aus S-Meter und Rauschabstand kommt ein Vorschlag wie „579?“. Eingetragen wird er nur mit einem Klick und nur für diese Station.
- **🟢 Ans Loggen erinnern:** Nach 73 oder SK erscheint „73 gehört, noch nicht im Log“, und LOG QSO leuchtet. Nur optisch, kein Ton; geloggt wird erst mit deinem Klick.

### 🔧 Behoben und verbessert
- **Vollbild:** Nach dem Minimieren und Zurückholen konnte das Fenster stehen bleiben und nichts Neues mehr zeigen. Der Knopf „–“ ist entfallen; minimieren geht über das Symbol in der Windows-Leiste oder mit Windows + D.
- **Makro-Ebene wechseln:** Was du im Assistenten von Hand eingetragen hast, bleibt stehen.
- **Zeile „TX ›“:** Zwischen zwei Aussendungen steht jetzt ein Leerzeichen.

Vorschlag und Erinnerung sind Hilfen: Den Rapport gibst du nach deinem Ohr, und vor dem Loggen lohnt ein Blick auf die Felder. Rückmeldungen aus echten QSOs sind willkommen.

**Von einer Version vor 0.9.12?** Dazu kommen Französisch als vierte Sprache, Vollbild (F11), DX-Alarm mit Wunschliste, Farben für gearbeitete Stationen, „Aufnahme öffnen“ und das Tempo vom Funkgerät. Einzelheiten: [Versionshinweise zu 0.9.12](https://github.com/da6nel/cwkey-ft991a/releases/tag/v0.9.12-ft991a).

**🔔 Nicht vergessen:** Der **World Wide Award** läuft vom 01. bis 31.01.2027. Der WWA-Alarm zeigt, welche Sonderstationen gerade in CW gemeldet sind und heute auf diesem Band noch fehlen.

*Dank an Ivan IZ0JNY, den Entwickler des Original-CWKey, und an Yasu JI0VIF.*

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

🇫🇷 *Interface en français : choisir « Français » à l’installation ou plus tard dans ⚙. Hors d’Allemagne, laisser la classe de licence sur « non choisie ».*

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
