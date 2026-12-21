## CWKey 0.9.11 FT-991A Edition – Testversion

**Vorabversion zum Ausprobieren.** Die aktuelle Vollversion bleibt 0.9.10. Zum Installieren `CWKey-0.9.11-Test-Setup.exe` laden und über die bisherige Version installieren – Einstellungen, Makros und Logbücher bleiben erhalten.

### Neu: Einrichtung prüfen
Unter **⚙ › Funkgerät › Einrichtung prüfen** prüft CWKey die gespeicherte Einstellung und zeigt für jeden Punkt eine Ampel mit Erklärung und – bei Gelb oder Rot – was zu tun ist. **Am Funkgerät wird dabei nichts verstellt**, die Menüs werden nur gelesen.

- **CAT direkt:** Treiber (Silicon Labs CP2105), richtige Schnittstelle (Enhanced statt Standard), Verbindung zum FT-991A, Menüs 017–021 CW MEMORY, 059 CW FREQ DISPLAY und 060 PC KEYING, Audio-Eingang „USB Audio CODEC“ und 3 Sekunden Messung des Empfangspegels.
- **Hamlib rigctld:** Verbindung, Audio und Pegel; die Menüs zeigt CWKey als Hinweis zum Nachsehen am Gerät.
- **Nur Audio:** Audio-Eingang, Pegel und – wenn eingeschaltet – ob Frequenzdaten von N1MM ankommen.

### Neu: Senden prüfen
Der Knopf **„Probe senden (5 W)“** sendet „VVV DE &lt;Rufzeichen&gt;“ mit 5 W auf der eingestellten Frequenz (der Lizenzwächter gilt), misst Ausgangsleistung, SWR und ALC und prüft, ob der Decoder die Probe im Mithörton mitliest. Danach wird die vorherige Leistung wieder eingestellt.
In **„Nur Audio“** heißt der Knopf **„Mithören prüfen (30 s)“**: In der Zeit im anderen Programm (z. B. N1MM) eine kurze Probe senden, CWKey prüft, ob der Decoder sie liest.

Alle Ergebnisse und die rohen Antworten des Geräts stehen zusätzlich im Protokoll **Dokumente › CWKey › cwkey-log.txt** – bitte nach dem Test mitschicken.

### Weitere Änderungen
- **„Schon gearbeitet“** im QSO-Assistenten jetzt als roter Balken über die ganze Breite mit ⚠ und weißer Schrift.
- **„Rufzeichen erkannt – übernehmen“** schlägt keine Wörter aus der eigenen Sendung mehr vor (z. B. FT991A, G5RV aus der Stationsbeschreibung).

### Bitte testen
1. ⚙ › Funkgerät › **Einrichtung prüfen** – stimmen die Ampeln mit dem Gerät überein? (Gern einmal Menü 021 kurz auf MESSAGE stellen, „Erneut prüfen“, und wieder zurück.)
2. **Probe senden** auf einer freien Frequenz mit Antenne oder Kunstantenne.
3. Wer kann: „Nur Audio“ mit N1MM und „Mithören prüfen“.
4. `cwkey-log.txt` an DA6NEL schicken.

73 de DA6NEL
