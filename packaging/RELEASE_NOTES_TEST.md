## CWKey 0.9.11 FT-991A Edition – Testversion 2

**Vorabversion zum Ausprobieren.** Die aktuelle Vollversion bleibt 0.9.10. Zum Installieren `CWKey-0.9.11-Test2-Setup.exe` laden und über die bisherige Version installieren – Einstellungen, Makros und Logbücher bleiben erhalten.

### Neu: Aktion WWA 01/2027 – Alarm für Sonderstationen
Für den **World Wide Award** (01.–31.01.2027, CW 10 Punkte, jede Station einmal pro Tag, Band und Betriebsart) gibt es eine eigene Aktion mit Liste der Stationsrufzeichen (DA0WWA, GB2WWA, II1WWA …).

- **Alarmleiste über dem Wasserfall** (nur optisch, kein Ton): zeigt die neueste Station der Liste, die gerade **in CW** gemeldet wird und **heute auf diesem Band noch offen** ist – mit Land, Frequenz, Band, Alter und Quelle. Neue Meldungen leuchten eine Minute lang grün. **Klick** = Frequenz einstellen und Rufzeichen übernehmen. Vor dem 1.1. kündigt die Leiste den Beginn an.
- **Fenster „Liste ›“:** alle gemeldeten Stationen als Tabelle – grün = heute auf diesem Band noch offen, grau = heute schon gearbeitet (Dupe), dunkel = für die eigene Zeugnisklasse nicht erlaubt. Spalte „Heute gearbeitet“ zeigt je Band ✓. Doppelklick = QSY und Rufzeichen.
- **Quellen:** Reverse Beacon Network (CW-Skimmer weltweit, Login mit eigenem Rufzeichen), der eigene DX-Cluster und der eigene Decoder („gehört“). Nur CW, nur 80/40/20/15/10 m.
- **Punkte vorläufig** aus dem eigenen Log mit Fortschritt Bronze 500 / Silber 2000 / Gold 4000. Gewertet wird nur, was auf hamaward.cloud unter dem eigenen Rufzeichen erscheint – Knopf „hamaward.cloud öffnen“.
- **Einstellungen und Liste** (Reiter im Fenster): Aktion an/aus, RBN an/aus, Zeitraum, Rufzeichenliste bearbeitbar (eine Station je Zeile, alle 96 Stationsrufzeichen der Teamseite einzeln), „Liste einfügen …“ übernimmt neue Rufzeichen aus dem kopierten Text der Teamseite. Gespeichert in **Dokumente › CWKey › Aktionen › WWA-2027-01.json** (weitergebbar, auch für das RTTY-Projekt).
- **Weitere Aktionen:** Im Reiter „Einstellungen und Liste“ lässt sich eine Aktion wählen oder mit **„Neue Aktion (Kopie) …“** eine neue anlegen (z. B. WWA im Juni: Liste und Regeln werden übernommen, Name und Zeitraum anpassen). Beim Start wählt CWKey selbst die laufende Aktion bzw. die, die in den nächsten 14 Tagen beginnt.
- Der Knopf **„Liste ›“** in der Leiste im Stil der übrigen Knöpfe (DA6NEL Mono, Leuchtstrich oben), Schrift in Aktionsfarbe.
- **Zum Ausprobieren schon jetzt:** Haken „Schon vor dem Beginn ausprobieren“ – dann alarmiert CWKey sofort; Punkte zählen erst ab 1.1. Zum Testen kann man auch ein beliebiges aktives Rufzeichen in die Liste schreiben.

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
- **Pitch-Marken** links und rechts im Wasserfall länger: dort sitzt das Signal genau richtig.
- **„Schon gearbeitet“** im QSO-Assistenten jetzt als roter Balken über die ganze Breite mit ⚠ und weißer Schrift.
- **„Rufzeichen erkannt – übernehmen“** schlägt keine Wörter aus der eigenen Sendung mehr vor (z. B. FT991A, G5RV aus der Stationsbeschreibung).

### Bitte testen
0. **WWA:** „Liste ›“ › Einstellungen › „Schon vor dem Beginn ausprobieren“ an, Speichern – erscheinen gemeldete Stationen? (Zum Test z. B. ein gerade aktives Rufzeichen in die Liste aufnehmen.)
1. ⚙ › Funkgerät › **Einrichtung prüfen** – stimmen die Ampeln mit dem Gerät überein? (Gern einmal Menü 021 kurz auf MESSAGE stellen, „Erneut prüfen“, und wieder zurück.)
2. **Probe senden** auf einer freien Frequenz mit Antenne oder Kunstantenne.
3. Wer kann: „Nur Audio“ mit N1MM und „Mithören prüfen“.
4. `cwkey-log.txt` an DA6NEL schicken.

73 de DA6NEL
