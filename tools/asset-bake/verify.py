#!/usr/bin/env python3
"""Verify the baked UI assets.

Usage: python3 verify.py <assets-dir> <mock-dir> <out-dir>

1. Parses every Fonts/*.fnt the way Yak2D 1.2.3 does (a line-for-line port of
   Yak2D.Font/SubFontGenerator.cs + SubFontTools.cs + FontLoader/FontManager's file matching)
   and fails on anything Yak2D would reject or warn about.
2. Writes preview-text.png: sample UI strings drawn from the atlases with Yak2D's text layout
   (Drawing.cs: SubFontAtSize, scalar = size / subfont size, xoffset + kerning, yoffset, xadvance)
   at 1x and 1.5x, beside the same strings cropped from the mock (1x from png/, 1.5x shot with
   headless Firefox from the mock's index.html?shot=1 at 1920x1200).
3. Writes contact-cards.png: the card atlas with every cell outlined, plus the cells drawn at 1x
   and the draw-time states (used deck cell) composed from atlas pieces.
"""
import glob, json, os, re, subprocess, sys, tempfile, shutil
from PIL import Image, ImageDraw, ImageFont

FAMILIES = ["pp_sans400", "pp_sans600", "pp_sans700", "pp_mono500", "pp_mono600"]
REQUIRED = [chr(c) for c in range(32, 127)] + list("±·…—▲✕■▶→♠♥♦♣")


# ---------------- 1. Yak2D parse port ----------------
class YakError(Exception):
    pass


def named(name, line, conv):
    """SubFontTools.ExtractNamed{Int,Float}FromLine: whitespace split, key=value with exactly one '='."""
    for part in line.split():
        if "=" in part:
            sub = part.split("=")
            if len(sub) != 2:
                continue
            if sub[0] == name:
                try:
                    return conv(sub[1])
                except ValueError:
                    pass  # TryParse failed: keep looking, like the C# loop
    return None


def as_int(v):
    v = v.strip()
    if not re.fullmatch(r"[+-]?\d+", v):
        raise ValueError(v)
    return int(v)


def as_float(v):
    if not re.fullmatch(r"[+-]?(\d+\.?\d*|\.\d+)", v.strip()):
        raise ValueError(v)
    return float(v)


def parse_fnt(path):
    lines = open(path, encoding="utf-8").read().splitlines()
    warnings = []
    pngs = []
    for line in lines:  # ExtractPngFilePathsFromDotFntLines
        m = re.search(r'file="[^" ]*[.]png"', line)
        if m:
            pngs.append(m.group(0).split('"')[1])
    if not pngs:
        raise YakError("no .png page found")
    if len(lines) < 3:
        raise YakError("fewer than 3 lines")
    size = named("size", lines[0], as_float)
    lh, sw, shh, pages = (named(k, lines[1], as_int) for k in ("lineHeight", "scaleW", "scaleH", "pages"))
    if None in (size, lh, sw, shh, pages):
        raise YakError("info/common line missing size/lineHeight/scaleW/scaleH/pages")
    chars, kern, n_chars, n_kern, n_kern_got = {}, {}, 0, 0, 0
    for line in lines[2:]:
        if line.startswith("char "):
            vals = [named(k, line, as_int) for k in ("id", "x", "y", "width", "height", "xoffset", "yoffset", "xadvance", "page")]
            if None in vals:
                warnings.append("char line failed: " + line)
                continue
            cid = vals[0]
            if cid in chars:
                raise YakError(f"duplicate char id {cid} (Dictionary.Add throws)")
            chars[cid] = dict(zip(("x", "y", "w", "h", "xo", "yo", "xa", "page"), vals[1:]))
            continue
        if line.startswith("kerning "):
            f, s, a = (named(k, line, as_int) for k in ("first", "second", "amount"))
            if f is None:
                warnings.append("kerning line failed")
                continue
            if s in kern.get(f, {}):
                warnings.append("duplicate kerning")
                continue
            kern.setdefault(f, {})[s] = a
            n_kern_got += 1
            continue
        if line.startswith("chars"):
            n_chars = named("count", line, as_int)
            if n_chars is None:
                raise YakError("chars count")
            continue
        if line.startswith("kernings"):
            n_kern = named("count", line, as_int)
            if n_kern is None:
                raise YakError("kernings count")
            continue
    if len(chars) != n_chars:
        warnings.append(f"chars extracted {len(chars)} != count {n_chars}")
    if n_kern_got != n_kern:
        warnings.append(f"kernings extracted {n_kern_got} != count {n_kern}")
    return dict(size=size, lineHeight=lh, base=named("base", lines[1], as_int), W=sw, H=shh, pages=pngs,
                chars=chars, kern=kern, warnings=warnings, path=path)


