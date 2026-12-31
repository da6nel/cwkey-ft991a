# CWKey FT-991A Edition · DA6NEL

**🇬🇧 In English:** CWKey reads, sends and logs Morse code (CW) with the Yaesu FT-991A over a single USB cable. No extra interface and no virtual audio cable needed.

- Neural-network CW decoder with waterfall and skimmer
- CW keying through the radio, 24 macros and automatic CQ
- Control of frequency, filters, power and tuner
- Logging to ADIF, Log4OM, QRZ.com and HRDLog.net
- DX alert with your own wish list

The program speaks English, German, Italian and French. It runs on Windows 10/11, with packages for Linux and macOS. The manuals are in German and French so far.

**[⬇ Download the latest version](https://github.com/da6nel/cwkey-ft991a/releases/latest)**

---

**🇩🇪 Deutsch**

**Telegrafie lesen, senden und loggen – mit einem einzigen USB-Kabel am Yaesu FT-991A.**

CWKey hört über die eingebaute Soundkarte des FT-991A mit, schreibt den Text mit, erkennt Rufzeichen, füllt die QSO-Daten aus, sendet CW über das Funkgerät und loggt das QSO – auf Wunsch gleich in mehrere Online-Logbücher. Oberfläche auf Deutsch, Englisch, Italienisch und Französisch, deutsche Zeugnisklassen, kostenlos und quelloffen (GPL-3.0).

**[⬇ Download Version 0.9.14](https://github.com/da6nel/cwkey-ft991a/releases/latest)** &nbsp;·&nbsp; 🛠️ **[Einrichtungsanleitung (PDF)](docs/CWKey-FT991A-Einrichtung.pdf)** &nbsp;·&nbsp; 📘 **[Handbuch (PDF)](docs/CWKey-FT991A-Handbuch.pdf)** &nbsp;·&nbsp; 🔢 **[Erklärbilder (PDF)](docs/erklaerbilder/CWKey-FT991A-Erklaerbilder.pdf)** &nbsp;·&nbsp; 🌐 **[Infoseite](https://da6nel.darc.de/cwkey)**

![Hauptfenster](docs/vorschau/hauptfenster.png)

---

## ✨ Die Highlights

| | |
|---|---|
| 🎧 **DeepCW – liest, wo andere aufgeben** | Neuronale Dekodierung mit QRN-Bereinigung und Rufzeichen-Nachlesen. Unter jedem Buchstaben stehen Punkt und Strich als Balken – man sieht, *warum* ein Zeichen so gelesen wurde. |
| 🔔 **WWA-Alarm** | Für den **World Wide Award im Januar 2027**: CWKey meldet, welche der 96 Sonderstationen (DA0WWA, GB2WWA, II1WWA …) gerade **in CW** aktiv sind und **heute auf diesem Band noch fehlen**. Ein Klick – Frequenz und Rufzeichen sind eingestellt. |
| 🩺 **Einrichtung prüfen** | Unter **⚙ › Funkgerät** prüft CWKey per Knopfdruck Treiber, Schnittstelle, Verbindung, die Menüs am FT-991A und den Ton – mit Ampel und der Lösung dazu. Dazu eine Probe-Sendung mit 5 W und Messung von Leistung, SWR und ALC. |
| 🔵 **DX-Alarm** | Eigene Wunschliste, auch mit Platzhaltern wie `VP8*`. Wird eine Station daraus in CW gemeldet und fehlt sie auf diesem Band noch im Log, erscheint eine blaue Leiste. Ein Klick – Frequenz und Rufzeichen sind eingestellt. |
| 🎨 **Neu oder schon gearbeitet?** | Rufzeichen in Farbe: **grün** = neu, **gelb** = auf einem anderen Band gearbeitet, **rot** = auf diesem Band schon gearbeitet. Auch im Wasserfall und im Skimmer. |
| 🎧 **Aufnahmen dekodieren** | WAV- oder MP3-Datei öffnen und mitlesen, auch ganz ohne Funkgerät. |
| 🖥️ **Vollbild** | Mit **F11** füllt CWKey den ganzen Bildschirm. **Esc** bleibt allein für den Sende-Stopp. |
| 🛡️ **Lizenzwächter** | Kennt die Klassen **A, E und N**: Senden außerhalb der eigenen Freigabe wird gesperrt, die Leistung begrenzt. Gerade für Einsteiger mit Klasse E ein ruhiges Gewissen. |
| 🎛️ **Das FT-991A im Griff** | Frequenz, Band, Filter, IF SHIFT, APF, AGC, NB, DNR, Notch, ATT, Vorverstärker, RF GAIN, Leistung und ⚡ TUNE direkt in der Geräteleiste – das Menü am Gerät braucht man kaum noch. |
| 🧑‍💻 **QSO-Assistent (neu)** | Rapport, Name, QTH und Locator aus dem Text, aus dem eigenen Log oder von QRZ.com, dazu ein Rapportvorschlag und nach 73 die Erinnerung ans Loggen. **„Schon gearbeitet“** als roter Balken – kein Dupe mehr aus Versehen. |
| ⌨️ **Senden wie ein Profi** | 24 Makros in drei Ebenen (Standard, Ragchew, Contest), CQ-Automatik, ON-AIR-Anzeige mit Leistung, SWR und ALC, Abschaltung bei zu hohem SWR. Die eigene Sendung steht im Text in einer eigenen Zeile. |
| 📒 **Loggen ohne Umwege** | ADIF-Datei, Log4OM, **QRZ.com** und **HRDLog.net** gleichzeitig; Logbuch zum Suchen und Bearbeiten, Prüfen vor dem Export. Contest-Logbuch mit DARC-Vorgaben und Cabrillo 3.0. |

**Warum CWKey?** Weil es alles, was ein CW-QSO am FT-991A braucht, in **einem** Fenster zusammenbringt: lesen, verstehen, antworten, loggen – ohne zweites Programm, ohne Interface, ohne virtuelle Audiokabel. Wer CW lernt, sieht Punkte und Striche unter den Buchstaben; wer viel funkt, spart Handgriffe; wer Diplome jagt, verpasst keine Station mehr.

---

## 🔔 WWA 01/2027 – keine Sonderstation verpassen

Der **World Wide Award** läuft vom **01.01.2027 00:00 UTC bis 31.01.2027 23:59 UTC** auf 80, 40, 20, 15 und 10 m. Jede Sonderstation zählt **einmal pro Tag, Band und Betriebsart**, CW bringt **10 Punkte** je QSO. Diplomstufen: 500 (Bronze), 2000 (Silber), 4000 (Gold).

![WWA-Alarm](docs/vorschau/wwa-alarm.png)

- **Alarmleiste über dem Wasserfall** – nur optisch, ohne Ton: die neueste Station der Liste, die gerade in CW gemeldet wird und **heute auf diesem Band noch offen** ist, mit Land, Frequenz, Band, Alter und Quelle. Neue Meldungen leuchten eine Minute lang grün. **Klick** = Frequenz einstellen und Rufzeichen übernehmen.
- **Drei Quellen:** das **Reverse Beacon Network** (CW-Skimmer weltweit), der eigene **DX-Cluster** und der eigene **Decoder** („gehört“). Nur CW, nur die WWA-Bänder, nur was die eigene Zeugnisklasse erlaubt.
- **Fenster „Liste ›“:** alle gemeldeten Stationen – grün = heute noch offen, grau = schon gearbeitet oder für die eigene Klasse nicht erlaubt –, je Band ein ✓ für „heute gearbeitet“, Doppelklick = QSY.
- **Vorläufige Punkte** mit Fortschritt zum Diplom. Gewertet wird nur, was auf **[hamaward.cloud](https://hamaward.cloud/wwa)** unter dem eigenen Rufzeichen erscheint.
- **Liste bearbeitbar:** Kommen Stationen dazu, die Teamseite kopieren und mit „Liste einfügen …“ übernehmen. Mit **„Neue Aktion (Kopie)“** entsteht im Handumdrehen die nächste Aktion, z. B. der WWA im Juni. Jede Aktion ist eine eigene Datei in Dokumente › CWKey › Aktionen.

| Gemeldete Stationen | Einstellungen und Liste |
|---|---|
| ![WWA-Liste](docs/vorschau/wwa-liste.png) | ![WWA-Einstellungen](docs/vorschau/wwa-einstellungen.png) |

![Selbst gehört](docs/vorschau/wwa-gehoert.png)

---

## ✨ Neu in 0.9.14

![QSO-Assistent: Station aus dem Log, im QSO, nach 73](docs/vorschau/qso-assistent.png)

- **QSO-Assistent erneuert:** Er nutzt das eigene Log, liest mehr aus dem Text (auch den Locator) und zeigt zu jeder Angabe, woher sie kommt
- **Rapportvorschlag** aus S-Meter und Rauschabstand, übernommen nur mit einem Klick
- **Erinnerung ans Loggen** nach 73 oder SK, nur optisch
- **Vollbild:** Das Fenster friert nach dem Minimieren nicht mehr ein. Der Knopf „–“ ist entfallen

**Neu seit 0.9.12:** Französisch als vierte Sprache, Vollbild, DX-Alarm, Farben für gearbeitete Stationen, Aufnahmen öffnen, Tempo vom Funkgerät

| DX-Alarm mit Wunschliste | Aufnahme öffnen |
|---|---|
| ![DX-Alarm](docs/vorschau/dx-alarm.png) | ![Aufnahme öffnen](docs/vorschau/aufnahme.png) |

Alle Änderungen: **[Release-Notizen](https://github.com/da6nel/cwkey-ft991a/releases/latest)**

---

## 📻 Gerät, Anschluss und Treiber

**Funkgerät:** ausschließlich **Yaesu FT-991A** – genau dafür gebaut und getestet. Für andere Geräte gibt es die CWK-Programme von Ivan IZ0JNY (siehe unten).

**Anschluss:** **ein USB-Kabel** (Stecker A auf B) vom PC zur USB-Buchse hinten am FT-991A. Darüber laufen Steuerung (CAT) und Ton. Ein externes Interface oder virtuelle Audiokabel braucht man nicht.

**Treiber:** den Yaesu-Treiber **„FT-991A USB Driver (Virtual COM Port Driver)“** (Silicon Labs CP210x) von [yaesu.com](https://www.yaesu.com) – **vor** dem ersten Anstecken installieren. Danach zeigt der Geräte-Manager zwei Schnittstellen:

| Schnittstelle | Wofür |
|---|---|
| Silicon Labs Dual CP210x … **Enhanced COM Port** | **CAT** – diese Nummer (z. B. COM5) kommt in CWKey |
| Silicon Labs Dual CP210x … Standard COM Port | nur für Tastung über DTR/RTS |
| Mikrofon / Lautsprecher (**USB Audio CODEC**) | Empfangston für den Decoder, Lautsprecher nur bei „Ton über Soundkarte“ |

**Verbindungsarten** (⚙ › Funkgerät):

| Verbindung | Wann |
|---|---|
| **CAT direkt** (empfohlen) | CWKey steuert das Gerät über den Enhanced COM Port, 38400 Baud. |
| **Hamlib rigctld** | Wenn sich mehrere Programme das Gerät teilen sollen. |
| **Nur Audio** | Neben N1MM & Co.: CWKey liest nur mit, sendet nie und öffnet keine Schnittstelle; die Frequenz kommt auf Wunsch per UDP von N1MM. |

**Senden:** über den **Keyer des Geräts** (empfohlen, sauberstes Timing), über **DTR/RTS** oder als **Ton über die Soundkarte**.

**Betriebssystem:** Windows 10 und 11 (64 Bit). Für Linux (AppImage) und macOS (Apple Silicon und Intel) gibt es eigene Pakete.

---

## ⚙️ Empfohlene Einstellungen am FT-991A

| Menü | Wert | Warum |
|---|---|---|
| **031 CAT RATE** | **38400 bps** | muss zur Geschwindigkeit in CWKey passen |
| 032 CAT TOT | 100 ms | Werkseinstellung |
| 033 CAT RTS | ENABLE | Werkseinstellung |
| **021 CW MEMORY 5** | **TEXT** | CWKey schreibt den Sendetext in Speicher 5 (bei rigctld: 017 CW MEMORY 1) |
| **060 PC KEYING** | **OFF** | beim Keyer des Geräts; DTR oder RTS nur bei DTR/RTS-Tastung |
| 056 CW BK-IN TYPE | SEMI oder FULL | nach Geschmack |
| 059 CW FREQ DISPLAY | PITCH OFFSET | sonst in CWKey „Menü 059 DIRECT FREQ“ einschalten |
| 070 / 071 / 072 | REAR / DAKY / USB | nur bei „Ton über die Soundkarte“ |

**In CWKey (⚙ › Funkgerät):** Yaesu FT-991A · CAT direkt · Enhanced COM Port · 38400 · Audio-Eingang „USB Audio CODEC“ · CW senden „Keyer des Geräts“. Unter ⚙ › Operator Rufzeichen, Locator und **Zeugnisklasse** eintragen.

> 🩺 **Danach einfach prüfen lassen:** ⚙ › **Funkgerät** › **„Einrichtung prüfen“**. CWKey zeigt für jeden Punkt grün, gelb oder rot – und bei Gelb oder Rot gleich, was zu tun ist. Am Gerät wird dabei nichts verstellt.

| Einrichtung prüfen | ⚙ › Funkgerät |
|---|---|
| ![Einrichtung prüfen](docs/vorschau/einrichtung-pruefen.png) | ![Einstellungen Funkgerät](docs/vorschau/einstellungen-funkgeraet.png) |

---

## 🖼️ Mehr Bilder

**Geräteleiste** mit Filter, IF SHIFT, APF, AGC, NB, DNR, Notch, ATT, Vorverstärker, RF GAIN, Leistung und TUNE:

![Geräteleiste](docs/vorschau/geraeteleiste.png)

**Display wie am Funkgerät:** OFFLINE, CONNECTING, Empfang und Senden auf einen Blick, mit Schnittstelle, Abstimmschritt, Leistung, SWR und Sendezeit. Vier Stile zur Wahl: Nacht-Glas, Bernstein-LCD, Bernstein-VFD und Hell-LCD.

![Zustände des Displays](docs/vorschau/display-zustand.png)
![Stile des Displays](docs/vorschau/frequenzanzeige.png)

**S-Meter** im eigenen Stil (Standard, Zeiger, LCD, Flachinstrument):

![S-Meter](docs/vorschau/s-meter.png)
![Zeiger und Flachinstrument](docs/vorschau/flachinstrument.png)

**Senden** mit ON AIR, Leistung, SWR und ALC · **CQ-Automatik** · eigene Sendung in eigener Zeile:

![Senden](docs/vorschau/senden.png)
![CQ-Automatik](docs/vorschau/cq-automatik.png)
![Eigene Zeilen](docs/vorschau/eigene-zeilen.png)

**Schon gearbeitet** · **Contest** mit F9 „LOG QSO +“ / F10 „VERWERFEN“ · **Logbuch**:

![Schon gearbeitet](docs/vorschau/schon-gearbeitet.png)
![Contest](docs/vorschau/contest.png)
![Logbuch](docs/vorschau/logbuch.png)

**Full HD:**

![Hauptfenster Full HD](docs/vorschau/hauptfenster-fullhd.png)

---

## 🚀 Installieren in fünf Minuten

1. **Treiber** installieren, dann das FT-991A per USB anschließen.
2. Aus den **[Releases](https://github.com/da6nel/cwkey-ft991a/releases/latest)** `CWKey-Setup.exe` laden und starten. Warnt Windows, auf „Weitere Informationen“ › „Trotzdem ausführen“ klicken.
3. Am FT-991A die Menüs **031, 021 und 060** wie oben einstellen.
4. In CWKey **⚙ › Funkgerät** und **⚙ › Operator** ausfüllen und speichern.
5. **⚙ › Funkgerät › „Einrichtung prüfen“** – alles grün? Dann viel Spaß beim ersten QSO!

Die **[Einrichtungsanleitung (PDF)](docs/CWKey-FT991A-Einrichtung.pdf)** führt Schritt für Schritt durch alles, mit Schnellstart-Seite zum Abhaken und Hilfe bei Ton-Problemen. Das **[Handbuch (PDF)](docs/CWKey-FT991A-Handbuch.pdf)** erklärt jede Funktion. Beide gibt es auf Deutsch und als **französische Fassung** (französischer Text, Bilder der englischen Oberfläche):

🇫🇷 **[Guide d’installation (PDF)](docs/CWKey-FT991A-Guide-Installation-FR.pdf)** · **[Manuel en français (PDF)](docs/CWKey-FT991A-Manuel-FR.pdf)**

Auf einen Blick: Die **Erklärbilder** zeigen jede Taste und Anzeige mit Nummer und kurzer Erklärung: **[Hauptfenster](docs/erklaerbilder/CWKey-FT991A-Erklaerbild-1-Hauptfenster.png)** · **[Skimmer](docs/erklaerbilder/CWKey-FT991A-Erklaerbild-2-Skimmer.png)** · **[Contest](docs/erklaerbilder/CWKey-FT991A-Erklaerbild-3-Contest.png)**

Ein Update wird einfach über die alte Version installiert – Einstellungen, Makros und Logbücher bleiben erhalten. CWKey meldet neue Versionen selbst, mit einer Leiste oben im Fenster.

🇫🇷 *Interface en français : choisir « Français » à l’installation. Hors d’Allemagne, laisser la classe de licence sur « non choisie ».*

**Hilfe:** Bei Problemen bitte die Datei `cwkey-log.txt` (⚙ › System › „Protokollordner öffnen“ bzw. Dokumente › CWKey), ein Bildschirmfoto und die Uhrzeit des Fehlers an **DA6NEL** schicken – die Datei `settings.json` bitte nicht, darin stehen Zugangsdaten.

---

## 🤝 Herkunft und Dank

Die FT-991A Edition ist eine eigenständige Weiterentwicklung von **Daniel Gappel, DA6NEL**, auf Grundlage von **CWKey** von **Ivan IZ0JNY** (mit **IC8TEM**, Costantino Cerrotta). Für andere Funkgeräte – SunSDR, Icom, FlexRadio, weitere Yaesu – gibt es die CWK-Programme von Ivan: **[github.com/IZ0JNY/CWKey](https://github.com/IZ0JNY/CWKey/releases)**.

Dekodierung mit **DeepCW** von e04 (MIT-Lizenz), Länderdaten aus `cty.dat` (AD1C), Schrift **DA6NEL Mono**.

<!-- cwkey-donate -->
---

### ☕ Offrimi un caffè / Buy me a coffee

CWKey è gratuito per tutti. Però, se lo usi, ti piace e vuoi contribuire allo sviluppo e alle ore spese per realizzarlo, è apprezzata una quota anche simbolica con PayPal.  
*CWKey is free for everyone. But if you use it, like it and want to contribute to its development and to the hours spent making it, even a token amount via PayPal is appreciated.*

[![PayPal 5 €](https://img.shields.io/badge/PayPal-5%20%E2%82%AC-8a949c?logo=paypal&logoColor=white)](https://paypal.me/IZ0JNY/5EUR) [![PayPal 10 €](https://img.shields.io/badge/PayPal-10%20%E2%82%AC-b5952f?logo=paypal&logoColor=white)](https://paypal.me/IZ0JNY/10EUR) [![PayPal 25 €](https://img.shields.io/badge/PayPal-25%20%E2%82%AC-b87333?logo=paypal&logoColor=white)](https://paypal.me/IZ0JNY/25EUR) [![PayPal 50 €](https://img.shields.io/badge/PayPal-50%20%E2%82%AC-c9a227?logo=paypal&logoColor=white)](https://paypal.me/IZ0JNY/50EUR) [![PayPal Offerta libera · Any amount](https://img.shields.io/badge/PayPal-Offerta%20libera%20%C2%B7%20Any%20amount-5f6b78?logo=paypal&logoColor=white)](https://paypal.me/IZ0JNY)

---

## Autori e licenza

Sviluppato da **IZ0JNY**, con **IC8TEM** (Costantino Cerrotta) come co-sviluppatore.

GNU General Public License v3.0 o successiva (file `LICENSE`). Copyright (C) 2026 IZ0JNY; parti Copyright (C) 2026 Costantino Cerrotta IC8TEM. Uso radioamatoriale, senza alcuna garanzia.

FT-991A Edition: Copyright (C) 2026 Daniel Gappel, DA6NEL – ebenfalls GNU General Public License v3.0 oder später.
