# CWKey FT-991A Edition (DA6NEL) — Erklärbilder bauen: Aufnahmen von UiShot + Nummern + Texte → PNG und PDF
# Aufruf: dotnet run -c Release --project tools/UiShot -- erklaer shots
#         python3 tools/manual/erklaerbilder.py shots      (braucht playwright mit Chromium, pypdf und pillow)
# SPDX-License-Identifier: GPL-3.0-or-later
import asyncio, html, os, re, sys, tempfile
from PIL import Image
from playwright.async_api import async_playwright
from pypdf import PdfReader, PdfWriter, Transformation

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SHOTS = os.path.abspath(sys.argv[1])
OUT = os.path.join(ROOT, "docs", "erklaerbilder")
VERSION = re.search(r"<Version>(.*?)</Version>", open(os.path.join(ROOT, "Directory.Build.props"), encoding="utf-8").read())[1]
VERSION = ".".join(VERSION.split(".")[:3])
WIDTH = 2000   # Breite des Bildes auf der Seite

class Shot:
    """Aufnahme mit der Lage ihrer Bedienelemente (aus UiShot)."""
    def __init__(self, n):
        self.path = os.path.join(SHOTS, f"erklaer-{n}.png")
        self.size = Image.open(self.path).size
        self.k = WIDTH / self.size[0]
        self.items = []
        for line in open(os.path.join(SHOTS, f"erklaer-{n}.tsv"), encoding="utf-8"):
            t, text, *box = line.rstrip("\n").split("\t")
            self.items.append((t, text, [float(v) for v in box]))

    def at(self, spec):
        """'Typ|Textanfang|Nr|Ecke' oder feste Punkte 'x,y' in Bildpunkten der Aufnahme → Lage auf der Seite."""
        if "|" not in spec:
            x, y = map(float, spec.split(","))
            return x * self.k, y * self.k
        t, text, nr, corner = spec.split("|")
        hits = [b for a, s, b in self.items if a == t and s.startswith(text)]
        if len(hits) <= int(nr or 0):
            raise SystemExit(f"{os.path.basename(self.path)}: nicht gefunden: {spec}")
        x0, y0, x1, y1 = hits[int(nr or 0)]
        x = {"l": x0, "r": x1, "m": (x0 + x1) / 2}[corner[1]]
        y = {"t": y0, "b": y1, "m": (y0 + y1) / 2}[corner[0]]
        # neben einem Text steht die Nummer daneben, nicht darauf
        gap = 22 if t in ("TextBlock", "AccessText") else 0
        return (x + (gap if corner[1] == "r" else -gap if corner[1] == "l" else 0)) * self.k, y * self.k

