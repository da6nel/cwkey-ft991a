## CWKey 0.9.8 FT-991A – Testversion „Nur Audio“

**Vorabversion zum Testen, nicht die aktuelle Version.** Die aktuelle Version bleibt [0.9.7](https://github.com/da6nel/cwkey-ft991a/releases/latest).

### Neu: Verbindungsart „Nur Audio“
Für den Betrieb **neben N1MM Logger+** (oder einem anderen Programm, das CAT und Tastung hält): CWKey dekodiert nur mit.

- ⚙ › Funkgerät › Verbindung: **„Nur Audio (ohne CAT, sendet nicht)“**
- CWKey öffnet **keine COM-Schnittstelle** und **sendet nie** – N1MM bleibt ungestört.
- Dekodieren, Skimmer und QSO-Assistent (Land, „schon gearbeitet“, QRZ.com) laufen wie gewohnt.
- Makros, Texteingabe und Log QSO sind ausgeblendet; unten steht „NUR AUDIO – Senden und Loggen im anderen Programm“. Unter „Link“ steht AUDIO.
- **Frequenz von N1MM übernehmen** (wahlweise): In N1MM unter *Config › Configure Ports, Mode Control, Winkey, etc. › Broadcast Data* den Haken bei **„Radio“** setzen und als Adresse `127.0.0.1:12060` eintragen. CWKey liest dann Frequenz, Mode und „sendet gerade“ mit: Band und Lizenzzeile stimmen, und während N1MM sendet, wird das eigene Signal nicht ausgewertet.
- Ohne N1MM-Rundsendung: Frequenz von Hand über die Bandauswahl oder das Mausrad (verstellt das Funkgerät nicht).

### Einrichten (Beispiel FT-991A mit N1MM)
1. N1MM wie gewohnt mit CAT auf dem „Enhanced COM Port“ betreiben.
2. In CWKey ⚙ › Funkgerät: Funkgerät „Yaesu FT-991A“, Verbindung **Nur Audio**, Audio-Eingang **USB Audio CODEC**, „Frequenz von N1MM übernehmen“ an, Port 12060. Speichern.
3. In N1MM Broadcast Data › Radio an (127.0.0.1:12060).

### Bitte prüfen
1. Startet CWKey ohne Fehlermeldung zur COM-Schnittstelle, während N1MM läuft?
2. Dekodiert CWKey das Empfangsaudio?
3. Erscheint die Frequenz von N1MM in der Kopfzeile, und folgt sie beim Abstimmen in N1MM?
4. Wird beim Senden aus N1MM kein eigener Text als Gegenstation ausgewertet?

Rückmeldung bitte an DA6NEL (da6nel@darc.de) mit der Datei `cwkey-log.txt` (⚙ › System).
