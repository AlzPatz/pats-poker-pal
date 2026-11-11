# Pat's Poker Pal: baked UI assets

Binary assets for the Yak2D UI in the approved mock (asset a-df5def562cca16d5, `design-notes.md` and `ui-style-guide.md`). Smith runs can't write binary files, so they're baked offline and committed. This folder goes into the repo as-is at `src/PatsPokerPal.App/Assets/`. The generators sit beside it in `tools/` and aren't part of the app.

```
Assets/
  README.md         this file
  NOTICE            font attribution (Noto, OFL 1.1)
  Fonts/            67 BMFont subfonts: pp_<family>_<size>.fnt + pp_<family>_<size>_.png (one page each), OFL.txt
  Cards/cards.png   2048x2048 RGBA card atlas, drawn at 2x the mock's CSS px
  Cards/cards.json  cell map: key -> [x, y, w, h] in atlas px
```

## Fonts

All fonts use AngelCode BMFont text format, the only format Yak2D 1.2.3 reads (`Yak2D.Font/SubFontGenerator.cs`). Each page is white RGBA with coverage in alpha, so `DrawString`'s colour tints it. Each glyph has a 1 px transparent border and offsets that allow for it (`padding=1,1,1,1`). Every subfont has a single page, between 128×128 and 1024×1024. Scales up to ×3 cover the laptop's default window (scale 2.16), maximised (2.53) and fullscreen (2.7) without upscaling text.

| LoadFont name | face | weight | style-guide / mock sizes | baked sizes (×1, ×1.5, ×2, ×2.5, ×3, rounded half up) |
|---|---|---|---|---|
| `pp_sans400` | Noto Sans | 400 | 11 12 13 14 | 11 12 13 14 17 18 20 21 22 24 26 28 30 33 35 36 39 42 |
| `pp_sans600` | Noto Sans | 600 | 11 12 13 14 16 18 20 | 11 12 13 14 16 17 18 20 21 22 24 26 27 28 30 32 33 35 36 39 40 42 45 48 50 54 60 |
| `pp_sans700` | Noto Sans | 700 | 12 18 26 | 12 18 24 26 27 30 36 39 45 52 54 65 78 |
| `pp_mono500` | Noto Sans Mono | 500 | 10 11 12 13 14 | 10 11 12 13 14 15 17 18 20 21 22 24 25 26 28 30 33 35 36 39 42 |
| `pp_mono600` | Noto Sans Mono | 600 | 10 12 13 14 22 28 40 | 10 12 13 14 15 18 20 21 22 24 25 26 28 30 33 35 36 39 40 42 44 55 56 60 66 70 80 84 100 120 |