def check_fonts(font_dir):
    report, fonts, errors = [], {}, []
    all_fnt = sorted(glob.glob(os.path.join(font_dir, "*.fnt")))
    for path in all_fnt:
        name = os.path.basename(path)
        if any(c.isspace() for c in path):
            errors.append(f"{name}: whitespace in path")
        try:
            f = parse_fnt(path)
        except YakError as e:
            errors.append(f"{name}: {e}")
            continue
        errs = list(f["warnings"])
        for p in f["pages"]:
            pp = os.path.join(font_dir, p)
            if not os.path.exists(pp):
                errs.append(f"page {p} missing")
                continue
            im = Image.open(pp)
            if im.size != (f["W"], f["H"]) or im.mode != "RGBA":
                errs.append(f"page {p} is {im.mode} {im.size}, fnt says {f['W']}x{f['H']}")
            f.setdefault("img", []).append(im.convert("RGBA"))
        for cid, c in f["chars"].items():
            if c["x"] < 0 or c["y"] < 0 or c["x"] + c["w"] > f["W"] or c["y"] + c["h"] > f["H"]:
                errs.append(f"char {cid} outside page")
        missing = [ch for ch in REQUIRED if ord(ch) not in f["chars"]]
        if missing:
            errs.append("missing " + "".join(missing))
        if name.startswith("pp_mono"):
            adv = {f["chars"][ord(d)]["xa"] for d in "0123456789"}
            if len(adv) != 1:
                errs.append(f"mono digit advances differ: {adv}")
        fam = re.match(r"(pp_\w+?)_\d+\.fnt$", name).group(1)
        fonts.setdefault(fam, []).append(f)
        errors += [f"{name}: {e}" for e in errs]
        report.append(f"{name:22s} size {int(f['size']):3d} lineHeight {f['lineHeight']:3d} base {f['base']:3d} "
                      f"page {f['W']}x{f['H']} chars {len(f['chars'])} kernings {sum(len(v) for v in f['kern'].values())}"
                      + ("  OK" if not errs else "  FAIL"))
    # FontManager/FontLoader matching: every .fnt whose path contains "<FontFolder>/<name>"
    for fam in FAMILIES:
        hits = [p for p in all_fnt if (os.path.join(font_dir, fam)) in p and ".fnt" in p]
        own = [p for p in all_fnt if re.match(re.escape(fam) + r"_\d+\.fnt$", os.path.basename(p))]
        if sorted(hits) != sorted(own) or not own:
            errors.append(f"LoadFont('{fam}') would match {len(hits)} files, family has {len(own)}")
        fonts[fam].sort(key=lambda f: f["size"])
    return report, fonts, errors


def subfont_at_size(subs, size):
    """FontModel.SubFontAtSize as written: the smallest subfont >= size, else the largest."""
    larger = [s for s in subs if s["size"] >= size]
    return min(larger, key=lambda s: s["size"]) if larger else max(subs, key=lambda s: s["size"])


