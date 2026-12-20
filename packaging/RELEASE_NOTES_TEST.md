## CWKey 0.9.10 FT-991A – Testversion (Frequenzanzeige + S-Meter)

**Vorabversion zum Ausprobieren.** Die aktuelle Hauptversion bleibt 0.9.9. Die Testversion wird über die bestehende Version installiert; Einstellungen und Logbuch bleiben erhalten.

### Neu: Aussehen wählbar (⚙ › Anzeige)
Beide Einstellungen gelten **nach einem Neustart** von CWKey. Voreingestellt ist jeweils „wie bisher“ – wer nichts ändert, sieht keinen Unterschied.

**Frequenzanzeige**
- **Nacht-Glas (wie bisher):** weiße Ziffern auf dunklem Glas.
- **Bernstein-LCD:** hinterleuchtetes Bernstein-Feld mit dunklen Ziffern und leichtem Schatten.
- **Bernstein-VFD (glühend):** glühende Bernstein-Ziffern auf dunklem Glas.
- **Hell-LCD:** blasses Bernstein mit schwarzen Ziffern, gut bei Tageslicht.

Es ändern sich nur Farben, Hintergrund und Schatten, nie die Größe.

**Neu beim Abstimmen (in allen Stilen)**
- **Klick auf eine Ziffer** setzt dort den Abstimmschritt. Ein Strich darunter zeigt ihn dauerhaft an. Das **Mausrad neben den Ziffern** stimmt in diesem Schritt ab.
- **Mausrad über einer Ziffer** stimmt wie bisher in genau dieser Stelle ab.
- **Rechtsklick auf eine Ziffer** rundet ab dieser Stelle (3.541.270 → 3.541.000).

**Aussehen S-Meter**
- **Standard (wie bisher):** Nacht-Glas mit weißem Zeiger.
- **Zeiger (hinterleuchtetes Instrument):** Bernstein-Zifferblatt „SIGNAL LEVEL“ mit Lampenschein, dunkler Skala, dunkelrotem Bereich ab S9 und rotem Zeiger. Beim Senden zeigt der Zeiger die Leistung auf der äußeren Skala; innen steht die SWR-Skala (rot ab der SWR-Grenze aus ⚙), der aktuelle Wert als ▲.
- **LCD (Segmente):** 15 Segmente S1…S9 und +10…+60 dB, der Spitzenwert hält 2 Sekunden; darunter Ablesung und ≈ dBm. Beim Senden drei Balken PO, SWR und ALC.

Die Werte kommen wie bisher per CAT vom FT-991A: SM0 beim Empfang, RM5/RM6/RM4 (PO/SWR/ALC) beim Senden.

### So sieht es aus
*Die Bilder sind am Rechner mit einem nachgebildeten Funkgerät aufgenommen, deshalb steht oben „TCI“. Am FT-991A steht dort „CAT“.*

**Bernstein-LCD + Zeiger**
![Bernstein-LCD und Zeiger](https://github.com/da6nel/cwkey-ft991a/releases/download/v0.9.10-test/1-bernstein-lcd-zeiger.png)

**Beim Senden:** Zeiger zeigt die Leistung, innen das SWR
![Senden mit Zeiger](https://github.com/da6nel/cwkey-ft991a/releases/download/v0.9.10-test/2-senden-zeiger.png)

**Bernstein-VFD + LCD-S-Meter**
![VFD und LCD-S-Meter](https://github.com/da6nel/cwkey-ft991a/releases/download/v0.9.10-test/3-vfd-lcd-meter.png)

**Hell-LCD**
![Hell-LCD](https://github.com/da6nel/cwkey-ft991a/releases/download/v0.9.10-test/4-hell-lcd.png)

**LCD-S-Meter beim Senden:** PO, SWR und ALC
![LCD-S-Meter beim Senden](https://github.com/da6nel/cwkey-ft991a/releases/download/v0.9.10-test/5-lcd-meter-senden.png)

**Die Einstellungen** unter ⚙ › Anzeige
![Einstellungen](https://github.com/da6nel/cwkey-ft991a/releases/download/v0.9.10-test/6-einstellungen-anzeige.png)

### Bitte prüfen
1. Stimmen S-Meter und Zeiger am FT-991A mit der Anzeige am Gerät grob überein, beim Empfang und beim Senden (PO, SWR)?
2. Sind die Ziffern in allen vier Stilen gut lesbar, auch beim Senden (rotes Pulsieren um das Feld)?
3. Klick auf eine Ziffer, Mausrad daneben, Rechtsklick zum Runden: Funktioniert das Abstimmen wie erwartet?
4. Passt die Kopfzeile bei deiner Skalierung (1920 px, 130 %) noch, ohne dass etwas abgeschnitten wird?
