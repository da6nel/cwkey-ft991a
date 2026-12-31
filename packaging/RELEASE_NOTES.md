## CWKey 0.9.14 FT-991A Edition – DA6NEL

**Telegrafie lesen, senden und loggen – mit einem einzigen USB-Kabel am Yaesu FT-991A.** Oberfläche auf Deutsch, Englisch, Italienisch und Französisch, deutsche Zeugnisklassen, kostenlos und quelloffen.

![CWKey Hauptfenster](https://raw.githubusercontent.com/da6nel/cwkey-ft991a/main/docs/vorschau/hauptfenster.png)

### ✨ Was CWKey kann
- **🎧 Lesen:** DeepCW, ein neuronaler Decoder, liest auch leise und verrauschte Signale. Unter jedem Buchstaben stehen Punkt und Strich als Balken. Dazu Wasserfall, Skimmer und das Öffnen von WAV- und MP3-Aufnahmen.
- **🧑‍💻 QSO-Assistent:** Rapport, Name, QTH und Locator aus dem Text, aus dem eigenen Log oder von QRZ.com. Er zeigt, ob und wann ihr schon gefunkt habt, schlägt einen Rapport vor und erinnert nach 73 ans Loggen.
- **⌨️ Senden:** 24 Makros in drei Ebenen, freier Text und CQ-Automatik, mit Leistung, SWR und ALC im Blick. Zu hohes SWR stoppt das Senden.
- **🛡️ Lizenzwächter:** Klassen A, E und N. Senden außerhalb der eigenen Freigabe wird gesperrt.
- **🎛️ FT-991A steuern:** Frequenz, Band, Filter, SHIFT, APF, Notch, AGC, DNR, Leistung und TUNE direkt im Programm.
- **🔔 WWA-Alarm und 🔵 DX-Alarm:** Eine Leiste meldet Sonderstationen des World Wide Award (01. bis 31.01.2027) und Stationen der eigenen Wunschliste, die in CW aktiv sind und auf diesem Band noch fehlen. Nur optisch, ohne Ton.
- **🎨 Farbige Rufzeichen:** grün = noch nicht gearbeitet, gelb = auf einem anderen Band gearbeitet, rot = auf diesem Band schon gearbeitet.
- **📒 Loggen:** ADIF, Log4OM, QRZ.com und HRDLog.net gleichzeitig, Logbuch zum Suchen und Bearbeiten, Contest-Logbuch mit Cabrillo-Export.
- **🩺 Einrichtung prüfen:** CWKey prüft Treiber, Schnittstelle, Menüs und Ton per Knopfdruck und nennt gleich die Lösung.

Rapportvorschlag und erkannte Angaben sind Hilfen: Den Rapport gibst du nach deinem Ohr, und vor dem Loggen lohnt ein Blick auf die Felder.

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