# ---------------- 2. text preview (Drawing.cs layout, top-down) ----------------
SS = 4  # supersample factor to mimic bilinear sampling of fractional quads


def draw_text(canvas_size, bg, items):
    """items: (family subfonts, size, text, colour, x, line_top_y, tracking_em). Returns RGB image."""
    W, H = canvas_size
    big = Image.new("RGBA", (W * SS, H * SS), bg + (255,))
    for subs, size, text, colour, x, top, tracking in items:
        fnt = subfont_at_size(subs, size)
        scalar = size / fnt["size"]
        pen = float(x)
        for i, ch in enumerate(text):
            c = fnt["chars"].get(ord(ch)) or fnt["chars"][ord("?")]
            k = fnt["kern"].get(ord(text[i - 1]), {}).get(ord(ch), 0) if i else 0
            if c["w"] and c["h"]:
                glyph = fnt["img"][c["page"]].crop((c["x"], c["y"], c["x"] + c["w"], c["y"] + c["h"]))
                gx = (pen + scalar * (c["xo"] + k)) * SS
                gy = (top + scalar * c["yo"]) * SS
                gw, gh = max(1, round(c["w"] * scalar * SS)), max(1, round(c["h"] * scalar * SS))
                a = glyph.split()[3].resize((gw, gh), Image.BILINEAR)
                tint = Image.new("RGBA", (gw, gh), colour + (0,))
                tint.putalpha(a)
                big.alpha_composite(tint, (round(gx), round(gy)))
            pen += scalar * c["xa"] + tracking * size
    return big.resize((W, H), Image.BOX).convert("RGB")


def hexc(h):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


# sample: (label, family, css size, text, colour, bg, tracking em, mock state, 1x crop box, text inset in crop)
SAMPLES = [
    ("headline equity  Mono 600 40 -0.02em", "pp_mono600", 40, "63.70%", "#E8EBF0", "#1D222B", -0.02, "b", (1044, 124, 1196, 180)),
    ("± margin  Mono 500 13", "pp_mono500", 13, "±0.04", "#6B7482", "#1D222B", 0.0, "b", (1190, 152, 1236, 172)),
    ("made hand  Sans 600 12", "pp_sans600", 12, "Pair of Kings (A Q 9 kickers)", "#E8EBF0", "#1D222B", 0.0, "c", (840, 174, 1008, 194)),
    ("caps label  Sans 600 11 +0.08em", "pp_sans600", 11, "YOU", "#6B7482", "#161A21", 0.08, "b", (50, 90, 84, 110)),
    ("mini card  Sans 700 12 (+ suit glyph)", "pp_sans700", 12, "A♠", "#141821", "#F5F3EE", 0.0, "b", (842, 140, 870, 162)),
]


def mock_shots(mock_dir, work):
    """1x: the mock's own PNGs. 1.5x: Firefox shot of index.html?state=X&shot=1 at 1920x1200."""
    shots = {}
    prof = os.path.join(work, "prof")
    os.makedirs(prof, exist_ok=True)
    for st in "bc":
        shots[(st, 1)] = Image.open(os.path.join(mock_dir, "png", f"state-{st}.png")).convert("RGB")
        out = os.path.join(work, f"mock15-{st}.png")
        try:
            subprocess.run(["firefox", "--headless", "--no-remote", "--profile", prof, "--window-size=1920,1200",
                            "--screenshot", out, f"file://{mock_dir}/index.html?state={st}&shot=1"],
                           check=True, timeout=180, capture_output=True)
            shots[(st, 1.5)] = Image.open(out).convert("RGB")
        except Exception as e:  # no firefox: fall back to an upscaled 1x crop, labelled
            print("firefox 1.5x shot failed:", e)
    return shots