M1 = [
 ("Kopfzeile: Anzeigen", 0, [
  ("24,22", "Frequenz (VFO A)", "Frequenz aus dem Gerät, oben RX/TX, Betriebsart, SPLIT und Band. Mausrad über einer Ziffer stimmt ab, Klick setzt den Abstimmschritt, Rechtsklick rundet."),
  ("690,22", "S-Meter", "Signalstärke beim Empfang. Beim Senden: Leistung, SWR und ALC."),
  ("ComboBox|||tl", "Bandauswahl", "Wechselt das Band (160 m bis 70 cm) auf die dort zuletzt benutzte Frequenz."),
  ("1526,120", "Bandbalken", "Bernstein = CW-Bereich, weißer Strich = eigene Frequenz."),
  ("TextBlock|KLASSE||ml", "Lizenzwächter", "Zeigt, ob die eigene Klasse hier senden darf und mit wie viel Watt. Rot = nicht erlaubt."),
  ("1698,54", "MODE", "Betriebsart des Geräts."),
  ("1922,54", "TEMPO", "Gemessenes Tempo der Gegenstation in WPM."),
  ("2098,54", "S/N", "Abstand zwischen Signal und Rauschen in dB."),
  ("1698,146", "XIT", "Sendefrequenz um bis zu ±50 Hz versetzen, z. B. im Pileup. Klick = an/aus, Mausrad = Wert, Rechtsklick = Vorzeichen."),
  ("1922,204", "STRICH/PUNKT", "Gemessenes Gebeverhältnis. 3,0 ist ideal."),
  ("2098,146", "LINK", "Verbindung zum Funkgerät. Grün = verbunden."),
  ("2524,34", "Statuszeile", "Gerät, Schnittstelle, Meldungen und Hilfetexte zu den Tasten."),
  ("TextBlock|Lokal||mr", "Uhr", "UTC-Zeit fürs Log, daneben Ortszeit und eigener Locator."),
 ]),
 ("Kopfzeile: Tasten oben rechts", 0, [
  ("Button|FT-991A Edition||bl", "Edition", "Öffnet die Info zu Programm, Autoren und Lizenz."),
  ("Button|TRENNEN||tl", "Trennen / Verbinden", "Beendet die Verbindung zum Funkgerät oder stellt sie her."),
  ("ToggleButton|DEKODIEREN||tl", "Dekodieren", "Hauptansicht: eine Station mitlesen."),
  ("ToggleButton|SKIMMER||tl", "Skimmer", "Liste aller CW-Signale im Empfangsbereich."),
  ("2756,158", "Logbuch", "QSOs ansehen, suchen, bearbeiten und exportieren (Strg + L)."),
  ("2828,158", "Deckkraft", "Macht das Fenster durchscheinend (Klick oder Mausrad)."),
  ("2900,158", "Immer im Vordergrund", "Hält CWKey über allen anderen Fenstern."),
  ("2972,158", "Vollbild", "Blendet Titelzeile und Windows-Leiste aus und wieder ein (F11)."),
  ("3044,158", "Einstellungen", "Funkgerät, Operator, Makros, Logbuch, Anzeige, Sprache und mehr."),
 ]),
 ("Geräteleiste (steuert das FT-991A)", 0, [
  ("Button|FILTER||tl", "FILTER", "Filterbreite wählen: 3000 / 1200 / 500 / 300 / 200 Hz."),
  ("Button|SHIFT||tl", "SHIFT", "IF SHIFT: schiebt eine Nachbarstation an den Filterrand (±1000 Hz)."),
  ("Button|APF||tl", "APF", "Schmaler Spitzenfilter auf dem CW-Ton, gut für schwache Signale. Mausrad verschiebt die Mitte."),
  ("Button|NB||tl", "NB", "Störaustaster gegen kurze Impulse. Mausrad = Stärke 0–10."),
  ("Button|DNR||tl", "DNR", "Digitale Rauschminderung. Mausrad = Stufe 1–15."),
  ("Button|NOTCH||tl", "NOTCH", "Klick: automatisch gegen Dauerträger. Mausrad: Notch von Hand."),
  ("Button|AGC||tl", "AGC", "Regelzeit: FAST, MID, SLOW, AUTO, AUS. Für CW meist FAST."),
  ("Button|ATT||tl", "ATT", "Abschwächer 12 dB bei sehr starken Signalen."),
  ("Button|AMP1||tl", "IPO / AMP1 / AMP2", "Vorverstärker. IPO = ohne."),
  ("Button|RF||tl", "RF", "Eingangsverstärkung des Empfängers (RF GAIN), 0–100 %."),
  ("2740,254", "Leistung", "Sendeleistung einstellen (ziehen oder Mausrad)."),
  ("Button|⚡||tl", "TUNE", "Startet den eingebauten Antennentuner (Strg + T)."),
 ]),
 ("Leisten und Wasserfall", 1, [
  ("30,352", "Aktionsleiste", "Meldet Sonderstationen einer Aktion, z. B. WWA 01/2027. Klick auf eine Meldung stellt die Frequenz ein."),
  ("Button|LISTE|0|tl", "Liste", "Stationen, Punkte und Einstellungen der Aktion."),
  ("30,434", "DX-Alarm", "Eine Station der eigenen Wunschliste ist in CW gemeldet und fehlt auf diesem Band im Log. Klick stellt Frequenz und Rufzeichen ein."),
  ("Button|LISTE|1|tl", "Liste", "Meldungen und Wunschliste bearbeiten."),
  ("Button|✕|0|tr", "Ausblenden", "Zeigt diese Station auf diesem Band bis zum nächsten Start nicht mehr."),
  ("TextBlock|WASSERFALL||mr", "Wasserfall", "Zeigt die Signale im Zeitverlauf. Klick auf eine Spur stimmt darauf ab, Mausrad ändert das Tempo."),
  ("24,730", "Buchstaben und Morsezeichen", "Dekodierte Zeichen unter ihrer Spur, darunter Punkt und Strich. Grau = noch unsicher."),
  ("1250,815", "Pegelbalken", "Aktueller Pegel des CW-Signals im Decoder. Den Rand darüber ziehen ändert die Höhe des Wasserfalls."),
 ]),
 ("Dekodierter Text", 1, [
  ("TextBlock|☀||ml", "Weiß-Regler", "Wie hell starke Signale im Wasserfall werden."),
  ("ToggleButton|·–||tl", "Punkt/Strich", "Morsezeichen unter den Buchstaben an/aus."),
  ("ToggleButton|CLUSTER||tl", "Cluster", "DX-Cluster-Rufzeichen hellblau im Wasserfall an/aus."),
  ("Button|DX|0|tl", "DX", "Öffnet Wunschliste und Meldungen des DX-Alarms. Leuchtet, wenn die Liste aktiv ist."),
  ("ToggleButton|AFC||tl", "AFC", "Das Gerät folgt dem Signal und hält es auf dem Pitch. Pausiert bei Split, XIT und Senden."),
  ("Button|● REC||tl", "Rec", "Speichert die letzte Minute Ton als WAV-Datei."),
  ("Button|ÖFFNEN||tl", "Öffnen", "Liest eine Aufnahme (WAV oder MP3) und dekodiert sie, auch ohne Funkgerät."),
  ("Button|✕ LEEREN||tl", "Leeren", "Löscht den dekodierten Text (Strg + Entf)."),
  ("40,1118", "Textfenster", "Mitgeschriebener Text. Orange = Rufzeichen aus der Datenbank, grau = noch unsicher. Doppelklick auf ein Rufzeichen übernimmt es."),
  ("Button|DL1ABC||tl", "Erkannte Rufzeichen", "Klick übernimmt das Rufzeichen. Grün = neu, grau = nicht in der Datenbank, „?“ = Korrekturvorschlag. Orange umrandet = steht im Rufzeichenfeld."),
  ("Button|OE5CSP||tl", "Rot mit ⚠", "Auf diesem Band schon gearbeitet."),
  ("Button|PA7RA||tl", "Gelb mit ✓", "Auf einem anderen Band gearbeitet."),
 ]),
 ("QSO-Assistent", 2, [
  ("TextBlock|DL1ABC||ml", "Gegenstation", "Rufzeichen, mit dem gerade gearbeitet wird."),
  ("Button|QRZ.COM||tl", "QRZ.com", "Öffnet die Seite der Station im Browser."),
  ("2970,892", "Land", "Kürzel für Land und Kontinent."),
  ("TextBlock|Neu auf||ml", "Schon gearbeitet?", "Neu auf diesem Band, erstes QSO oder schon gearbeitet (dann roter Balken mit dem letzten QSO darunter)."),
  ("TextBox|599||tr", "RST gesendet", "Rapport, den man selbst gibt. Ein Vorschlag wie „579?“ gilt erst mit einem Klick."),
  ("TextBox|579||tr", "RST erhalten", "Rapport der Gegenstation. Grün umrandet = aus dem Text übernommen."),
  ("TextBlock|gehört 2||ml", "Herkunft", "„gehört 2×“, „aus Log“ oder „QRZ.com“. Gestrichelter Rand = erst einmal gehört."),
  ("TextBox|PETER||tr", "Name", "Wie die Gegenstation heißt, fürs Log."),
  ("TextBox|DRESDEN||tr", "QTH", "Standort der Gegenstation fürs Log."),
  ("2800,1244", "Locator", "Aus Text, Log oder QRZ.com, geht mit ins Log."),
  ("TextBlock|≈||mr", "Entfernung · Richtung", "Vom eigenen Locator. „≈“ = bis zur Landesmitte."),
  ("2516,1524", "Letzte QSOs", "Öffnet die Liste der letzten 10 QSOs."),
 ]),
 ("Makros (Ebene 1, Texte ab Werk)", 2, [
  ("18,1682", "Ebene 1 / 2 / 3", "Schaltet F1–F8 um: Standard, Ragchew, Contest (Strg + 1/2/3)."),
  ("Button|F1||tl", "F1 CQ", "Ruft CQ mit eigenem Rufzeichen."),
  ("Button|F2||tl", "F2 Rufzeichen", "Sendet das eigene Rufzeichen."),
  ("Button|F3||tl", "F3 599", "Sendet „599 TU“."),
  ("Button|F4||tl", "F4 73", "Verabschiedung: „TU 73 SK“."),
  ("Button|F5||tl", "F5 Antwort", "Ruft die Gegenstation mit beiden Rufzeichen."),
  ("Button|F6||tl", "F6 Rapport", "Dank, Rapport und eigener Name."),
  ("Button|F7||tl", "F7 AGN?", "Bittet um Wiederholung."),
  ("Button|F8||tl", "F8 QRZ?", "Fragt, wer ruft."),
  ("412,1636", "CQ-Automatik", "Wiederholt den CQ-Ruf, bis jemand antwortet (Umschalt + F1)."),
  ("796,1636", "Stift", "Name und Text des Makros bearbeiten. Es wird nichts gesendet."),
 ]),
 ("Senden und Loggen", 2, [
  ("30,1734", "Texteingabe", "Eigenen Text tippen, Enter sendet ihn."),
  ("TextBox|DL1ABC||tl", "Rufzeichenfeld", "Eingabe der Gegenstation, füllt den QSO-Assistenten."),
  ("2470,1732", "Feld leeren", "Leert Rufzeichen und QSO-Assistent."),
  ("2540,1732", "WPM", "Eigenes Sendetempo (Mausrad oder Pfeiltasten). Folgt dem Tempo am FT-991A."),
  ("Button|LOG QSO||tl", "LOG QSO", "Speichert das QSO im Logbuch (Strg + Enter). Leuchtet grün, sobald ein Rufzeichen im Feld steht, und heller nach 73, wenn das QSO noch fehlt."),
  ("Button|STOP||tl", "STOP", "Bricht das Senden sofort ab (Esc)."),
 ]),
]
M2 = [
 ("Einschalten und einstellen", 0, [
  ("ToggleButton|SKIMMER ●||tl", "Skimmer", "Öffnet diese Ansicht. Der Punkt ● zeigt, dass der Skimmer läuft, auch im Hintergrund beim Dekodieren."),
  ("Button|FILTER||tl", "FILTER", "Für den Skimmer auf 3000 Hz stellen. Er sieht nur, was durch das Filter kommt."),
  ("460,434", "Infozeile", "Gezeigte Stationen, verarbeitete Bandbreite und gefundene Signale."),
  ("ToggleButton|TRUST||tl", "Trust", "Zeigt nur sicher gelesene Zeilen. Ausschalten, um auch Unsicheres zu sehen."),
  ("ToggleButton|SKIMMER AN||tl", "Skimmer an", "Schaltet den Skimmer ganz ein oder aus."),
 ]),
 ("Spektrum", 0, [
  ("36,500", "Spektrum", "Signale im Empfangsbereich. Klick stellt die Frequenz ein, Rechtsklick wählt die Sendefrequenz im Split, Mausrad zoomt. Cluster-Rufzeichen erscheinen hellblau."),
  ("300,560", "Frequenzskala", "Frequenz in kHz."),
  ("1532,480", "Eigene Frequenz", "Grüne Linie „A“ = VFO A."),
  ("ARROW", "599-Pfeil", "Hier wurde zuletzt ein 599 gelesen. Rot = der letzte, Orange = der davor."),
 ]),
 ("Stationsliste", 1, [
  ("30,ROWS", "Pfeilspalte", "Dieselben 599-Pfeile wie im Spektrum."),
  ("108,ROWS", "Frequenz", "Frequenz der Station in kHz."),
  ("240,ROWS", "Rufzeichen", "Erkanntes Rufzeichen: grün = neu, gelb = auf einem anderen Band gearbeitet, rot = auf diesem Band schon gearbeitet."),
  ("366,ROWS", "Tempo", "Tempo der Station in WPM."),
  ("500,ROWS", "Text", "Zuletzt mitgelesener Text."),
  ("1300,ROW2", "Zeile anklicken", "Doppelklick stellt das Gerät auf die Station und wechselt zu „Dekodieren“. Der bisher gelesene Text kommt mit."),
 ]),
]
M3 = [
 ("Contest-Leiste", 0, [
  ("18,1698", "Ebene 3", "Schaltet den Contest-Betrieb ein (Strg + 3). Ebene 1 oder 2 beendet ihn."),
  ("26,1512", "Contest", "Der gewählte Contest. Auswahl unter ⚙ › Contest."),
  ("TextBox|42||tl", "Nächste Nr.", "Laufende Nummer für das nächste QSO. Zählt selbst weiter, lässt sich auch von Hand ändern."),
  ("880,1518", "Austausch", "Das wird gesendet, hier Rapport, Nummer 42 (T42) und DOK S55."),
  ("1140,1518", "Log", "Zahl der Contest-QSOs und QSOs pro Stunde."),
  ("Button|CONTEST-LOGBUCH||tl", "Contest-Logbuch", "QSOs ansehen, bearbeiten und als Cabrillo oder ADIF exportieren."),
 ]),
 ("Rufzeichen und QSO-Assistent", 0, [
  ("Button|DL1ABC||tl", "Erkannte Rufzeichen", "Klick übernimmt das Rufzeichen."),
  ("Button|OK2PVF||tr", "DUPE", "Rot: Die Station steht schon im Contest-Log."),
  ("TextBox|DL1ABC||tl", "Rufzeichenfeld", "Rufzeichen der Gegenstation, getippt oder übernommen."),
  ("TextBlock|Neu auf||ml", "Schon gearbeitet?", "Zeigt, ob die Station neu ist. Steht sie schon im Contest-Log, erscheint rot „DOPPELT“."),
  ("TextBox|599|0|tr", "RST gesendet", "Rapport, den man selbst gibt."),
  ("TextBox|599|1|tr", "RST erhalten", "Rapport der Gegenstation."),
  ("TextBox|088||tr", "Erhalten", "Austausch der Gegenstation (Nummer, DOK). CWKey liest ihn aus dem Text. Vor dem Loggen prüfen."),
 ]),
 ("Contest-Makros (Texte ab Werk)", 1, [
  ("Button|F1 ||tl", "F1 CQ TEST", "Ruft CQ im Contest."),
  ("Button|F2||tl", "F2 Rufzeichen", "Sendet das eigene Rufzeichen."),
  ("Button|F3||tl", "F3 Austausch", "Sendet Rufzeichen der Gegenstation, 5NN und Austausch."),
  ("Button|F4||tl", "F4 TU", "Bedankt sich und sendet das eigene Rufzeichen."),
  ("Button|F5||tl", "F5 CALL", "Sendet das Rufzeichen der Gegenstation."),
  ("Button|F6||tl", "F6 NR?", "Fragt nach der Nummer."),
  ("Button|F7||tl", "F7 ?", "Bittet um Wiederholung."),
  ("Button|F8||tl", "F8 Austausch 2×", "Sendet den Austausch zweimal."),
 ]),
 ("Loggen", 1, [
  ("Button|F9||tl", "F9 LOG QSO +", "Speichert das QSO im Contest-Log, zählt die Nummer weiter und leert die Felder (auch Strg + Enter)."),
  ("Button|F10||tl", "F10 VERWERFEN", "QSO kam nicht zustande: nichts loggen, Felder leeren, Nummer behalten."),
  ("Button|LOG QSO||tl", "LOG QSO", "Im Contest ausgegraut. Hier gilt F9."),
 ]),
]
OTHER = "Alle Elemente ohne Nummer erklärt das Bild „Die Oberfläche im Überblick“."
PAGES = [
 ("Erklaerbild-1-Hauptfenster", "Die Oberfläche im Überblick", "Beispiel: Empfang auf 80 m im Fenster „Dekodieren“. Leuchtet der Strich oben auf einer Taste, ist die Funktion eingeschaltet.", "", M1, 3),
 ("Erklaerbild-2-Skimmer", "Der Skimmer", "Beispiel: Empfang auf 80 m im Fenster „Skimmer“. " + OTHER, "", M2, 2),
 ("Erklaerbild-3-Contest", "Contest", "Beispiel: DARC 10m-Contest in Makro-Ebene 3. " + OTHER, "<strong>Ablauf eines QSOs:</strong> F1 CQ TEST rufen, Rufzeichen übernehmen, F3 Austausch senden, „Erhalten“ prüfen, F4 TU senden, mit F9 loggen.", M3, 2),
]
CSS = """
*{box-sizing:border-box} body{margin:0;width:2120px;padding:46px 60px 50px;background:#fff;color:#1b1f24;font:21.5px/1.24 Inter,"Segoe UI","DejaVu Sans",sans-serif}
h1{font-size:46px;letter-spacing:-.02em;margin:0 0 12px} .sub{color:#57606a;margin-bottom:28px}
.shot{position:relative;width:2000px;border-radius:8px;overflow:visible} .shot img{width:2000px;display:block;border-radius:8px}
.n{display:inline-flex;align-items:center;justify-content:center;width:27px;height:27px;border-radius:50%;background:#1f5fe0;color:#fff;font-weight:700;font-size:15px}
.shot .n{position:absolute;transform:translate(-50%,-50%);border:1.6px solid #fff;width:25px;height:25px;font-size:14px}
.flow{background:#eaf1fd;border-radius:8px;padding:16px 20px;margin-top:22px}
.cols{display:flex;gap:40px;margin-top:20px} .cols>div{flex:1}
h2{font-size:25px;margin:16px 0 10px;padding-bottom:8px;border-bottom:2px solid #1b1f24}
.i{position:relative;padding-left:38px;margin-bottom:8px} .i .n{position:absolute;left:0;top:0}
"""

