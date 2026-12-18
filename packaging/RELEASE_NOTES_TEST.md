## CWKey 0.9.9 FT-991A – Testversion 2 (Nachtthema + Filter)

**Vorabversion zum Ausprobieren.** Die aktuelle Hauptversion bleibt 0.9.8. Diese Testversion ersetzt die erste Testversion vom Nachtthema. Sie wird über die bestehende Version installiert; Einstellungen und Logbuch bleiben erhalten.

### Neu gegenüber Testversion 1
- **Weitere Filter in der Geräteleiste** (nur FT-991A über CAT). Reihenfolge: FILTER · SHIFT · APF · NB · DNR · NOTCH · AGC · ATT · AMP1 · RF · Leistung · TUNE
  - **SHIFT (IF Shift):** Mit dem Mausrad verschiebt man in Schritten von 20 Hz. Ein Klick öffnet einen Regler von −1000 bis +1000 Hz mit der Taste „Mitte (0)“.
  - **APF (Audio-Peak-Filter):** Ein Klick schaltet ihn an oder aus. Mit dem Mausrad verschiebt man die Mitte von −250 bis +250 Hz.
  - **AGC:** Jeder Klick schaltet weiter, in der Reihenfolge FAST → MID → SLOW → AUTO → AUS.
  - **NB und DNR** zeigen ihre Stärke an und lassen sie per Mausrad einstellen (NB 0–10, DNR 1–15). Ein Klick schaltet wie bisher an oder aus.
  - **NOTCH:** Ein Klick schaltet wie bisher das automatische Notch. Das Mausrad schaltet zusätzlich einen manuellen Notch ein und verschiebt ihn (10–3200 Hz).
- **Tasten mit mehr 3D-Wirkung:** Sie haben einen kräftigeren Verlauf, einen Schatten und geben beim Drücken sichtbar nach. Alle Ecken sind jetzt gleich rund.
- **Ausgeschaltete Tasten haben jetzt weiße Schrift.** Beim Senden werden sie nur abgedunkelt.
- **Log QSO und Stop** sind so hoch wie das Eingabefeld, und Stop schließt rechts bündig mit F8 ab.
- **Das S-Meter hat Vorrang vor der UTC-Box:** Das Meter erscheint schon ab etwa 1300 px. Die UTC-Uhr steht dann ohne Rahmen oben rechts im freien Bereich.

Gleich geblieben gegenüber Testversion 1 sind das Nachtthema (Bernstein), die LED-Tasten, die gravierten Gruppentitel, das S-Meter mit PO/SWR/ALC beim Senden und das Fenster „Letzte QSOs“. Decoder, Keyer und der übrige CAT-Ablauf sind unverändert.

### So sieht es aus
*Die Bilder sind am Rechner mit einem nachgebildeten Funkgerät aufgenommen, deshalb steht oben „SunSDR2DX · TCI“. Am FT-991A steht dort „FT-991A · CAT“.*

**Full HD mit 130 % Skalierung:** S-Meter, neue Filtertasten, 3D-Tasten
![Hauptfenster 1920 px, 130 %](https://github.com/da6nel/cwkey-ft991a/releases/download/v0.9.9-test2/1-hauptfenster-fullhd-130.png)

**IF SHIFT** aufgeklappt
![IF SHIFT](https://github.com/da6nel/cwkey-ft991a/releases/download/v0.9.9-test2/2-if-shift.png)

**Beim Senden:** Das S-Meter zeigt Leistung, SWR und ALC; die UTC-Uhr steht in eigener Box
![S-Meter beim Senden](https://github.com/da6nel/cwkey-ft991a/releases/download/v0.9.9-test2/3-s-meter-senden.png)

**Schmaleres Fenster (1400 px):** Das S-Meter bleibt sichtbar, die Geräteleiste steht in eigener Zeile
![Hauptfenster 1400 px](https://github.com/da6nel/cwkey-ft991a/releases/download/v0.9.9-test2/4-hauptfenster-1400.png)

**Letzte QSOs** als Fenster
![Letzte QSOs](https://github.com/da6nel/cwkey-ft991a/releases/download/v0.9.9-test2/5-letzte-qsos.png)

### Bitte prüfen
1. Schalten SHIFT, APF, AGC, NB/DNR-Stärke und der manuelle Notch am FT-991A wirklich um, und zeigt CWKey nach einer Änderung am Gerät den richtigen Wert an?
2. Wird das S-Meter bei deiner Skalierung (1920 px, 130 %) angezeigt?
3. Gefallen dir die Tasten mit dem 3D-Look, Log QSO und Stop eingeschlossen?
4. Ist irgendwo Text abgeschnitten oder schlecht lesbar?
