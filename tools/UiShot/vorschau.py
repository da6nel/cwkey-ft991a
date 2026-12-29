# CWKey FT-991A Edition (DA6NEL) — Vorschaubilder der README aus den Bildschirmfotos von UiShot zuschneiden
# Aufruf: python3 tools/UiShot/vorschau.py shots docs/vorschau   (braucht pillow)
# SPDX-License-Identifier: GPL-3.0-or-later
import os, sys
from PIL import Image, ImageDraw, ImageFont

SRC, OUT = sys.argv[1], sys.argv[2]
FONT = os.path.join(os.path.dirname(__file__), "..", "..", "src", "HfSunSdr.App", "Assets", "Fonts", "DA6NELMono-Bold.ttf")
os.makedirs(OUT, exist_ok=True)

def shot(name, box=None):
    im = Image.open(os.path.join(SRC, name + ".png")).convert("RGB")
    return im.crop(box) if box else im

def save(name, im):
    im.save(os.path.join(OUT, name + ".png"), optimize=True)
    print(name, im.size)

BG = shot("lcd-rx-nachtglas").getpixel((3, 3))

def grid(rows, gap=10):
    w = max(sum(i.width for i in r) + gap * (len(r) - 1) for r in rows)
    h = sum(r[0].height for r in rows) + gap * (len(rows) - 1)
    out, y = Image.new("RGB", (w, h), BG), 0
    for r in rows:
        x = 0
        for i in r:
            out.paste(i, (x, y))
            x += i.width + gap
        y += r[0].height + gap
    return out

# ganze Fenster: Vorschaubild ← Bildschirmfoto
for name, src in {
    "hauptfenster": "titelbild", "hauptfenster-fullhd": "v097-1920", "vollbild": "neu-vollbild",
    "contest": "contest-eigene-zeilen", "cq-automatik": "main-cq", "senden": "freq-bernsteinlcd-tx",
    "logbuch": "logbuch", "wwa-liste": "wwa-5-liste", "wwa-einstellungen": "wwa-einstellungen",
    "dx-alarm": "neu-dx-fenster", "aufnahme": "neu-aufnahme",
    "einrichtung-pruefen": "pruefen-ok", "einstellungen-funkgeraet": "settings-radio-keyer",
}.items():
    save(name, shot(src))

# Ausschnitte
save("geraeteleiste", shot("filter-shift", (0, 0, 1920, 420)))
save("wwa-alarm", shot("wwa-1-neu", (0, 0, 1400, 400)))
save("wwa-gehoert", shot("wwa-3-gehoert", (0, 190, 1400, 674)))
save("eigene-zeilen", shot("dekodiert-neuer-text", (0, 316, 1090, 612)))
save("schon-gearbeitet", shot("gearbeitet", (1088, 366, 1400, 696)))

# Display: Zustände und Stile
lcd = lambda mode, style: shot(f"lcd-{mode}-{style}", (5, 0, 339, 114))
save("display-zustand", grid([[lcd("offline", "bernsteinlcd"), lcd("connecting", "bernsteinlcd")],
                              [lcd("rx", "bernsteinlcd"), lcd("tx", "bernsteinlcd")]]))
styles = ["nachtglas", "bernsteinlcd", "bernsteinvfd", "helllcd"]
save("frequenzanzeige", grid([[lcd(m, s) for s in styles] for m in ("rx", "tx")]))

# S-Meter: Empfang und Senden je Aussehen
meter = lambda look, right: [shot(f"meter-{look}-{m}", (339, 0, right, 114)) for m in ("rx", "tx")]
save("s-meter", grid([meter("zeiger", 609), meter("lcd", 557), meter("flach", 609)]))

# Zeiger und Flachinstrument neben der Frequenzanzeige, doppelte Auflösung
font = ImageFont.truetype(FONT, 26)
out = Image.new("RGB", (2500, 320), BG)
for x, src, title in ((10, "titelbild", "ZEIGER"), (1260, "titelbild-flach", "FLACHINSTRUMENT")):
    out.paste(shot(src, (0, 0, 1214, 236)), (x, 66))
    ImageDraw.Draw(out).text((x + 10, 18), title, font=font, fill="#ff9d3c")
save("flachinstrument", out)