def preview(fonts, mock_dir, out_path):
    work = tempfile.mkdtemp(prefix="ppp-verify-")
    try:
        shots = mock_shots(mock_dir, work)
    finally:
        pass
    lab = ImageFont.truetype("/usr/share/fonts/google-noto-vf/NotoSans[wght].ttf", 13)
    rows, colw = [], [0, 0, 0, 0]
    for label, fam, size, text, col, bg, trk, st, box in SAMPLES:
        cells = []
        for k in (1, 1.5):
            x0, y0, x1, y1 = box
            bw, bh = round((x1 - x0) * k), round((y1 - y0) * k)
            shot = shots.get((st, k))
            if shot is not None:
                crop = shot.crop((round(x0 * k), round(y0 * k), round(x0 * k) + bw, round(y0 * k) + bh))
            else:
                crop = shots[(st, 1)].crop(box).resize((bw, bh), Image.BICUBIC)
            # ours: same box, text placed by the mock's own line box: line top centred like CSS (half-leading)
            fnt = subfont_at_size(fonts[fam], size * k)
            line_h = fnt["lineHeight"] * size * k / fnt["size"]
            ours = draw_text((bw, bh), hexc(bg), [(fonts[fam], size * k, text, hexc(col), 2 * k,
                                                    (bh - line_h) / 2, trk)])
            cells += [crop, ours]
        rows.append((label + f"   [baked {subfont_at_size(fonts[fam], size)['size']:.0f} / {subfont_at_size(fonts[fam], size * 1.5)['size']:.0f}]", cells))
        for i, c in enumerate(cells):
            colw[i] = max(colw[i], c.size[0])
    pad, head = 16, 22
    W = pad + sum(w + pad for w in colw)
    H = 40 + sum(head + max(c.size[1] for c in cells) + pad for _, cells in rows)
    sheet = Image.new("RGB", (W, H), (11, 14, 18))
    d = ImageDraw.Draw(sheet)
    xs = [pad]
    for w in colw[:-1]:
        xs.append(xs[-1] + w + pad)
    for i, t in enumerate(["mock 1x", "baked 1x", "mock 1.5x (Firefox)", "baked 1.5x"]):
        d.text((xs[i], 12), t, font=lab, fill=(163, 172, 185))
    y = 40
    for label, cells in rows:
        d.text((pad, y), label, font=lab, fill=(232, 235, 240))
        y += head
        for i, c in enumerate(cells):
            sheet.paste(c, (xs[i], y))
        y += max(c.size[1] for c in cells) + pad
    sheet.resize((W * 2, H * 2), Image.NEAREST).save(out_path)  # 2x nearest so single pixels can be compared
    shutil.rmtree(work, ignore_errors=True)


