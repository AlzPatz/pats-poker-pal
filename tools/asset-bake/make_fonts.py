#!/usr/bin/env python3
"""Bake Pat's Poker Pal's UI fonts as AngelCode BMFont text files (.fnt + PNG pages)
in the exact shape Yak2D 1.2.3's font loader reads (see Yak2D.Font/SubFontGenerator.cs).

Usage: python3 make_fonts.py <out-dir>      (writes <out-dir>/Fonts/*)

Needs Python 3 + Pillow (with raqm for kerning). Fonts are the Fedora Noto packages:
  google-noto-sans-vf-fonts, google-noto-sans-mono-vf-fonts, google-noto-sans-symbols-2-fonts
"""
import math, os, sys
from PIL import Image, ImageDraw, ImageFont, features

SANS = "/usr/share/fonts/google-noto-vf/NotoSans[wght].ttf"
MONO = "/usr/share/fonts/google-noto-vf/NotoSansMono[wght].ttf"
SYM2 = "/usr/share/fonts/google-noto/NotoSansSymbols2-Regular.ttf"

# family name -> (font file, weight, style-guide sizes in virtual px)
FAMILIES = {
    "pp_sans400": (SANS, 400, [11, 12, 13, 14]),            # body 13-14, caption 11-12
    "pp_sans600": (SANS, 600, [11, 12, 13, 14, 16, 18, 20]),
    # caps 11, made hand 12, buttons/body 13-14, app name 16, headline 20; 18 for the mock's 500-weight stepper -/+
    "pp_sans700": (SANS, 700, [12, 18, 26]),                # mini-card rank 12, deck rank 18, slot rank 26
    "pp_mono500": (MONO, 500, [10, 11, 12, 13, 14]),            # kbd chips 11, legend 12, table/±margin 13, entry 14
    "pp_mono600": (MONO, 600, [10, 12, 13, 14, 22, 28, 40]),    # table numbers 600, secondary eq 22, opp count 28, headline 40
}
SCALES = [1, 1.5, 2, 2.5, 3]

EXTRA = "±·…—▲✕■▶▸×→♠♥♦♣"
CHARS = [chr(c) for c in range(32, 127)] + list(EXTRA)
SUITS = "♠♥♦♣"

PAD = 1       # transparent border baked around each glyph (in width/height, offsets shifted)
SPACING = 1   # extra gap between glyph boxes in the page


def bake_sizes(sizes):
    out = set()
    for s in sizes:
        for k in SCALES:
            out.add(int(math.floor(s * k + 0.5)))  # half up: 16.5 -> 17
    return sorted(out)


def load(path, size, weight=None):
    f = ImageFont.truetype(path, size, layout_engine=ImageFont.Layout.RAQM)
    if weight is not None:
        f.set_variation_by_axes([weight])
    return f


def mask_bytes(font, ch):
    m = font.getmask(ch, mode="L")
    return m.size, bytes(m)


def has_glyph(font, ch):
    """True if font maps ch to a real glyph (not .notdef). Compares against a private-use char."""
    return mask_bytes(font, ch) != mask_bytes(font, "") or font.getlength(ch) != font.getlength("")


def symbol_font_for(main, size):
    """Noto Sans Symbols 2 sized so its spade's ink height matches the main font's cap height ('H')."""
    cap = main.getbbox("H", anchor="ls")
    cap_h = cap[3] - cap[1]
    probe = load(SYM2, 100)
    b = probe.getbbox("♠", anchor="ls")
    sym_size = max(1, round(100 * cap_h / (b[3] - b[1])))
    return load(SYM2, sym_size), sym_size


def render_glyph(font, ch):
    """Returns (L image incl. PAD border, xoffset, top-from-baseline y0, advance float)."""
    x0, y0, x1, y1 = font.getbbox(ch, anchor="ls")
    adv = font.getlength(ch)
    w, h = max(0, x1 - x0), max(0, y1 - y0)
    if w == 0 or h == 0:
        return None, 0, 0, adv
    im = Image.new("L", (w + 2 * PAD, h + 2 * PAD), 0)
    ImageDraw.Draw(im).text((PAD - x0, PAD - y0), ch, fill=255, font=font, anchor="ls")
    return im, x0 - PAD, y0 - PAD, adv


