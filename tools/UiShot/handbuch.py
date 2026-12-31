# CWKey FT-991A Edition (DA6NEL) — Bilder des Handbuchs aus den Bildschirmfotos von UiShot zuschneiden
# Aufruf: python3 tools/UiShot/handbuch.py shots docs/handbuch/img   (braucht pillow)
# SPDX-License-Identifier: GPL-3.0-or-later
import os, sys
from PIL import Image

SRC, OUT = sys.argv[1], sys.argv[2]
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

# ganze Fenster: Handbuchbild ← Bildschirmfoto
for name, src in {
    "titelbild": "titelbild", "main": "main", "main-settings": "main-settings", "main-contest-f9": "main-contest-f9",
    "contest-log-edit": "contest-log-edit", "export-pruefen": "export-pruefen", "infobar-ok": "infobar-ok",
    "logbuch": "logbuch", "pruefen-ok": "pruefen-ok", "settings-log": "settings-log",
    "settings-radio-keyer": "settings-radio-keyer", "settings-radio-nuraudio": "settings-radio-nuraudio",
    "wwa-einstellungen": "wwa-einstellungen", "wwa-liste": "wwa-5-liste",
    "vollbild": "neu-vollbild", "aufnahme": "neu-aufnahme", "dx-alarm": "neu-dx-fenster", "anzeige-sofort": "neu-anzeige-sofort",
}.items():
    save(name, shot(src))

# Ausschnitte: Handbuchbild ← Bildschirmfoto, Rechteck
for name, (src, box) in {
    "kopf": ("main", (0, 0, 1400, 168)),
    "geraeteleiste": ("main", (384, 122, 1396, 162)),
    "morse-balken": ("main", (0, 208, 1400, 364)),
    "assistent": ("main", (1088, 366, 1400, 696)),
    "schon-gearbeitet": ("gearbeitet", (1088, 366, 1400, 696)),
    "letzte-qsos": ("letzte-qsos-popup", (930, 396, 1262, 664) if os.path.basename(os.path.normpath(SRC)) == "fr" else (962, 396, 1294, 664)),   # Link auf Französisch kürzer
    "eigene-zeilen": ("dekodiert-neuer-text", (0, 316, 1090, 650)),
    "kopf-senden": ("main-senden", (0, 0, 1400, 112)),
    "senden-unten": ("main-senden", (0, 706, 1400, 799)),
    "makro-stift": ("main-makro-stift", (0, 456, 1400, 804)),
    "cq-leiste": ("main-cq", (0, 664, 1400, 766)),
    "cq-antwort": ("main-cq-antwort", (0, 664, 1400, 697)),
    "rufzeichen": ("neu-vollbild", (10, 858, 600, 890)),
    "if-shift": ("filter-shift", (600, 160, 1240, 326)),
    "wwa-leiste": ("wwa-1-neu", (0, 190, 1400, 430)),
    "wwa-gehoert": ("wwa-3-gehoert", (0, 190, 1400, 674)),
    "dx-leiste": ("neu-update", (0, 286, 1400, 334)),
    "update-leiste": ("neu-update", (0, 192, 1400, 239)),
}.items():
    save(name, shot(src, box))

# Display: Zustände und Stile
lcd = lambda mode, style: shot(f"lcd-{mode}-{style}", (5, 0, 339, 114))
save("display-zustand", grid([[lcd("offline", "bernsteinlcd"), lcd("connecting", "bernsteinlcd")],
                              [lcd("rx", "bernsteinlcd"), lcd("tx", "bernsteinlcd")]]))
save("freq-stile", grid([[lcd(m, s) for s in ("bernsteinlcd", "bernsteinvfd", "helllcd")] for m in ("rx", "tx")]))

# S-Meter: Empfang und Senden je Aussehen
meter = lambda look, right: [shot(f"meter-{look}-{m}", (339, 0, right, 114)) for m in ("rx", "tx")]
save("s-meter-looks", grid([meter("zeiger", 609), meter("lcd", 557), meter("flach", 609)]))