# ---------------- 3. card contact sheet ----------------
def contact(assets, fonts, out_path):
    meta = json.load(open(os.path.join(assets, "Cards", "cards.json")))
    atlas = Image.open(os.path.join(assets, "Cards", meta["image"])).convert("RGBA")
    lab = ImageFont.truetype("/usr/share/fonts/google-noto-vf/NotoSans[wght].ttf", 14)
    bg = (14, 17, 22, 255)
    half = Image.new("RGBA", atlas.size, bg)
    half.alpha_composite(atlas)
    d = ImageDraw.Draw(half)
    for key, (x, y, w, h) in meta["cells"].items():
        d.rectangle((x - 1, y - 1, x + w, y + h), outline=(139, 124, 255, 255))
    half = half.resize((1024, 1024), Image.LANCZOS)

    # 1x demo strip: cells downsampled the way the app draws them (2x atlas -> 1x virtual px)
    def cell(key, scale=0.5):
        x, y, w, h = meta["cells"][key]
        im = atlas.crop((x, y, x + w, y + h))
        return im.resize((round(w * scale), round(h * scale)), Image.LANCZOS)

    strip = Image.new("RGBA", (1024, 300), bg)
    sd = ImageDraw.Draw(strip)
    x = 16
    sd.text((16, 8), "at 1x (virtual px): slot faces, back, empty slot, deck faces, used deck cell (draw-time), minis",
            font=lab, fill=(163, 172, 185))
    for k in ["slot/As", "slot/Kh", "slot/Td", "slot/9c", "back", "slot_empty"]:
        strip.alpha_composite(cell(k), (x, 36))
        x += 80
    y2 = 150
    x = 16
    for k in ["deck/As", "deck/Qh", "deck/Td", "deck/2c"]:
        strip.alpha_composite(cell(k), (x, y2))
        x += 54
    # used deck cells composed at draw time: flat #2B313B rounded rect, rank (Sans 700 18) and white suit mask tinted
    used = {"s": ("#C9CED6", 0.30), "h": ("#FF5C7A", 0.55), "d": ("#5B9BFF", 0.55), "c": ("#2FD07F", 0.55)}
    for r, s in [("A", "s"), ("K", "h"), ("7", "d"), ("4", "c")]:
        col, a = used[s]
        base = Image.new("RGBA", (50, 64), (0, 0, 0, 0))
        ImageDraw.Draw(base).rounded_rectangle((0, 0, 49, 63), 6, fill=hexc("#2B313B") + (255,))
        rgb = tuple(round(v * a + b * (1 - a)) for v, b in zip(hexc(col), hexc("#2B313B")))
        txt = draw_text((50, 64), hexc("#2B313B"), [(fonts["pp_sans700"], 18, r, rgb, 6, 2, -0.02)])
        m = Image.new("L", (50, 64), 0)
        ImageDraw.Draw(m).rounded_rectangle((0, 0, 49, 63), 6, fill=255)
        base.paste(txt, (0, 0), m)
        sm = cell(f"suitmask/{s}/20")
        tint = Image.new("RGBA", sm.size, hexc(col) + (0,))
        tint.putalpha(sm.split()[3].point(lambda v: round(v * a)))
        base.alpha_composite(tint, (50 - 5 - 20, 64 - 5 - 20))
        strip.alpha_composite(base, (x, y2))
        x += 54
    x += 20
    for k in ["mini/As", "mini/Ah", "mini/Kh", "mini/9c", "mini/Td", "mini/q"]:
        strip.alpha_composite(cell(k), (x, y2 + 20))
        x += 30
    x = 16
    sd.text((16, 236), "suit glyphs (coloured + white mask) at 10/16/20/34/40 px", font=lab, fill=(163, 172, 185))
    x = 16
    for pre in ("suit", "suitmask"):
        for sz in (10, 16, 20, 34):
            for s in "shdc":
                c = cell(f"{pre}/{s}/{sz}")
                strip.alpha_composite(c, (x, 260 + (34 - c.size[1]) // 2 - 6))
                x += c.size[0] + 4
        x += 12
    sheet = Image.new("RGBA", (1024, 1024 + 300), bg)
    sheet.alpha_composite(half, (0, 0))
    sheet.alpha_composite(strip, (0, 1024))
    sheet.convert("RGB").save(out_path)


def main():
    assets, mock_dir, out = (os.path.abspath(a) for a in sys.argv[1:4])
    os.makedirs(out, exist_ok=True)
    report, fonts, errors = check_fonts(os.path.join(assets, "Fonts"))
    print("\n".join(report))
    print("\nbaked sizes per family:")
    for fam in FAMILIES:
        sizes = sorted({int(f["size"]) for f in fonts[fam]})
        print(f"  {fam}: baked {sizes}")
    if errors:
        print("\nERRORS:\n  " + "\n  ".join(errors))
        sys.exit(1)
    print(f"\nall {len(report)} .fnt files parse cleanly, no warnings; LoadFont prefixes are unique")
    preview(fonts, mock_dir, os.path.join(out, "preview-text.png"))
    contact(assets, fonts, os.path.join(out, "contact-cards.png"))
    print("wrote", os.path.join(out, "preview-text.png"), os.path.join(out, "contact-cards.png"))


if __name__ == "__main__":
    main()
