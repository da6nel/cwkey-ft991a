## CWKey 0.9.9 FT-991A – Testversion „Nachtthema“

**Vorabversion zum Ausprobieren.** Die aktuelle Hauptversion bleibt 0.9.8. Installiert wird über die bestehende Version; Einstellungen und Logbuch bleiben erhalten.

### Neu in dieser Testversion
- **Nachtthema:** Bernstein statt Blau als Akzentfarbe, wie beleuchtete Anzeigen an der Frontplatte. Dunkle Schrift auf Bernstein-Flächen.
- **LED-Tasten:** Geräteleiste, Cluster, AFC, ·–, Rec und Anheften haben oben einen Leuchtstrich, der bei „an“ leuchtet.
- **Gravierte Gruppentitel** auf der Rahmenlinie: VFO, S-METER, BAND, BETRIEB, UTC, WASSERFALL, DEKODIERT, QSO-ASSISTENT, MAKROS.
- **S-Meter mit Zeiger** im Kopfbereich (CAT, S1–S9 und +20/+40/+60). Beim Senden zeigt es Leistung, SWR (rot ab der Grenze aus ⚙) und ALC. Sichtbar ab etwa 1480 px Fensterbreite.
- **Wasserfall** in Nachtblau → Bernstein → Weiß, Punkt/Strich-Balken in Bernstein.
- **Log QSO und Stop** im selben Frontplatten-Stil wie die übrigen Tasten: grüne bzw. rote Schrift, leicht getönter Rand. Die LED bei Log QSO leuchtet grün, sobald ein Rufzeichen zum Loggen da ist; bei Stop blinkt sie rot, solange gesendet wird oder die CQ-Automatik läuft.
- **Letzte QSOs** als Fenster: Der Link unten im QSO-Assistenten zeigt die letzten 10 QSOs; der Assistent hat dafür die ganze Höhe.

Decoder, Keyer und CAT-Ablauf sind unverändert.

### So sieht es aus
*Aufgenommen am Rechner mit einem nachgebildeten Funkgerät (deshalb steht oben „SunSDR2DX · TCI“); am FT-991A steht dort „FT-991A · CAT“.*

**Full HD (1920 px):** S-Meter im Kopfbereich, Geräteleiste in der Kopfzeile, LED-Tasten, gravierte Titel, Punkt/Strich unter den Buchstaben in Bernstein
![Hauptfenster Full HD](https://github.com/da6nel/cwkey-ft991a/releases/download/v0.9.9-test/1-hauptfenster-fullhd.png)

**Beim Senden:** Das S-Meter zeigt Leistung (95 W), SWR und ALC
![S-Meter beim Senden](https://github.com/da6nel/cwkey-ft991a/releases/download/v0.9.9-test/2-s-meter-senden.png)

**RF GAIN** aufgeklappt
![RF GAIN](https://github.com/da6nel/cwkey-ft991a/releases/download/v0.9.9-test/3-rf-gain.png)

**Letzte QSOs** als Fenster (Link unten im QSO-Assistenten)
![Letzte QSOs](https://github.com/da6nel/cwkey-ft991a/releases/download/v0.9.9-test/4-letzte-qsos.png)

**Schmaleres Fenster (1400 px):** Geräteleiste in eigener Zeile, S-Meter ausgeblendet (erscheint ab etwa 1480 px)
![Hauptfenster 1400 px](https://github.com/da6nel/cwkey-ft991a/releases/download/v0.9.9-test/5-hauptfenster-1400.png)

### Bitte prüfen
1. Gefällt das Aussehen im Betrieb (Tag und Nacht, verschiedene Fenstergrößen)?
2. Bewegt sich das S-Meter passend zur Anzeige am FT-991A, und stimmen beim Senden PO, SWR und ALC?
3. Ist irgendwo Text abgeschnitten oder schlecht lesbar?
