# CWKey FT-991A Edition (DA6NEL) — Handbücher bauen: Titelseite (randlos) + Inhalt → PDF
# Aufruf: python3 tools/manual/build_handbook.py   (braucht playwright mit Chromium und pypdf)
# SPDX-License-Identifier: GPL-3.0-or-later
import asyncio, os, sys, tempfile
from playwright.async_api import async_playwright
from pypdf import PdfWriter

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
JOBS = [
    ("docs/handbuch/titel.html", "docs/handbuch/handbuch.html", "docs/CWKey-FT991A-Handbuch.pdf", "Handbuch 0.9.11 · Seite"),
    ("docs/einrichtung/titel.html", "docs/einrichtung/einrichtung.html", "docs/CWKey-FT991A-Einrichtung.pdf", "Einrichtungsanleitung · Seite"),
    ("docs/handbuch-fr/titel.html", "docs/handbuch-fr/handbuch.html", "docs/CWKey-FT991A-Manuel-FR.pdf", "Manuel 0.9.11 (français) · page"),
    ("docs/einrichtung-fr/titel.html", "docs/einrichtung-fr/einrichtung.html", "docs/CWKey-FT991A-Guide-Installation-FR.pdf", "Guide d’installation (français) · page"),
]

async def render(b, src, out, footer):
    pg = await b.new_page()
    await pg.goto("file://" + os.path.join(ROOT, src))
    await pg.wait_for_load_state("networkidle")
    if footer is None:
        await pg.pdf(path=out, format="A4", print_background=True, prefer_css_page_size=True,
                     margin={"top": "0", "bottom": "0", "left": "0", "right": "0"})
    else:
        await pg.pdf(path=out, format="A4", print_background=True, prefer_css_page_size=True, display_header_footer=True,
                     header_template="<span></span>",
                     footer_template=f'<div style="font-size:8px;width:100%;text-align:center;color:#888;font-family:sans-serif">CWKey FT-991A Edition · {footer} <span class="pageNumber"></span></div>',
                     margin={"top": "16mm", "bottom": "18mm", "left": "16mm", "right": "16mm"})
    await pg.close()

async def main():
    exe = "/usr/bin/google-chrome" if os.path.exists("/usr/bin/google-chrome") else None
    async with async_playwright() as p:
        b = await p.chromium.launch(executable_path=exe) if exe else await p.chromium.launch()
        with tempfile.TemporaryDirectory() as t:
            for cover, body, out, footer in JOBS:
                c, i = os.path.join(t, "c.pdf"), os.path.join(t, "i.pdf")
                await render(b, cover, c, None)
                await render(b, body, i, footer)
                w = PdfWriter()
                w.append(c); w.append(i)
                w.write(os.path.join(ROOT, out))
                print(out, len(w.pages), "Seiten")
        await b.close()

asyncio.run(main())