def pack(glyphs):
    """Shelf-pack glyph images into the smallest power-of-two square-ish page (one page)."""
    items = sorted([(c, g) for c, g in glyphs.items() if g["img"] is not None],
                   key=lambda t: -t[1]["img"].size[1])
    for W, H in [(64, 64), (128, 64), (128, 128), (256, 128), (256, 256), (512, 256), (512, 512),
                 (1024, 512), (1024, 1024), (2048, 1024), (2048, 2048)]:
        x = y = shelf = 0
        pos = {}
        ok = True
        for c, g in items:
            w, h = g["img"].size
            if x + w > W:
                x, y, shelf = 0, y + shelf + SPACING, 0
            if y + h > H or w > W:
                ok = False
                break
            pos[c] = (x, y)
            x += w + SPACING
            shelf = max(shelf, h)
        if ok:
            return W, H, pos
    raise RuntimeError("glyphs do not fit a 2048 page")


def bake(name, path, weight, size, outdir):
    font = load(path, size, weight)
    sym, sym_size = symbol_font_for(font, size)
    ascent, descent = font.getmetrics()
    base = ascent
    line_height = ascent + descent
    is_mono = path == MONO
    cell = round(font.getlength("0")) if is_mono else None
    glyphs, fallback = {}, []
    for ch in CHARS:
        f = font
        if ch != " " and (not has_glyph(font, ch) or ch in SUITS):
            f = sym
            fallback.append(ch)
        img, xo, top, adv = render_glyph(f, ch)
        xadv = round(adv)
        if is_mono:
            if f is font:
                xadv = cell                       # every main-font glyph on the mono grid
            else:
                w = img.size[0] - 2 * PAD if img else 0
                if w <= cell + 1:                 # fallback glyph fits the grid: centre it in one cell
                    xo = (cell - w) // 2 - PAD
                    xadv = cell
        glyphs[ch] = dict(img=img, xoffset=xo, yoffset=base + top, xadvance=xadv)
    W, H, pos = pack(glyphs)
    page = Image.new("RGBA", (W, H), (255, 255, 255, 0))
    for ch, (x, y) in pos.items():
        a = glyphs[ch]["img"]
        page.paste(Image.merge("RGBA", (Image.new("L", a.size, 255),) * 3 + (a,)), (x, y))

    # Kerning: Yak2D's Drawing applies these by default. Measured with raqm (GPOS kern), ligatures off.
    kerns = []
    if not is_mono:
        main_chars = [c for c in CHARS if c not in fallback and c != " "]
        single = {c: font.getlength(c, features=["-liga"]) for c in main_chars}
        for a in main_chars:
            for b in main_chars:
                k = round(font.getlength(a + b, features=["-liga"]) - single[a] - single[b])
                if k != 0:
                    kerns.append((ord(a), ord(b), k))

    stem = f"{name}_{size}"
    png = f"{stem}_.png"
    page.save(os.path.join(outdir, png))
    lines = [
        f'info face="{name}" size={size} bold=0 italic=0 charset="" unicode=1 stretchH=100 smooth=1 aa=1 '
        f'padding={PAD},{PAD},{PAD},{PAD} spacing={SPACING},{SPACING}',
        f"common lineHeight={line_height} base={base} scaleW={W} scaleH={H} pages=1 packed=0",
        f'page id=0 file="{png}"',
        f"chars count={len(CHARS)}",
    ]
    for ch in CHARS:
        g = glyphs[ch]
        x, y = pos.get(ch, (0, 0))
        w, h = g["img"].size if g["img"] else (0, 0)
        yo = g["yoffset"] if g["img"] else 0
        lines.append(f"char id={ord(ch):<6} x={x:<5} y={y:<5} width={w:<5} height={h:<5} "
                     f"xoffset={g['xoffset']:<5} yoffset={yo:<5} xadvance={g['xadvance']:<5} page=0  chnl=15")
    lines.append(f"kernings count={len(kerns)}")
    for a, b, k in kerns:
        lines.append(f"kerning first={a} second={b} amount={k}")
    with open(os.path.join(outdir, f"{stem}.fnt"), "w", encoding="utf-8", newline="\n") as fh:
        fh.write("\n".join(lines) + "\n")
    return dict(size=size, page=(W, H), kerns=len(kerns), fallback="".join(fallback),
                sym_size=sym_size, line_height=line_height, base=base, cell=cell)


def main():
    if not features.check("raqm"):
        sys.exit("Pillow needs raqm for kerning")
    out = os.path.join(sys.argv[1] if len(sys.argv) > 1 else ".", "Fonts")
    os.makedirs(out, exist_ok=True)
    for name, (path, weight, sizes) in FAMILIES.items():
        for s in bake_sizes(sizes):
            r = bake(name, path, weight, s, out)
            print(f"{name}_{s}: page {r['page'][0]}x{r['page'][1]} lineHeight {r['line_height']} base {r['base']}"
                  f" kernings {r['kerns']} fallback[{r['fallback']}]@{r['sym_size']}px"
                  + (f" cell {r['cell']}" if r["cell"] else ""))


if __name__ == "__main__":
    main()
