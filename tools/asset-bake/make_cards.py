#!/usr/bin/env python3
"""Bake Pat's Poker Pal's card atlas from the UI mock's own HTML/CSS/SVG.

Usage: python3 make_cards.py <mock-dir> <out-dir>     (writes <out-dir>/Cards/cards.png + cards.json)

The mock (asset a-df5def562cca16d5) holds the card CSS (.card, .dc, .mini, .slot) and the four
suit <symbol>s. This script copies its <style> block and <svg> symbols verbatim into a page that
lays every cell out at 2x (CSS zoom), screenshots it with headless Firefox twice (on black and on
white) and recovers the alpha from the pair, so rounded corners and loose suit glyphs are
transparent. Needs: firefox, Python 3 + Pillow.
"""
import json, os, re, shutil, subprocess, sys, tempfile
from PIL import Image, ImageChops

RANKS = "AKQJT98765432"          # deck columns, as in the mock
SUITS = "shdc"                   # deck rows: spade, heart, diamond, club
SUIT_SIZES = [10, 16, 20, 34, 40]  # css px; atlas holds them at 2x
ATLAS = 2048                     # px, square
Z = 2                            # zoom: atlas px per css px


def rank_txt(r):
    return "10" if r == "T" else r


def suit_svg(s, cls="", style=""):
    return f'<svg class="suit {cls}" style="{style}"><use href="#s-{s}"/></svg>'


def build(mock_html, mock_dir):
    style = re.search(r"<style>(.*?)</style>", mock_html, re.S).group(1)
    symbols = re.search(r'(<svg width="0" height="0".*?</svg>)', mock_html, re.S).group(1)
    cells, html = {}, []

    def cell(key, x, y, w, h, inner, cls="", st=""):
        cells[key] = [x * Z, y * Z, w * Z, h * Z]
        html.append(f'<div class="cell {cls}" style="left:{x}px;top:{y}px;width:{w}px;height:{h}px;{st}">{inner}</div>')

    # 1. slot faces 72x100 (mock .card inside .slot), pitch 74x102
    for r_i, s in enumerate(SUITS):
        for c_i, r in enumerate(RANKS):
            inner = (f'<div class="card c-{s}"><div class="r">{rank_txt(r)}</div>'
                     f'{suit_svg(s, "ps")}{suit_svg(s, "bs")}</div>')
            cell(f"slot/{r}{s}", 1 + c_i * 74, 1 + r_i * 102, 72, 100, inner, "slot")
    y = 409
    # 2. back + empty-slot sprites (extras, same 72x100 slot), then suit glyphs
    back = ('<div class="card back"><div class="frame"></div>'
            f'{suit_svg("s", "", "position:absolute;left:21px;top:35px;width:30px;height:30px;color:#fff")}</div>')
    cell("back", 1, y, 72, 100, back, "slot")
    # 3. suit glyphs: coloured row, then a white row for draw-time tinting (used deck cells etc.)
    for row, (prefix, colour_cls) in enumerate([("suit", True), ("suitmask", False)]):
        x = 76
        for sz in SUIT_SIZES:
            for s in SUITS:
                st = "" if colour_cls else "color:#fff"
                cell(f"{prefix}/{s}/{sz}", x, y + 1 + row * 44, sz, sz,
                     suit_svg(s, "", f"width:{sz}px;height:{sz}px;{st}"), f"c-{s}" if colour_cls else "")
                x += sz + 2
    # empty slot (mock .slot.empty) and its hover, to the right of the suits
    ex = 76 + sum(SUIT_SIZES) * 4 + 2 * 4 * len(SUIT_SIZES) + 4
    cell("slot_empty", ex, y, 72, 100, '<span class="lbl">+</span>', "slot empty")
    cell("slot_empty_hover", ex + 74, y, 72, 100, '<span class="lbl">+</span>', "slot empty hov")

    # 4. deck faces 50x64 (mock .dc), pitch 52x66
    y0 = 511
    for r_i, s in enumerate(SUITS):
        for c_i, r in enumerate(RANKS):
            cell(f"deck/{r}{s}", 1 + c_i * 52, y0 + r_i * 66, 50, 64,
                 f'<div class="r">{rank_txt(r)}</div>{suit_svg(s, "bs")}', f"dc c-{s}")
    # 5. mini cards 26x20 (mock .mini span), pitch 28x22, plus the dashed "?" one
    y0 = 775
    for r_i, s in enumerate(SUITS):
        for c_i, r in enumerate(RANKS):
            cell(f"mini/{r}{s}", 1 + c_i * 28, y0 + r_i * 22, 26, 20,
                 f'<span class="c-{s}">{rank_txt(r)}{suit_svg(s)}</span>', "mini")
    cell("mini/q", 1 + 13 * 28, y0, 26, 20, '<span class="q">?</span>', "mini")

    page = f"""<!doctype html><html><head><meta charset="utf-8"><base href="file://{mock_dir}/">
<style>{style}
/* --- atlas page overrides (not part of the mock) --- */
html, body {{ width: {ATLAS}px; height: {ATLAS}px; overflow: hidden; background: var(--matte); }}
#atlas {{ zoom: {Z}; position: relative; width: {ATLAS // Z}px; height: {ATLAS // Z}px; }}
.cell {{ position: absolute; }}
.cell.slot {{ cursor: default; }}
/* the slot card's 2px drop line is drawn by the app as an offset rect, so keep only the inset edge */
.card {{ box-shadow: inset 0 0 0 1px var(--face-edge); }}
.slot.empty.hov {{ border-color: var(--text-3); background: var(--surface-3); }}
.mini {{ display: block; }} .mini span {{ width: 26px; height: 20px; }}
/* card back: not in the mock; app-logo violet with a face-coloured inner frame and a white spade */
.card.back {{ background: var(--you); box-shadow: none; }}
.card.back .frame {{ position: absolute; inset: 5px; border-radius: 5px; border: 1.5px solid rgba(245,243,238,.55);
  background: repeating-linear-gradient(45deg, rgba(255,255,255,.07) 0 4px, transparent 4px 8px); }}
</style></head><body>{symbols}<div id="atlas">{''.join(html)}</div></body></html>"""
    return page, cells


