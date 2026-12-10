**CWKey FT-991A Edition von DA6NEL** ist eine Weiterentwicklung von CWKey (Original: IZ0JNY mit IC8TEM): ein schlanker CW-Decoder, Skimmer und Keyer – hier mit Anbindung an das **Yaesu FT-991A** über das USB-Kabel und mit **deutscher Oberfläche**. SunSDR (ExpertSDR3, TCI) und FlexRadio (SmartSDR) funktionieren weiterhin wie im Original.

### Vorschau
![Hauptfenster](https://github.com/da6nel/cwkey-ft991a/raw/main/docs/vorschau/hauptfenster.png)

<details><summary>Weitere Bilder: Einstellungen, Logbuch, Infoleiste</summary>

![Einstellungen](https://github.com/da6nel/cwkey-ft991a/raw/main/docs/vorschau/hauptfenster-einstellungen.png)
![Funkgerät](https://github.com/da6nel/cwkey-ft991a/raw/main/docs/vorschau/einstellungen-radio.png)
![Logbuch](https://github.com/da6nel/cwkey-ft991a/raw/main/docs/vorschau/einstellungen-log.png)
![Infoleiste](https://github.com/da6nel/cwkey-ft991a/raw/main/docs/vorschau/infoleiste-ok.png)
</details>

### Neu in 0.6.11
- **Neues Hauptfenster im Konsolenstil**: große Frequenzanzeige in der Schrift **DA6NEL Mono**, daneben beschriftete Messfelder (Mode, Tempo, S/N, XIT, Strich/Punkt, Verbindung). Der Wasserfall hat jetzt ein feines Raster.
- **Dekodierter Text als Karte** mit Kopfzeile (Cluster, AFC, Rec, Leeren). Er steht standardmäßig in DA6NEL Mono; eine andere Schrift lässt sich unter ⚙ › Anzeige wählen.
- **Makros als einzelne Tasten** F1–F8 in einer Reihe, jeweils mit blauem F-Kürzel.

### Neu in 0.6.10
- **Gesendeter Text in eigener Farbe und Größe**: ⚙ › Anzeige › Text › „Farbe gesendeter Text“ und „Größe gesendeter Text“ für die Zeile „TX ›“ unten im Hauptfenster (Standard: Orange, 12 pt).

### Neu in 0.6.9
- **Neues Erscheinungsbild** wie im Entwurf: einheitliches dunkles Design für das ganze Programm, flache Eingabefelder und Auswahllisten, blaue Schalter, Liniensymbole in Tastenleiste und Einstellungen.
- **Einstellungen breiter und übersichtlicher**: Erklärung unter jeder Einstellung über die ganze Breite, Zahlenfelder ohne Pfeiltasten (Mausrad und Tastatur gehen weiter).
- **Makros in den Einstellungen** (⚙ › Makros) statt eigenem Reiter: Platzhalter, F1–F8 und Umschalt + F1–F8; Änderungen gelten sofort.
- **Kennzeichnung der Fassung**: „FT-991A Edition · DA6NEL“ in Titelleiste, Tastenleiste (Klick öffnet die Info), Einstellungen und Info-Fenster, mit Hinweis auf das Original von IZ0JNY.

### Neu in 0.6.8
- **Neue Einstellungen als Seitenleiste**: ⚙ öffnet die Einstellungen rechts im Hauptfenster – Wasserfall und Text rücken zusammen, nichts wird verdeckt. Bereiche Funkgerät, Operator, Logbuch, Decoder, Anzeige, Skimmer und System; jede Einstellung mit einer kurzen Erklärung, Ein/Aus als Schalter.
- **Infoleiste nach dem Loggen**: über der Eingabezeile, zeigt nur die eingeschalteten Ziele (Log4OM, QRZ.com, Club Log) mit Ergebnis; schließt sich nach 8 s, bei Fehlern bleibt sie mit „Erneut senden“ stehen. Abschaltbar in ⚙ › Logbuch.
- **Club Log**: QSOs in Echtzeit hochladen (E-Mail, App-Passwort, Rufzeichen, API-Schlüssel vom Club-Log-Helpdesk). Nach einer abgelehnten Anmeldung pausiert der Upload, damit Club Log die IP nicht sperrt.
- **Updates** kommen jetzt aus diesem Repository statt vom Original (das keine FT-991A-Anbindung hat). Funktioniert nur, wenn das Repository öffentlich ist.

### Neu in 0.6.7
- **CW als Ton über die Soundkarte (wie Fldigi)**: neue Sendeart unter ⚙ › Funkgerät › „CW senden“. CWKey erzeugt den Morseton selbst mit weichen Flanken (einstellbar, Standard 5 ms) und exaktem Timing aus dem Soundkartentakt; das FT-991A sendet in DATA-LSB. Tonpegel einstellbar, Tonhöhe = CW-Pitch. Am Gerät wie für Fldigi: Menü 070 = REAR, 071 = DAKY, 072 = USB.

### Neu in 0.6.6
- **Automatisch auf CW**: CWKey stellt das FT-991A beim Verbinden und vor jedem Senden auf **CW-L** (oder CW-U, einstellbar in ⚙ › Funkgerät) – kein Umschalten von Hand mehr.
- **QRZ.com-Logbuch**: Jedes geloggte QSO kann über die Logbook-API von QRZ.com hochgeladen werden (⚙ › Log QSO: Haken setzen und API-Schlüssel eintragen). Braucht ein QRZ-Abo ab Stufe „XML“.

### Yaesu FT-991A (ab 0.6.5)
- **Steuerung (CAT)** direkt über die COM-Schnittstelle (z. B. COM5, 38.400 Baud, „Enhanced COM Port“) oder über **Hamlib rigctld** (TCP 4532), damit WSJT-X, Log4OM & Co. das Gerät gleichzeitig nutzen können.
- **Empfangsaudio** vom eingebauten „USB Audio CODEC“ – kein zusätzliches Kabel.
- **CW senden** über den Keyer des Geräts (Textspeicher bzw. send_morse bei rigctld) oder per **DTR/RTS** auf der zweiten COM-Schnittstelle („Standard COM Port“, Menü 060 PC KEYING).
- Frequenz, Betriebsart (CW-U/CW-L), Split über VFO-B, Sendestatus, S-Meter, Tempo und CW-Pitch laufen über CAT mit.
- **Skimmer** auf dem Empfangsaudio (das FT-991A hat keinen IQ-Ausgang): sieht so viel wie das CW-Filter breit ist, max. 3 kHz.
- **Deutsche Oberfläche**: startet auf einem deutschen Windows automatisch auf Deutsch, sonst ⚙ › „Lingua / Language / Sprache“ › Deutsch.

## Download

| System | Datei | Start |
|---|---|---|
| Windows 10/11 64 Bit | **CWKey-Setup.exe** (Installer) | Starten, **Deutsch** wählen und den Schritten folgen. Windows warnt, weil das Programm nicht signiert ist: „Weitere Informationen“ › „Trotzdem ausführen“. |
| Linux x86_64 | **CWKey-x86_64.AppImage** | Mit `chmod +x CWKey-x86_64.AppImage` ausführbar machen, dann doppelklicken. |
| macOS Apple Silicon (M1–M4) | **CWKey-macOS-AppleSilicon.zip** | Entpacken und CWKey in „Programme“ ziehen. Beim ersten Mal Rechtsklick › „Öffnen“. Meldet macOS „beschädigt“: im Terminal `xattr -cr /Applications/CWKey.app`. |
| macOS Intel | **CWKey-macOS-Intel.zip** | Wie oben. |
| Handbuch | **CWKey-Manual.pdf** (englisch), **CWKey-Manuale.pdf** (italienisch) | Handbuch des Originalprogramms. Die Einrichtung des FT-991A steht auf Deutsch in `docs/FT-991A.md` im Repository. |

## FT-991A einrichten (Kurzfassung)

1. Am Gerät: Menü 031 CAT RATE = **38400**; Menü 021 CW MEMORY 5 = **TEXT** (bei rigctld Menü 017 CW MEMORY 1); für DTR/RTS-Tastung Menü 060 PC KEYING = **DTR** bzw. **RTS**.
2. In CWKey unter ⚙ › Funkgerät: „Yaesu FT-991A (CAT / rigctld)“, CAT-Schnittstelle (z. B. COM5), 38400 Baud, Audio-Eingang „USB Audio CODEC“.
3. Bei rigctld vorher starten, z. B. `rigctld -m 1035 -r COM5 -s 38400`.

Original von **IZ0JNY** mit **IC8TEM** (https://github.com/IZ0JNY/CWKey). Freie Software unter der **GNU GPL 3.0**. Die CW-Erkennung nutzt das neuronale Netz **DeepCW** von e04 (MIT-Lizenz). Keine Gewährleistung.
