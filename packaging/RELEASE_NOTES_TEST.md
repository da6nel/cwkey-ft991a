**Testversion – noch nicht die fertige 0.9.7.** Zum Ausprobieren am FT-991A. Die stabile Version bleibt [0.9.6](https://github.com/da6nel/cwkey-ft991a/releases/latest).

Installation: `CWKey-0.9.7-Test-Setup.exe` herunterladen und über die vorhandene Version installieren. Einstellungen, Makros und Logbuch bleiben erhalten. Zurück zur 0.9.6: einfach deren Setup wieder installieren.

### Neu zum Testen
- **Lizenzwächter (⚙ › Operator › Lizenz):** Zeugnisklasse A, E oder N wählen. Im Band-Feld steht dann z. B. „KLASSE E ✓ · max. 100 W PEP“. Nicht freigegebene Bänder sind in der Bandauswahl blass mit Schloss. Senden auf einer gesperrten Frequenz geht nicht raus (oder fragt nach, je nach Einstellung). Ist die Leistung höher als erlaubt, erscheint „→ 75 W“ zum Anklicken.
- **Geräteleiste unter den Kopffeldern** (FT-991A über CAT oder rigctld): Filter 3000 / 1200 / 500 / 300 / 200 Hz (Mausrad schaltet weiter), NB, DNR, NOTCH, ATT, IPO / AMP1 / AMP2, Leistungsregler und **⚡ TUNE** (Strg + T). Ausblenden: ⚙ › Anzeige › Geräteleiste.
- **Speicher je Band:** Zur Frequenz merkt sich CWKey jetzt auch Filter und Leistung je Band.
- **Logbuch (Buch-Symbol oben rechts oder Strg + L):** alle QSOs, Suche, Band und Zeitraum, Doppelklick bearbeitet, QSO nachtragen, löschen. Je QSO der Upload-Status (QRZ / CL / HRD). Änderungen gehen an QRZ.com und Club Log weiter. Ein roter Punkt am Symbol zeigt fehlgeschlagene Uploads.
- **Prüfen und exportieren:** vor dem Export Hinweise zu unsicheren Rufzeichen, fehlenden RST, Doppel-QSOs, falschem Band und Frequenzen außerhalb der Lizenz; Export als ADIF oder CSV. Auch der Contest-Export prüft vorher.
- **HRDLog.net (⚙ › Logbuch):** jedes QSO sofort hochladen, mit Rufzeichen und Upload-Code.
- **Sichern und übertragen (⚙ › System):** alles in eine Datei (.cwkbak) sichern und wiederherstellen; automatische Sicherung beim Beenden (Dokumente › CWKey › Sicherungen, die letzten 10).

### Bitte besonders testen
1. Filterknöpfe, NB, DNR, NOTCH, ATT, IPO: stellt das FT-991A um, und zeigt die Leiste es auch an, wenn am Gerät gedrückt wird?
2. Leistungsregler und TUNE (Tuner stimmt ab, danach „✓ SWR …“).
3. Klasse E wählen, auf 40 m gehen und ein Makro senden: darf nicht rausgehen.
4. Ein QSO loggen, im Logbuch ändern: kommt die Änderung bei QRZ.com / Club Log an?
5. Sichern und auf einem anderen PC (oder nach Neuinstallation) wiederherstellen.