def page(n):
    name, title, sub, flow, groups, cols = PAGES[n - 1]
    s = Shot(n)
    rows = sorted({b[1] for t, x, b in s.items if t == "TextBlock" and b[0] == 400}) if n == 2 else []
    marks, col, k = "", [""] * cols, 0
    for head, c, items in groups:
        col[c] += f"<h2>{html.escape(head)}</h2>"
        for spec, label, text in items:
            k += 1
            if n == 2:
                if spec == "ARROW":
                    # roter Pfeil im Spektrum
                    im = Image.open(s.path).convert("RGB")
                    red = [x for x in range(20, s.size[0] - 20) if (lambda p: p[0] > 200 and p[1] < 90 and p[2] < 90)(im.getpixel((x, 470)))]
                    if not red: raise SystemExit("erklaer-2: kein 599-Pfeil im Bild")
                    spec = f"{max(red) + 24},500"
                spec = spec.replace("ROWS", str(rows[-1] + 62)).replace("ROW2", str(rows[1] + 15))
            x, y = s.at(spec)
            marks += f'<span class="n" style="left:{x:.1f}px;top:{y:.1f}px">{k}</span>'
            sep = "" if label.endswith("?") else ":"
            col[c] += f'<div class="i"><span class="n">{k}</span><strong>{html.escape(label)}{sep}</strong> {html.escape(text)}</div>'
    flow = f'<div class="flow">{flow}</div>' if flow else ""
    return name, f"""<!DOCTYPE html><html lang="de"><meta charset="utf-8"><title>{title}</title><style>{CSS}</style><body>
<h1>CWKey FT-991A Edition: {title}</h1><div class="sub">Version {VERSION}. {sub}</div>
<div class="shot"><img src="file://{s.path}">{marks}</div>{flow}<div class="cols">{''.join(f'<div>{c}</div>' for c in col)}</div></body></html>"""