def shoot(page_html, matte, workdir, profile):
    path = os.path.join(workdir, f"atlas_{matte[1:]}.html")
    with open(path, "w", encoding="utf-8") as fh:
        fh.write(page_html.replace("var(--matte)", matte))
    png = os.path.join(workdir, f"atlas_{matte[1:]}.png")
    subprocess.run(["firefox", "--headless", "--no-remote", "--profile", profile,
                    f"--window-size={ATLAS},{ATLAS}", "--screenshot", png, "file://" + path],
                   check=True, timeout=180, capture_output=True)
    return Image.open(png).convert("RGB")


def matte(black, white):
    """Recover RGBA from renders over black and white: alpha = 1 - (white - black)."""
    diff = ImageChops.subtract(white, black)
    r, g, b = diff.split()
    avg = Image.merge("RGB", (r, g, b)).convert("L", (1 / 3, 1 / 3, 1 / 3, 0))
    alpha = avg.point(lambda v: 255 - v)
    px_b, px_a = black.load(), alpha.load()
    out = Image.new("RGBA", black.size)
    po = out.load()
    w, h = black.size
    for yy in range(h):
        for xx in range(w):
            a = px_a[xx, yy]
            if a == 0:
                continue
            cb = px_b[xx, yy]
            po[xx, yy] = (min(255, cb[0] * 255 // a), min(255, cb[1] * 255 // a), min(255, cb[2] * 255 // a), a)
    return out


def main():
    mock_dir = os.path.abspath(sys.argv[1])
    out = os.path.join(sys.argv[2], "Cards")
    os.makedirs(out, exist_ok=True)
    page, cells = build(open(os.path.join(mock_dir, "index.html"), encoding="utf-8").read(), mock_dir)
    work = tempfile.mkdtemp(prefix="ppp-cards-")
    prof = os.path.join(work, "profile")
    os.makedirs(prof)
    try:
        black = shoot(page, "#000000", work, prof)
        white = shoot(page, "#FFFFFF", work, prof)
        if black.size != (ATLAS, ATLAS):
            sys.exit(f"screenshot came back {black.size}, expected {ATLAS}x{ATLAS}")
        atlas = matte(black, white)
        # keep only the pixels inside declared cells (drops any stray page pixels)
        mask = Image.new("L", atlas.size, 0)
        for x, y, w, h in cells.values():
            mask.paste(255, (x, y, x + w, y + h))
        clean = Image.new("RGBA", atlas.size, (0, 0, 0, 0))
        clean.paste(atlas, (0, 0), mask)
        clean.save(os.path.join(out, "cards.png"), optimize=True)
    finally:
        shutil.rmtree(work, ignore_errors=True)
    meta = {
        "image": "cards.png", "width": ATLAS, "height": ATLAS, "scale": Z,
        "note": "rects are [x, y, w, h] in atlas px, top-left origin; atlas is 2x the mock's css px. "
                "Keys: slot/<rank><suit> 72x100, deck/<rank><suit> 50x64, mini/<rank><suit> 26x20, mini/q, back, "
                "slot_empty, slot_empty_hover, suit/<s>/<css px> (deck colours), suitmask/<s>/<css px> (white, tint at draw). "
                "rank: A K Q J T 9..2 (T draws as 10); suit: s h d c.",
        "cells": cells,
    }
    with open(os.path.join(out, "cards.json"), "w", encoding="utf-8") as fh:
        json.dump(meta, fh, indent=1)
    print(f"{len(cells)} cells -> {out}/cards.png")


if __name__ == "__main__":
    main()
