**CWKey FT-991A Edition von DA6NEL** ist eine Weiterentwicklung von CWKey (Original: IZ0JNY mit IC8TEM): ein schlanker CW-Decoder, Skimmer und Keyer – hier mit Anbindung an das **Yaesu FT-991A** über das USB-Kabel und mit **deutscher Oberfläche**. SunSDR (ExpertSDR3, TCI) und FlexRadio (SmartSDR) funktionieren weiterhin wie im Original.

### Vorschau
![Bernstein-LCD und Zeiger-S-Meter](https://github.com/da6nel/cwkey-ft991a/raw/main/docs/vorschau/anzeige-bernstein.png)
![Hauptfenster Full HD](https://github.com/da6nel/cwkey-ft991a/raw/main/docs/vorschau/hauptfenster-fullhd.png)
![Hauptfenster](https://github.com/da6nel/cwkey-ft991a/raw/main/docs/vorschau/hauptfenster.png)

<details><summary>Weitere Bilder: Senden, Contest, Einstellungen, Logbuch, Infoleiste</summary>

![IF SHIFT](https://github.com/da6nel/cwkey-ft991a/raw/main/docs/vorschau/geraeteleiste-if-shift.png)
![S-Meter beim Senden](https://github.com/da6nel/cwkey-ft991a/raw/main/docs/vorschau/s-meter-senden.png)
![Letzte QSOs](https://github.com/da6nel/cwkey-ft991a/raw/main/docs/vorschau/letzte-qsos.png)
![Senden](https://github.com/da6nel/cwkey-ft991a/raw/main/docs/vorschau/hauptfenster-senden.png)
![CQ-Automatik](https://github.com/da6nel/cwkey-ft991a/raw/main/docs/vorschau/hauptfenster-cq.png)
![Makro bearbeiten](https://github.com/da6nel/cwkey-ft991a/raw/main/docs/vorschau/hauptfenster-makro-stift.png)
![Contest](https://github.com/da6nel/cwkey-ft991a/raw/main/docs/vorschau/hauptfenster-contest.png)
![Contest-Logbuch](https://github.com/da6nel/cwkey-ft991a/raw/main/docs/vorschau/contest-logbuch.png)
![Einstellungen Contest](https://github.com/da6nel/cwkey-ft991a/raw/main/docs/vorschau/einstellungen-contest.png)
![Operator](https://github.com/da6nel/cwkey-ft991a/raw/main/docs/vorschau/einstellungen-op.png)
![Einstellungen](https://github.com/da6nel/cwkey-ft991a/raw/main/docs/vorschau/hauptfenster-einstellungen.png)
![Funkgerät](https://github.com/da6nel/cwkey-ft991a/raw/main/docs/vorschau/einstellungen-radio.png)
![Logbuch-Fenster](https://github.com/da6nel/cwkey-ft991a/raw/main/docs/vorschau/logbuch.png)
![Export prüfen](https://github.com/da6nel/cwkey-ft991a/raw/main/docs/vorschau/export-pruefen.png)
![Einstellungen Logbuch](https://github.com/da6nel/cwkey-ft991a/raw/main/docs/vorschau/einstellungen-log.png)
![System: Sichern und übertragen](https://github.com/da6nel/cwkey-ft991a/raw/main/docs/vorschau/einstellungen-system.png)
![Infoleiste](https://github.com/da6nel/cwkey-ft991a/raw/main/docs/vorschau/infoleiste-ok.png)
</details>

### Neu in 0.9.10
- **Frequenzanzeige wählbar** (⚙ › Anzeige): Nacht-Glas (wie bisher), Bernstein-LCD, Bernstein-VFD (glühend) oder Hell-LCD. Es ändern sich nur die Farben, nie die Größe; gilt nach einem Neustart.
- **Abstimmen:** Klick auf eine Ziffer setzt den Abstimmschritt (Strich darunter), das Mausrad neben den Ziffern stimmt in diesem Schritt ab. Rechtsklick auf eine Ziffer rundet ab dieser Stelle (3.541.270 → 3.541.000).
- **S-Meter wählbar** (⚙ › Anzeige): Standard (wie bisher), **Zeiger** – hinterleuchtetes Bernstein-Instrument „SIGNAL LEVEL“ mit rotem Zeiger, beim Senden außen Leistung, innen SWR mit ▲ – oder **LCD** mit 15 Segmenten, Spitzenwert 2 s und beim Senden Balken für PO, SWR und ALC.
- **Contest:** F9 „LOG QSO +“ und F10 „VERWERFEN“ (vorher „Log QSO DEL“) im Stil der Makrotasten, F9 mit grüner LED, sobald ein Rufzeichen im Feld steht. Die normale Taste LOG QSO ist im Contest gesperrt; **Strg + Enter loggt dort wie F9** ins Contest-Logbuch.
- **Eigene Sendung in eigener Zeile:** Was beim Senden über den Mithörton mitdekodiert wird, steht im Fenster „Dekodiert“ in einer eigenen Zeile, in Bernstein mit „›“ davor; die Antwort der Gegenstation beginnt darunter.
- **Nachlesen:** Beim Hochscrollen bleibt das Fenster „Dekodiert“ stehen; „↓ neuer Text“ springt wieder ans Ende.
- **✕ vor der TX-Zeile** leert den Sendeverlauf (Rechtsklick geht weiterhin).
- **Handbücher DE und EN** mit den neuen Abschnitten und Bildern.

### Neu in 0.9.9
- **Korrigiert am 18.12.2026 (abends):** Das Zahnrad für die Einstellungen wurde bei manchen Bildschirmgrößen rechts abgeschnitten. Jetzt haben Logbuch, Deckkraft, Pinnnadel und Zahnrad dieselbe Form mit Leuchtstrich und eine feste Spalte ganz rechts – sie sind bei jeder Fenstergröße zu sehen. Die Info (Autoren, Lizenz, Updates) steht jetzt unter ⚙ › Info. Wer 0.9.9 vorher geladen hat, bitte das Setup einfach noch einmal laden und darüber installieren.
- **Nachtthema:** Bernstein statt Blau als Akzentfarbe, wie die beleuchteten Anzeigen einer Frontplatte. Jede Gruppe trägt ihren Titel graviert auf der Rahmenlinie. Der Wasserfall läuft von Nachtblau über Bernstein bis Weiß, Punkt/Strich unter den Buchstaben in Bernstein.
- **LED-Tasten mit 3D-Wirkung:** Schaltbare Tasten haben oben einen Leuchtstrich, der bei „an“ leuchtet. Die Tasten sind leicht plastisch und geben beim Drücken nach. Ausgeschaltete Tasten haben weiße Schrift; beim Senden werden sie nur abgedunkelt.
- **S-Meter mit Zeiger** in der Kopfzeile (CAT, S1–S9 und +20/+40/+60 dB). Beim Senden zeigt es Leistung, SWR und ALC. Das S-Meter hat Vorrang vor der UTC-Box: Ist es eng, steht die UTC-Uhr ohne Rahmen oben rechts.
- **Weitere Filter in der Geräteleiste** (FT-991A über CAT). Reihenfolge: FILTER · SHIFT · APF · NB · DNR · NOTCH · AGC · ATT · AMP1 · RF · Leistung · TUNE
  - **SHIFT (IF Shift, CAT IS):** Mit dem Mausrad verschiebt man in Schritten von 20 Hz. Ein Klick öffnet einen Regler von −1000 bis +1000 Hz mit der Taste „Mitte (0)“.
  - **APF (Audio-Peak-Filter, CAT CO):** Ein Klick schaltet ihn an oder aus. Das Mausrad verschiebt die Mitte von −250 bis +250 Hz.
  - **AGC:** Jeder Klick schaltet weiter, in der Reihenfolge FAST → MID → SLOW → AUTO → AUS.
  - **NB und DNR** zeigen ihre Stärke an und lassen sie per Mausrad einstellen (NB 0–10, DNR 1–15).
  - **NOTCH:** Ein Klick schaltet das automatische Notch, das Mausrad einen manuellen Notch (10–3200 Hz).
- **Log QSO und Stop** im selben Stil wie die übrigen Tasten und so hoch wie das Eingabefeld. Die LED bei Log QSO leuchtet grün, sobald ein Rufzeichen zum Loggen da ist; bei Stop blinkt sie rot, solange gesendet wird oder die CQ-Automatik läuft.
- **Letzte QSOs als Fenster:** Der Link unten im QSO-Assistenten zeigt die letzten 10 QSOs; der Assistent hat dafür die ganze Höhe.
- **Schmale Fenster:** Die Knöpfe oben rechts rücken enger zusammen, damit alle sichtbar bleiben.
- **Handbücher DE und EN** mit neuen Bildern und den neuen Kapiteln „Nachtthema und LED-Tasten“ und „S-Meter“; Geräteleiste mit allen neuen Filtern.

Decoder, Keyer und CAT-Ablauf beim Senden sind unverändert. Einstellungen und Logbuch bleiben beim Update erhalten.

### Neu in 0.9.8
- **Punkt und Strich unter den Buchstaben:** Unter jedem erkannten Buchstaben im Wasserfall steht sein Morsezeichen als kurze (Punkt) und lange (Strich) Balken, ein Strich dreimal so lang wie ein Punkt. So siehst du im Betrieb, was du hörst. Ein- und ausschalten mit dem Knopf **·–** in der Leiste „Dekodiert“.
- **RF GAIN in der Geräteleiste:** Knopf **„RF 80 % ⌄“** öffnet einen Regler für die Eingangsverstärkung des Empfängers (CAT RG, 0–100 %), Mausrad auf dem Knopf ±5 %. Bei starkem Rauschen etwas zurücknehmen. Drehst du am Gerät, folgt die Anzeige; der Wert wird je Band gemerkt.
- **✕ im Rufzeichenfeld:** leert das Rufzeichen und setzt den QSO-Assistenten zurück (Name, QTH, RST, frühere QSOs). Danach steht die Schreibmarke gleich wieder im Feld.
- **Verbindungsart „Nur Audio“** (⚙ › Funkgerät › Verbindung) für den Betrieb neben N1MM Logger+ oder einem anderen Programm, das CAT und Tastung hält: CWKey öffnet keine COM-Schnittstelle und sendet nie, es dekodiert nur mit. Makros, Texteingabe und Log QSO sind dann ausgeblendet. Wahlweise übernimmt CWKey Frequenz, Mode und „sendet gerade“ aus der N1MM-Rundsendung (N1MM: *Broadcast Data › Radio*, `127.0.0.1:12060`).
- **Club Log entfernt:** Der Upload zu Club Log und die zugehörigen Einstellungen sind nicht mehr enthalten. Gespeicherte Club-Log-Zugangsdaten werden beim ersten Speichern der Einstellungen gelöscht. QRZ.com, HRDLog.net, Log4OM und die ADIF-Datei bleiben wie bisher.

### Neu in 0.9.7
- **Lizenzwächter (⚙ › Operator › Lizenz):** Zeugnisklasse A, E oder N wählen (AFuV Anlage 1, Stand 2024). Im Band-Feld steht dann z. B. „KLASSE E ✓ · max. 100 W PEP“, nicht freigegebene Bänder sind in der Bandauswahl gesperrt. Senden auf einer gesperrten Frequenz geht nicht raus (oder fragt nach, je nach Einstellung); gilt für Makros, Texteingabe, CQ-Automatik und TUNE. Ist die Leistung höher als erlaubt, erscheint „→ 75 W“ zum Anklicken.
- **Geräteleiste in der Kopfzeile** (FT-991A über CAT oder rigctld): „FILTER 3000 ⌄“ (Auswahl 3000 / 1200 / 500 / 300 / 200 Hz, Mausrad schaltet weiter), NB, DNR, NOTCH, ATT, Vorverstärker als ein Knopf (IPO → AMP1 → AMP2), kleiner Leistungsregler (auch mit Mausrad ±5 W) und **⚡ TUNE** (Strg + T) für den eingebauten Tuner, danach „✓ SWR …“. Bei schmalem Fenster rutscht die Leiste in eine eigene Zeile. Ausblenden: ⚙ › Anzeige.
- **Speicher je Band:** Zur Frequenz merkt sich CWKey jetzt auch Filter und Leistung je Band.
- **Logbuch (Buch-Symbol oben rechts oder Strg + L):** alle QSOs mit Suche, Band und Zeitraum; Doppelklick bearbeitet, QSOs nachtragen und löschen. Je QSO der Upload-Status (QRZ / CL / HRD); Änderungen gehen an QRZ.com und Club Log weiter. Ein roter Punkt am Symbol zeigt fehlgeschlagene Uploads.
- **Prüfen und exportieren:** Vor dem Export (normal und Contest) Hinweise zu unsicheren Rufzeichen, fehlenden RST, Doppel-QSOs, falschem Band und Frequenzen außerhalb der Lizenz; Export als ADIF oder CSV.
- **HRDLog.net (⚙ › Logbuch):** jedes QSO sofort hochladen, mit Rufzeichen und Upload-Code.
- **Verbindung prüfen (⚙ › Logbuch):** je ein Knopf für QRZ.com, Club Log und HRDLog. Geprüft wird, was gerade in den Feldern steht, ohne ein QSO hochzuladen.
- **Sichern und übertragen (⚙ › System):** alles in eine Datei (.cwkbak) sichern und auf demselben oder einem anderen PC wiederherstellen; automatische Sicherung beim Beenden (Dokumente › CWKey › Sicherungen, die letzten 10). Zugangsdaten nur, wenn ausdrücklich angehakt.
- **Mehr Platz in der Mitte:** UTC-Feld schmaler, QSO-Assistent kompakter, „Letzte QSOs“ zeigt immer die 4 letzten und verschwindet nicht mehr („alle im Logbuch ›“ öffnet das Logbuch). Außerhalb des CW-Bereichs steht im Band-Feld kurz „⚠ Kein CW · 3.500–3.570“.
- **Einstellungen deutlicher:** Solange die Einstellungen offen sind, ist der Hauptbereich abgedunkelt; Dekodierung und Wasserfall laufen weiter.
- **Bilder** in Vorschau und Handbuch jetzt auf 80 m (Klasse E).

### Neu in 0.9.6
- **Handbuch auch auf Englisch:** `CWKey-FT991A-Manual-EN.pdf` (unten bei den Dateien), mit Bildern der englischen Oberfläche.
- **Makros direkt in der Leiste bearbeiten:** Ein kleiner Stift in jeder Makrotaste (so groß wie das ↻, wächst mit der Makro-Schrift) öffnet ein Fenster direkt über der Taste: Name, Text, Platzhalter zum Anklicken und eine Vorschau, was gesendet würde. Enter speichert, Esc verwirft. Rechtsklick auf die Taste öffnet dasselbe. Es gilt die gerade aktive Ebene; „Alle Makros …“ führt zu ⚙ › Makros.
- **QSO-Assistent übernimmt keine eigenen Angaben mehr:** Beim Senden liest der Decoder über den Mithörton das eigene Signal mit. Was während der eigenen Sendung (und 1,5 s danach) dekodiert wird, steht weiter im Fenster, wird aber nicht mehr für Rapport, Name und QTH ausgewertet. Zusätzlich werden der eigene Name, das eigene QTH, das eigene Rufzeichen und der Locator nie übernommen, auch nicht mit einem falsch dekodierten Zeichen.
- **CQ-Zone, ITU-Zone und Kontinent** stimmen jetzt auch bei Präfixen und Rufzeichen mit Sonderangaben in der cty.dat (z. B. einzelne Zonen in USA, Kanada, Russland). Aus CWK PRO 1.4 von Ivan IZ0JNY.

### Neu in 0.9.5
- **Wiederholungszeichen ↻** im F1-Knopf ist jetzt genau so hoch wie die Großbuchstaben der Makro-Beschriftung (z. B. „CQ“) und hat einen dünneren Strich. Es wächst mit, wenn die Makro-Schrift oder der Zoom geändert wird.

### Neu in 0.9.4
- **Wiederholungsknopf ↻** im F1-Knopf ist jetzt nur noch ein kleines Zeichen ohne Kasten: grau = aus, grün = an.
- **Dekodiert und Letzte QSOs** enden auf gleicher Höhe; der Rollbalken der Letzten QSOs überdeckt die Bandangabe nicht mehr.
- **Eigenes Rufzeichen ausgefiltert:** Beim Senden liest der Decoder das eigene Signal mit. Verlesene Formen des eigenen Rufzeichens (z. B. DA6NED statt DA6NEL) erscheinen nicht mehr als Vorschlag und gelten für die CQ-Automatik nicht als Antwort.

### Neu in 0.9.3
- **CQ-Automatik auf F1** (Wunsch von Rien, PA7RA): ↻ im F1-Knopf oder Umschalt + F1 wiederholt den CQ-Ruf mit einer Hörpause. Eine grüne Leiste zeigt Ruf, Restzeit und einen Stopp-Knopf, ein Balken im F1-Knopf die Pause. Schluss bei Esc, Tippen, anderem Makro, Log QSO, Abstimmen, zu hohem SWR – und wahlweise, sobald jemand antwortet (das Rufzeichen kommt dann ins Feld). Einstellbar unter ⚙ › Makros: Pause, höchstens Rufe, höchstens Minuten. Die Obergrenze gilt immer: Hilfe beim CQ-Rufen, kein unbeaufsichtigter Betrieb.
- **Letzte QSOs zweispaltig** mit kleinerer Schrift: 10 QSOs auf einen Blick, ein Punkt zeigt das Upload-Ergebnis (Einzelheiten beim Überfahren).
- **Unterer Rand** der Dekodiert-Karte und der Letzten QSOs ist wieder sichtbar, auch bei voller Liste.

### Neu in 0.9.2
- **QTH-Feld im QSO-Assistenten** rechts neben dem Namen (Wunsch von Jörg DL4HTK): CWKey übernimmt das QTH aus dem dekodierten Text („QTH DRESDEN“, „QTH IS BERNBURG“) oder von QRZ.com, grün umrandet wie Rapport und Name. Beim Loggen geht es ins **ADIF-Feld QTH** – kein Umweg mehr über den Kommentar und ADIF Master. Auch im Fenster „Log QSO“ lässt es sich prüfen und ändern. Im Contest bleibt die Zeile wie bisher (Rapporte und Austausch).

### Neu in 0.9.1
- **Neuer Decoder-Motor aus CWK 1.4** von Ivan IZ0JNY („CWK Core“):
  - **QRN-Bereinigung vor DeepCW**: breitbandige Störungen (Prasseln, Klicks einer starken Nachbarstation) werden gedämpft, bevor das neuronale Netz liest – beim Dekodieren und im Skimmer.
  - **Rufzeichen-Nachlesen**: unsichere Rufzeichen werden mit den DeepCW-Wahrscheinlichkeiten gegen die Rufzeichen-Datenbank geprüft; Wiederholungen der Station zählen zusammen. Wirkt im Dekodierfenster, bei den Rufzeichen-Chips (das nachgelesene Call steht vorn und ersetzt die verlesene Schreibweise), im QSO-Assistenten, im Wasserfall und im Skimmer.
  - **Skimmer ohne Rauschzeilen** („EEIETIS“, „ESIESIESI“); Signale, die nur DeepCW gelesen hat, erscheinen jetzt auch.
- **Trust-Taste im Skimmer** (links neben „Skimmer an“, ab Werk an): nur sicher gelesene Zeilen. Oben steht, wie viele ausgeblendet sind.
- **Frequenzanzeige im LCD-Stil**: dünne weiße Ziffern in DA6NEL Mono Light, hinter jeder Stelle eine blasse 8 – auch vor der Zahl (bis 999 MHz). Die **UTC-Uhr** im gleichen Stil.
- **Runde Einfassungen** für Frequenz, Band, Messfelder, Uhr und Wasserfall.
- **Senden**: das Frequenzfeld pulsiert ruhig von Schwarz bis etwa 65 % Rot.
- **Schrift DA6NEL Mono** jetzt auch in Statuszeile, Eingabefeldern, Makro-Editor, Contest-Einstellungen und Bandstreifen. Eine unter ⚙ › Anzeige gewählte eigene Schrift bleibt.

### Neu in 0.8.1
- **Deutsches Handbuch** zur FT-991A Edition als PDF (`CWKey-FT991A-Handbuch.pdf`, unten bei den Dateien): alle Weiterentwicklungen mit Bedienung – FT-991A anschließen, Hauptfenster, QSO-Assistent, Senden und SWR-Grenze, Makro-Ebenen, Loggen, Contest mit Cabrillo-Export, Einstellungen und Tastenkürzel.
- **Ebene 3 mit F9 und F10**: **F9 · Log QSO +** loggt ins Contest-Logbuch, zählt die Nummer weiter und leert Rufzeichen, Rapport und Austausch fürs nächste QSO. **F10 · Log QSO DEL** verwirft ein QSO, das nicht zustande kam: nichts wird geloggt, die Nummer bleibt für die nächste Station. Beides auch über die Tasten F9 und F10.
- **Contest-Logbuch bearbeiten**: Stift oder Doppelklick ändert eine Zeile (Nummer, Zeit, Frequenz, Rufzeichen, Rapporte, Austausch), der Papierkorb löscht nach Rückfrage. Neu: **Contest-Zeitraum** (UTC) – QSOs außerhalb erscheinen grau durchgestrichen und lassen sich vor dem Export auf einmal löschen. Vor jeder Änderung wird die Datei als .bak gesichert.
- Der Knopf in der lila Leiste heißt jetzt „Contest-Logbuch“.
- Die Liste „Letzte QSOs“ hat eine feste Höhe mit Bildlauf und ragt nicht mehr in die Contest-Leiste.

### Neu in 0.8.0
- **Drei Makro-Ebenen**: kleine Ziffern 1 · 2 · 3 links neben F1 (oder Strg + 1/2/3). Ebene 1 Standard (wie bisher), Ebene 2 **Ragchew** (Begrüßung, Name/QTH, Station, Wetter, Übergabe, Danke, QSL, Ende), Ebene 3 **Contest**. F1–F8 senden immer die gewählte Ebene. Die alte zweite Ebene (Umschalt + F1–F8) entfällt; eigene Texte daraus stehen unter ⚙ › Makros.
- **Neue Platzhalter**: {GM} (GM/GA/GE nach UTC), {OPNAME} (Name der Gegenstation aus dem QSO-Assistenten, sonst OM), {QTH}, {LOC}, {EXCH} (Contest-Austausch).
- **Contest (Ebene 3)**: lila Leiste mit nächster Nummer, Austausch und QSO-Zahl. Vorgaben für DARC 10m, WAG, XMAS, Ausbildungscontest und CWA (Austausch mit laufender Nummer, DOK oder „NM“, wahlweise Locator, Landeskenner, freier Text), Startnummer frei wählbar, Kurzzahlen (9 → N, 0 → T). Log QSO bzw. Strg + Enter loggt ohne Rückfrage ins **eigene Contest-Logbuch** und zählt die Nummer weiter; der erhaltene Austausch kommt aus dem dekodierten Text. Doppelte werden gemeldet.
- **Contest-Logbuch** mit Rate und Doppelten, **Export als Cabrillo 3.0** (Spalten wie im DARC-Musterlog, zum Hochladen auf dem DARC Contest Hub) oder ADIF. Einstellungen unter ⚙ › Contest.
- **QSO-Assistent**: Knopf „QRZ.com ↗“ und Rechtsklick auf das Rufzeichen öffnen die QRZ-Seite im Browser. Eine Statuszeile zeigt, ob QRZ-Daten geladen wurden oder warum nicht (Nachschlagen aus, Zugangsdaten fehlen, Anmeldung abgelehnt, kein XML-Abo).
- **Senden**: das rote Frequenzfeld pulsiert ruhig.
- Neue Einstellung ⚙ › Operator › „Mein QTH“.

### Neu in 0.7.1
- **Beim Senden nur das Frequenzfeld rot**, Schrift weiß, oben „● ON AIR · VFO A“. Der rote Rahmen um das ganze Fenster und die ON-AIR-Marke oben rechts sind weg.
- **Log QSO und Stop mit Tastenkürzel im Knopf** („Strg ↵“, „Esc“). Die Erklärungen der unteren Leiste (Makros, Log QSO, Stop, Tempo) stehen jetzt oben in der Statuszeile, solange die Maus darauf ist – kein schwebendes Feld verdeckt mehr den Knopf.
- **Hinweise beim Überfahren abschaltbar**: ⚙ › Anzeige › „Hinweise beim Überfahren“.

### Neu in 0.7.0
- **Abstimmen per Mausrad auf der Frequenzanzeige**: Mausrad über einer Ziffer ändert genau diese Stelle (über der Tausenderstelle in 1-kHz-Schritten), die Ziffer unter der Maus ist blau unterstrichen.
- **Bandauswahl als Dropdown** (160 m bis 70 cm): das Gerät geht auf die zuletzt benutzte Frequenz im Band, beim ersten Mal an den Anfang des CW-Bereichs. Darunter ein Balken mit dem CW-Bereich (IARU Region 1) und der aktuellen Lage; außerhalb des CW-Bereichs wird der Hinweis gelb.
- **UTC-Uhr** im Kopfbereich, darunter Ortszeit und eigener Locator.
- **Rufzeichen übernehmen**: unter dem dekodierten Text stehen die zuletzt erkannten Rufzeichen als Knöpfe (grün = in der SCP-Datenbank, „?“ = vorgeschlagene Korrektur); ein Klick setzt das Rufzeichen.
- **QSO-Assistent** rechts neben dem Text: Land, Entfernung und Richtung vom eigenen Locator, „Neu auf 40 m“ und „Schon gearbeitet“ aus der ADIF-Datei. Mit QRZ-XML-Zugang (⚙ › Logbuch) zusätzlich Name, QTH und Locator. Rapport und Name der Gegenstation werden aus dem Text übernommen (grün umrandet) und gehen ins Log.
- **Letzte QSOs** unter dem Assistenten, mit dem Ergebnis der Uploads (QRZ, Club Log, Log4OM).
- **ON AIR beim Senden**: roter Rahmen um das Fenster, rote Marke oben und statt der Bandauswahl Leistung, SWR und ALC (FT-991A über CAT, SunSDR über TCI). Liegt das SWR über der Grenze (⚙ › Operator, Standard 2,0), bricht CWKey das Senden ab.
- **Sendefortschritt**: der ausgehende Text mit Gesendetem in Orange, dem aktuellen Zeichen unterstrichen, Fortschrittsbalken und Morsezeichen; die gedrückte F-Taste ist orange umrandet.
- **Start immer im Dekodieren**, auch wenn zuletzt der Skimmer offen war (er läuft im Hintergrund weiter).
- Neue Einstellungen: ⚙ › Operator › SWR-Grenze, QSO-Assistent, Mein Locator; ⚙ › Logbuch › Rufzeichen nachschlagen (XML), QRZ-Benutzername und -Passwort.
- In schmalen Fenstern treten Band, Uhr und Assistent zurück, damit Frequenz und Knöpfe Platz haben.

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
