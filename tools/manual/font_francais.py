#!/usr/bin/env python3
"""Ergänzt DA6NEL Mono um die französischen Zeichen (Akzente, œ, æ, « », geschütztes Leerzeichen).
Aufruf im Hauptordner des Projekts: python3 tools/manual/font_francais.py   (braucht fonttools und shapely)
Schon vorhandene Zeichen bleiben unverändert; ein zweiter Lauf ersetzt nur die hier erzeugten."""
import math
from fontTools.ttLib import TTFont
from fontTools.pens.ttGlyphPen import TTGlyphPen
from shapely.geometry import LineString, Polygon, box
from shapely.geometry.polygon import orient
from shapely.ops import unary_union

DIR = "src/HfSunSdr.App/Assets/Fonts/DA6NELMono-%s.ttf"
W = 560
# Strichstärke der Schrift, Stärke der Akzente
STYLES = {"Light": (76, 64), "Regular": (98, 80), "Bold": (122, 98)}


def polys(g):
    return [] if g.is_empty else list(g.geoms) if hasattr(g, "geoms") else [g]


def line(pts, t):
    return LineString(pts).buffer(t / 2, cap_style=2, join_style=2, mitre_limit=8)


def roundbox(x0, y0, x1, y1, r, left=True, right=True):
    """Kasten, dessen linke bzw. rechte Ecken gerundet sind."""
    b = box(x0 + r, y0 + r, x1 - r, y1 - r).buffer(r, 24)
    if not left: b = b.union(box(x0, y0, x0 + r, y1))
    if not right: b = b.union(box(x1 - r, y0, x1, y1))
    return b


for style, (t, a) in STYLES.items():
    path = DIR % style
    font = TTFont(path)
    glyf, cmap, hmtx = font["glyf"], font.getBestCmap(), font["hmtx"]
    order = font.getGlyphOrder()[:]

    def contours(ch):
        co, ends, _ = glyf[cmap[ord(ch)]].getCoordinates(glyf)
        out, s = [], 0
        for e in ends:
            out.append([tuple(p) for p in co[s:e + 1]]); s = e + 1
        return out

    def add(ch, cs, shapes=()):
        pen = TTGlyphPen(None)
        def put(c):
            pen.moveTo((round(c[0][0]), round(c[0][1])))
            for p in c[1:]: pen.lineTo((round(p[0]), round(p[1])))
            pen.closePath()
        for c in cs: put(c)
        for g in shapes:
            for p in polys(g):
                p = orient(p, -1)  # außen im Uhrzeigersinn wie bei TrueType üblich
                put(list(p.exterior.coords)[:-1])
                for h in p.interiors: put(list(h.coords)[:-1])
        name = "uni%04X" % ord(ch)
        if name not in order: order.append(name); font.setGlyphOrder(order)
        g = pen.glyph(); glyf.glyphs[name] = g; g.recalcBounds(glyf)
        hmtx.metrics[name] = (W, getattr(g, "xMin", 0) if g.numberOfContours else 0)
        for tb in font["cmap"].tables:
            if tb.isUnicode(): tb.cmap[ord(ch)] = name

    def accent(kind, y, h=128, cx=280):
        s = 52
        if kind == "acute": return Polygon([(cx - s, y), (cx - s + a, y), (cx + s + a * .55, y + h), (cx + s - a * .55, y + h)])
        if kind == "grave": return Polygon([(cx + s, y), (cx + s - a, y), (cx - s - a * .55, y + h), (cx - s + a * .55, y + h)])
        if kind == "circ":
            o = 128
            return Polygon([(cx - o, y), (cx - a * .45, y + h), (cx + a * .45, y + h), (cx + o, y), (cx + o - a * 1.05, y), (cx, y + h - a * .82), (cx - o + a * 1.05, y)])

    low, up = 612, 782
    dots_l = contours("ä")[2:]; dots_u = contours("Ö")[2:]
    dotless = [c for c in contours("i") if min(p[1] for p in c) < 100]
    def base(ch): return dotless if ch == "i" else contours(ch)

    for ch, b, k in \
            [(x[0], x[1], x[2:]) for x in ["àagrave", "âacirc", "éeacute", "èegrave", "êecirc", "îicirc", "ôocirc", "ùugrave", "ûucirc"]]:
        add(ch, base(b), [accent(k, low)])
    for ch, b in ["ëe", "ïi", "ÿy"]: add(ch, base(b) + dots_l)
    for ch, b, k in [(x[0], x[1], x[2:]) for x in ["ÀAgrave", "ÂAcirc", "ÉEacute", "ÈEgrave", "ÊEcirc", "ÎIcirc", "ÔOcirc", "ÙUgrave", "ÛUcirc"]]:
        add(ch, base(b), [accent(k, up)])
    for ch, b in ["ËE", "ÏI", "ŸY"]: add(ch, base(b) + dots_u)

    # Cedille: kurzer Stiel und Haken unter der Mitte
    x = 288
    ced = unary_union([box(x - a / 2, -88, x + a / 2, 20), line([(x - a / 2, -88 + a * .3), (x + 62, -88 + a * .3), (x + 62, -205 + a * .3), (x - 88, -205 + a * .3)], a * .72)])
    add("ç", contours("c"), [ced]); add("Ç", contours("C"), [ced])

    # Ligaturen
    r, m = 118, 285
    def ring(x0, x1, y1, **k):
        ri = max(r - t, 14)
        return roundbox(x0, 0, x1, y1, r, **k).difference(roundbox(x0 + t, t, x1 - t, y1 - t, ri, **k))
    bar_u = 365
    E = lambda x0, x1: unary_union([box(m - t / 2, 0, m + t / 2, 730), box(x0, 730 - t, x1, 730), box(x0, bar_u - t / 2, x1 - 30, bar_u + t / 2), box(x0, 0, x1, t)])
    add("Œ", [], [unary_union([ring(22, m + t / 2, 730, right=False), E(m, 540)])])
    leg = Polygon([(14, 0), (14 + t * 1.04, 0), (m + t * .2, 730), (m - t * .72, 730)])
    add("Æ", [], [unary_union([leg, E(m, 546), box(110, 170, m, 170 + t)])])
    e_right = unary_union([ring(m - t / 2, 542, 550, left=False).difference(box(m + t / 2, t, 600, 275 - t / 2 + 1)), box(m, 275 - t / 2, 542, 275 + t / 2)])
    add("œ", [], [unary_union([ring(18, m + t / 2, 550, right=False), e_right])])
    a_left = unary_union([ring(18, m + t / 2, 330, right=False), box(52, 550 - t, m, 550), box(m - t / 2, 0, m + t / 2, 550)])
    add("æ", [], [unary_union([a_left, e_right])])

    # Guillemets
    def chev(x, d, h=135, w=92, cy=280):
        return line([(x + d * w / 2, cy - h), (x - d * w / 2, cy), (x + d * w / 2, cy + h)], a)
    add("«", [], [chev(188, 1), chev(362, 1)]); add("»", [], [chev(198, -1), chev(372, -1)])
    add("‹", [], [chev(275, 1)]); add("›", [], [chev(285, -1)])
    add("\u00a0", []); add("\u202f", [])

    font["maxp"].numGlyphs = len(order)
    for rec in font["name"].names:
        if rec.nameID == 5: rec.string = "Version 1.001"
    font["head"].fontRevision = 1.001
    font.save(path)
    print(style, len(font.getBestCmap()))