async def main():
    exe = "/usr/bin/google-chrome" if os.path.exists("/usr/bin/google-chrome") else None
    async with async_playwright() as p:
        b = await (p.chromium.launch(executable_path=exe) if exe else p.chromium.launch())
        w = PdfWriter()
        with tempfile.TemporaryDirectory() as t:
            for n in (1, 2, 3):
                name, doc = page(n)
                src = os.path.join(t, f"{n}.html")
                open(src, "w", encoding="utf-8").write(doc)
                pg = await b.new_page(viewport={"width": 2120, "height": 1200}, device_scale_factor=2)
                await pg.goto("file://" + src)
                await pg.wait_for_load_state("networkidle")
                h = await pg.evaluate("Math.ceil(document.body.getBoundingClientRect().height)")
                await pg.screenshot(path=os.path.join(OUT, f"CWKey-FT991A-{name}.png"), full_page=True)
                pdf = os.path.join(t, f"{n}.pdf")
                await pg.pdf(path=pdf, width="2120px", height=f"{h + 2}px", print_background=True, margin=dict.fromkeys(("top", "bottom", "left", "right"), "0"))
                # auf A4 verkleinern, damit es sich gut drucken lässt
                src_page, a4 = PdfReader(pdf).pages[0], w.add_blank_page(595.28, 841.89)
                pw, ph = float(src_page.mediabox.width), float(src_page.mediabox.height)
                f = min(595.28 / pw, 841.89 / ph)
                a4.merge_transformed_page(src_page, Transformation().scale(f).translate((595.28 - pw * f) / 2, 841.89 - ph * f))
                await pg.close()
                print(name, 2120, h)
            w.write(os.path.join(OUT, "CWKey-FT991A-Erklaerbilder.pdf"))
        await b.close()
    print(len(w.pages), "Seiten")

asyncio.run(main())