The size lists are the style guide's Type table plus what the mock's CSS actually uses. The extras are Sans 600 12 (the made-hand line's bold), Mono 500 11 (`kbd` chips), Mono 500/600 10 (the range grid's cells) and Sans 600 18 (the stepper's − / +, 500 in the mock). The mock also uses Sans 500 at 12/13 (segmented buttons, the state switcher), which has no family of its own here: draw it with `pp_sans600`, or ask for a `pp_sans500` bake.

**Characters (110 per subfont):** ASCII 32–126 plus `± · … — ▲ ✕ ■ ▶ ▸ × → ♠ ♥ ♦ ♣` (`▸ ×` added in bc5b694; `make_fonts.py` takes any of these from Symbols 2 only when the main font lacks it).
- Sans takes `▲ ✕ ■ ▶ → ♠ ♥ ♦ ♣` from Noto Sans Symbols 2.
- Mono takes `✕ ♠ ♥ ♦ ♣` from Symbols 2, because Noto Sans Mono has its own `▲ ■ ▶ →`.
- Symbols 2 is sized so the spade's ink height equals the main font's cap height (`H`).
- **The suits are always from Symbols 2, never a fallback font.** On the cards themselves they're the mock's SVG paths (the card atlas below), not font glyphs.

**Mono:** every main-font glyph has the same `xadvance`, the cell, so all digits are identical (`verify.py` checks this). Fallback glyphs that fit within one cell are centred in it. The suits are wider than one cell at most sizes, so they keep their own advance.

**Kerning:** Yak2D reads `kerning` lines and `DrawString` applies them by default (`Drawing.cs`, `useKerningsWhereAvaliable = true`). Sans subfonts carry 87–340 pairs each. These are measured with HarfBuzz (raqm) as the GPOS kerning between every pair of main-font characters, rounded to whole pixels, and only non-zero pairs are kept. Mono has none.

**Metrics:**
- `lineHeight` is the font's ascent plus descent, and `base` is the ascent, which is the same convention as Yak2D's shipped `notosans_*.fnt`.
- Yak2D uses `lineHeight` only for `\n`. The style guide's line heights (13/20 and so on) are layout, which the app does itself.
- `DrawString` puts a line's top edge at `position.Y + 0.5 × size` (y up), and each glyph at `yoffset × size / subfontSize` below that.

**Picking a size:** `FontModel.SubFontAtSize` returns the smallest baked size ≥ the requested size (or the largest if none), and `DrawString` scales it by `requested / baked`.
- Request `styleSize × windowScale`. The window scale runs from 0.9 (1152×720) to 2.0 (2560×1600).
- At ×1 and ×2 the bake is exact. At 1.5 it's exact or rounds by ½ px. Scales in between are downsampled from the next bake up.
- Page textures load with mipmaps (`CreateFontTextureFromFile`, anisotropic sampler).

**Things the app has to do itself** (Yak2D 1.2.3 can't):
- **Letter spacing.** Caps labels use +0.08em (`.cats th` +0.06em), and the headline equity and card ranks use −0.02em. `DrawString` has no tracking, so draw these per character, adding `tracking × size` after each `xadvance` (`verify.py`'s `draw_text` does exactly that).
- **Uppercase.** Caps labels are uppercased in code (`"YOU"`).
- **Missing characters.** These draw as `?`.

### Loading

This is the same pattern the yappy port uses: File assets, relative folders, current directory set to the output folder.

```csharp
// Program.cs: yak2d resolves FontFolder / TextureFolderRootName against the current directory, and File font
// paths go through path.Replace(".", "/"), so keep them relative and dot-free (an absolute path with "net8.0" breaks).
Directory.SetCurrentDirectory(AppContext.BaseDirectory);

// StartupConfig
FontFolder = "Assets/Fonts",
TextureFolderRootName = "Assets",

// load
IFont sans400 = services.Fonts.LoadFont("pp_sans400", AssetSourceEnum.File);   // ImageFormat.PNG is the default
IFont sans600 = services.Fonts.LoadFont("pp_sans600", AssetSourceEnum.File);
IFont sans700 = services.Fonts.LoadFont("pp_sans700", AssetSourceEnum.File);
IFont mono500 = services.Fonts.LoadFont("pp_mono500", AssetSourceEnum.File);
IFont mono600 = services.Fonts.LoadFont("pp_mono600", AssetSourceEnum.File);
ITexture cards = services.Surfaces.LoadTexture("Cards/cards", AssetSourceEnum.File);  // defaults: PNG, anisotropic, mipmaps on
```

How the loader resolves those names (`FontManager.cs:83-92`, `FontLoader.cs:51-58`):
- It searches for `Assets/Fonts/pp_sans400`, and every file under `Assets/Fonts` whose path *contains* that string and `.fnt` becomes a subfont of the font.
- The family names are chosen so that none is a substring of another (`verify.py` checks this). Don't add a family whose name contains an existing one, such as `pp_sans400i`.
- Page PNGs load from the folder part of that path (`Assets/Fonts/`), so the `.fnt` and `.png` files must stay together and flat.

The csproj has to copy the folder to the output, for example:

```xml
<None Include="Assets\**" Exclude="Assets\README.md" CopyToOutputDirectory="PreserveNewest" />
```

## Cards

`Cards/cards.png` is rendered from the mock's own markup: its `<style>` block and the four `<symbol>` suit paths, copied verbatim from `index.html`.
- `tools/make_cards.py` lays every cell out at 2× (CSS `zoom: 2`) and screenshots it twice with headless Firefox, once on black and once on white. It recovers alpha from the pair, so the corners and loose suits are transparent.
- Chromium isn't installed on this machine. Firefox renders the same HTML/SVG, so the cells match the mock pixel for pixel at 2×.

| key | size at 2× (atlas px) | draw at (virtual px) | what |
|---|---|---|---|
| `slot/<r><s>` | 144×200 | 72×100 | slot card face: rank Sans 700 26, small suit 16, big suit 34, 1 px `#D9D4C7` inner edge |
| `deck/<r><s>` | 100×128 | 50×64 | deck cell face: rank Sans 700 18, suit 20. The deck layout differs from the slot face, so it's baked separately instead of scaled |
| `mini/<r><s>`, `mini/q` | 52×40 | 26×20 | equity-block mini cards. `q` is the dashed "?" placeholder |
| `back` | 144×200 | 72×100 | card back. **Not in the mock.** I designed it in its language: the logo violet, a faint face-coloured frame, a white spade |
| `slot_empty`, `slot_empty_hover` | 144×200 | 72×100 | empty slot with the mock's 1.5 px dashed border and "+". This is an extra: the design notes call the dashed border the fiddly part |
| `suit/<s>/<px>` | 2× px | px = 10, 16, 20, 34, 40 | suit glyphs in the deck colours |
| `suitmask/<s>/<px>` | same | same | the same glyphs in white, to tint at draw time |

- `r` is one of `A K Q J T 9 8 7 6 5 4 3 2`, with `T` drawn as "10". `s` is one of `s h d c`.
- The deck layout in the atlas matches the mock's grid: rows ♠ ♥ ♦ ♣, columns A → 2.
- Rects are `[x, y, w, h]` from the top-left corner. Cells are 4 atlas px apart, so mip level 1 still has a 2 px gutter.

**Draw-time states, not art** (design notes):
- *Slot card:* the 2 px drop line is an offset rect at 35% black, drawn under the face. It isn't baked.
- *Deck hover:* lift 2 px, a 2 px `#8B7CFF` outline and the soft shadow sprite.
- *Used deck cell:* a flat `#2B313B` rounded rect (r6). Draw the rank with `pp_sans700` at 18 (−0.02em) and `suitmask/<s>/20` at 5 px from the bottom-right corner, both in the lifted suit colour: ♥ `#FF5C7A`, ♦ `#5B9BFF` and ♣ `#2FD07F` at 55%, ♠ `#C9CED6` at 30%. Add the owner dot. `contact-cards.png` shows this composed from atlas pieces.
- *Off / disabled:* draw at 35% or 40% alpha.

The club symbol shows faint seams where its circles meet the stem at large sizes. That's in the mock's own SVG and is kept as-is.

## Regenerating

You need Python 3 with Pillow (built with raqm), Firefox, and the Fedora packages `google-noto-sans-vf-fonts`, `google-noto-sans-mono-vf-fonts` and `google-noto-sans-symbols-2-fonts`.

```sh
python3 tools/make_fonts.py <out>                    # -> <out>/Fonts/*  (~5 s)
python3 tools/make_cards.py <mock-dir> <out>         # -> <out>/Cards/*  (mock-dir = the a-df5def562cca16d5 folder)
python3 tools/verify.py <out> <mock-dir> <verify>    # parse check + preview-text.png + contact-cards.png
```

- `Fonts/OFL.txt` and `NOTICE` are not generated: keep the committed copies (see Licence).
- Sizes and families are the `FAMILIES` table at the top of `make_fonts.py`. Add a size there and rerun.
- `verify.py` ports Yak2D's `.fnt` parse line by line (`SubFontTools` and `SubFontGenerator`). It fails on anything Yak2D would reject or warn about: missing keys, count mismatches, duplicate ids, a page that's missing or the wrong size, a glyph outside its page, missing required characters, unequal mono digit advances, and a LoadFont prefix that collides with another.

## Licence

The fonts are SIL Open Font License 1.1. `Fonts/OFL.txt` is the OFL 1.1 text with the copyright lines from the fonts' own `name` tables:
- Noto Sans and Noto Sans Mono: Copyright 2022 The Noto Project Authors, latin-greek-cyrillic.
- Noto Sans Symbols 2: Copyright 2022 The Noto Project Authors, symbols.

The Fedora Noto VF and Symbols 2 packages don't ship an `OFL.txt`, so the licence body comes from the identical OFL 1.1 text in Fedora's `google-noto-emoji-fonts`. The baked bitmaps are Modified Versions under the OFL and are named `pp_*`, so they use no Reserved Font Name. `NOTICE` has the attribution line.
