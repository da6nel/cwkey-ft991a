**⚠ Testversion – noch keine offizielle Version.** Bitte nur zum Ausprobieren. Die aktuelle Version bleibt 0.8.1; das Programm meldet diese Testversion niemandem als Update. Einstellungen, Logbuch und Contest-Logs bleiben beim Installieren erhalten. Zurück: einfach den Installer von 0.8.1 darüber installieren.

### Neu in 0.9.0 (Test)
- **Neuer Decoder-Motor aus CWK 1.4** von Ivan IZ0JNY („CWK Core“):
  - **QRN-Bereinigung vor DeepCW**: breitbandige Störungen (Prasseln, Klicks einer starken Nachbarstation) werden gedämpft, bevor das neuronale Netz liest – beim Dekodieren und im Skimmer.
  - **Rufzeichen-Nachlesen**: unsichere Rufzeichen werden mit den DeepCW-Wahrscheinlichkeiten gegen die Rufzeichen-Datenbank geprüft; Wiederholungen der Station zählen zusammen. Wirkt im Dekodierfenster, bei den Rufzeichen-Chips (das nachgelesene Call steht vorn und ersetzt die verlesene Schreibweise), im QSO-Assistenten, im Wasserfall und im Skimmer.
  - **Skimmer**: reine Rauschzeilen („EEIETIS“, „ESIESIESI“) werden ausgeblendet; Signale, die nur DeepCW gelesen hat, erscheinen jetzt auch.
- **Trust-Taste im Skimmer** (links neben „Skimmer an“, ab Werk an): nur sicher gelesene Zeilen. Oben steht, wie viele ausgeblendet sind.
- **Schrift DA6NEL Mono** jetzt auch in Statuszeile, Empfangsinfo, Eingabefeldern, Makro-Editor, Contest-Einstellungen und Bandstreifen. Eine unter ⚙ › Anzeige gewählte eigene Schrift bleibt.

Bitte beim Testen am FT-991A auf die Rufzeichen im Dekodierfenster und bei den Chips achten und mit 0.8.1 vergleichen.
