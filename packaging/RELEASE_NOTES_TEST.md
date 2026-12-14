**Testversion – noch nicht die fertige 0.9.7.** Zum Ausprobieren am FT-991A. Die stabile Version bleibt [0.9.6](https://github.com/da6nel/cwkey-ft991a/releases/latest).

Installation: `CWKey-0.9.7-Test-Setup.exe` herunterladen und über die vorhandene Version installieren. Einstellungen, Makros und Logbuch bleiben erhalten. Zurück zur 0.9.6: einfach deren Setup wieder installieren.

### Neu zum Testen
- **Lizenzwächter (⚙ › Operator › Lizenz):** Zeugnisklasse A, E oder N wählen. Im Band-Feld steht dann z. B. „KLASSE E ✓ · max. 100 W PEP“. Nicht freigegebene Bänder sind in der Bandauswahl blass mit Schloss. Senden auf einer gesperrten Frequenz geht nicht raus (oder fragt nach, je nach Einstellung). Ist die Leistung höher als erlaubt, erscheint „→ 75 W“ zum Anklicken.
- **Geräteleiste rechts in der Kopfzeile** (FT-991A über CAT oder rigctld): Knopf „FILTER 3000 ⌄“ (Klick öffnet die Auswahl 3000 / 1200 / 500 / 300 / 200 Hz, Mausrad schaltet weiter), NB, DNR, NOTCH, ATT, ein Knopf für den Vorverstärker (jeder Klick: IPO → AMP1 → AMP2), kleiner Leistungsregler (auch mit Mausrad, ±5 W) und **⚡ TUNE** (Strg + T). Ist das Fenster zu schmal, rutscht die Leiste in eine eigene Zeile darunter. Ausblenden: ⚙ › Anzeige › Geräteleiste.
- **Mehr Platz in der Mitte:** UTC-Feld schmaler, QSO-Assistent kompakter. „Letzte QSOs“ zeigt die 4 letzten QSOs und verschwindet nicht mehr; „alle im Logbuch ›“ öffnet das Logbuch. Hinweis im leeren Assistenten kürzer: „Rufzeichen eingeben → Name, QTH, frühere QSOs“.
- **Band-Feld:** außerhalb des CW-Bereichs kurz „⚠ Kein CW · 3.500–3.570“ (ganzer Satz beim Überfahren mit der Maus).
- **Verbindung prüfen (⚙ › Logbuch):** je ein Knopf für QRZ.com (Upload-Schlüssel und Nachschlagen), Club Log und HRDLog.net. Geprüft wird, was gerade in den Feldern steht, ohne ein QSO hochzuladen. Grün ✓ = in Ordnung, rot ✕ = mit Grund abgelehnt, gelb ● = nur erreichbar (bei HRDLog wird der Upload-Code erst beim ersten QSO bestätigt).
- **Einstellungen deutlicher:** Solange die Einstellungen offen sind, ist der Hauptbereich links auf 25 % Helligkeit abgedunkelt. Dekodierung und Wasserfall laufen weiter, anklicken lässt sich dort erst nach dem Schließen wieder etwas.
- **Speicher je Band:** Zur Frequenz merkt sich CWKey jetzt auch Filter und Leistung je Band.
- **Logbuch (Buch-Symbol oben rechts oder Strg + L):** alle QSOs, Suche, Band und Zeitraum, Doppelklick bearbeitet, QSO nachtragen, löschen. Je QSO der Upload-Status (QRZ / CL / HRD). Änderungen gehen an QRZ.com und Club Log weiter. Ein roter Punkt am Symbol zeigt fehlgeschlagene Uploads.
- **Prüfen und exportieren:** vor dem Export Hinweise zu unsicheren Rufzeichen, fehlenden RST, Doppel-QSOs, falschem Band und Frequenzen außerhalb der Lizenz; Export als ADIF oder CSV. Auch der Contest-Export prüft vorher.
- **HRDLog.net (⚙ › Logbuch):** jedes QSO sofort hochladen, mit Rufzeichen und Upload-Code.
- **Sichern und übertragen (⚙ › System):** alles in eine Datei (.cwkbak) sichern und wiederherstellen; automatische Sicherung beim Beenden (Dokumente › CWKey › Sicherungen, die letzten 10).

### Bitte besonders testen
1. Kopfzeile bei 1920 × 1080: Steht die Geräteleiste rechts oben, und ist „Letzte QSOs“ ganz sichtbar?
2. Filterauswahl, NB, DNR, NOTCH, ATT, Vorverstärker: stellt das FT-991A um, und zeigt die Leiste es auch an, wenn am Gerät gedrückt wird?
3. Leistungsregler und TUNE (Tuner stimmt ab, danach „✓ SWR …“).
4. Klasse E wählen, auf 40 m gehen und ein Makro senden: darf nicht rausgehen.
5. Ein QSO loggen, im Logbuch ändern: kommt die Änderung bei QRZ.com / Club Log an?
6. Sichern und auf einem anderen PC (oder nach Neuinstallation) wiederherstellen.
7. „Verbindung prüfen“ bei QRZ.com, Club Log und HRDLog: einmal mit richtigen, einmal mit absichtlich falschen Daten. Stimmen grün und rot?
