# Pat's Poker Pal: new UI, design notes (mock v1)

Mock: `index.html` (open it; the strip under the 1280×800 frame switches state). PNGs: `png/state-a.png` … `png/state-f.png`.
Odds on screen are real: `sim/odds.py` (output in `sim/states.json`) (Monte Carlo 50–60k deals, or exact enumeration on the flop heads-up and on the river). The hand counts and speeds are what a multi-threaded .NET 8 engine might reach, not measured.

| state | what it shows |
|---|---|
| a | empty start: no cards, so a fully random deal runs (2009 style); You 1 is selected for the first pick |
| b | A♠ A♥ vs 3 random, preflop, running (Monte Carlo, ±0.04) |
| c | K♥ 9♣ on K♦ A♠ 7♥ 4♣ Q♠ vs 2 random: exact, finished, "Final: Pair of Kings (A Q 9 kickers)" |
| d | A♥ K♥ vs known Q♣ Q♠ on J♥ 7♥ 2♣: heads-up, exact over 990 runouts |
| e | partner mode: J♠ J♣ + partner A♦ Q♦ vs 3 random on K♦ 7♦ 3♣: team odds lead |
| f | extra: blocked, "Finish the flop first (2 of 3 cards)" |
| g | A♥ J♦ vs 1 opponent playing a **Tight 10%** range with **25% bluffs**: both equities shown, 63.82% vs any two cards and 47.51% vs their range |
| h | the same deal with the **Opponent range** tab open: the 13×13 grid, presets, combo count |

## Direction

**A dark instrument panel, not a card table.** No felt, no wood, no chips. The old app looked like a poker room; the new one looks like a calculator you trust: a calm dark surface, one accent colour, big tabular numbers that tick while the engine runs, and cards as the only bright objects on screen, so the eye goes to the deal and the answer.

- **Two columns, input left, answer right.** Left: the deal (who holds what, the board) above the deck you pick from. Right: the odds, top to bottom from "the answer" (equity) to "the detail" (hand categories) to "how sure" (hands simulated, method).
- **Colour means a person, not decoration.** Violet is You everywhere: your slots' label, your equity block, your column in the table, the dot on your used cards in the deck. Pink is the known hand against you, teal is a partner, slate is the average random opponent. Win/tie/lose use green/amber/grey; lose is grey, not red, so the panel isn't shouting at you when you're behind.
- **Four-colour deck** (♠ ink, ♥ red, ♦ blue, ♣ green), kept at the operator's call (2026-11-11), with vivid hues so the four suits are easy to tell apart. Used cards in the deck keep their suit colour, lighter on the dark cell, so you can still read which suits are out.
- **Nothing to press to start.** Odds run as soon as the deal is valid and stop by themselves when exact. Run/Stop sits in the top bar for pausing. If the deal isn't valid, the results panel says why in one sentence, and the same sentence shows under the board.
- **Partner mode hides behind the known hand.** Known hand is a switch; once it's on, a two-button choice appears beside its cards: *Against you* (heads-up, default) or *With you* (partner · team). With the known hand off, there's nothing about partners on screen.
- **True odds and realistic odds, side by side** (operator, 2026-11-11). Random opponents can play a **range** (the hands you think they'd hold, given how they're acting) mixed with a **bluff share** (how often they hold any two cards instead). When a range is set, each equity block shows two numbers: *vs any two cards* (the true odds, smaller, on the left) and *vs their range + N% bluffs* (the headline). The win/tie/lose bar and the hand table follow the range number. With **Any two** picked, it's the single-number view from states a–f.
  - **Strip in the Table panel:** "They play" with presets *Any two · Loose 40% · Standard 25% · Tight 10% · Edit ▸*, and a **Bluffing** slider (0–100%, steps of 5). The slider is disabled under Any two. The strip is off in heads-up, since the known hand has fixed cards.
  - **Range editor** is a second tab in the Deck panel (*Deck | Opponent range*): the standard 13×13 grid (pairs on the diagonal, suited above, offsuit below), lit hands in the opponent slate, a combo count and %, presets, and the bluff explanation. Tapping a hand makes the range *Custom*. One range covers all random opponents in v1; per-seat ranges (click a seat pip) can come later without moving anything.
  - **Engine:** two simulations run at once (range+bluff and any two), each on half the threads, hence "2 × 3,120,000" and "Monte Carlo ×2" in the footer. When exact enumeration applies, both are exact. Bluff share: per opponent, per deal, draw from any two cards with probability b, else from the range (minus dead cards).
  - **Presets** in the app come from a precomputed 169-hand preflop equity order. The mock's Loose/Standard come from a rough formula, and Tight is the explicit list `77+ ATs+ KTs+ QJs AJo+ KQo` (128 combos, 9.7%). Odds for g/h are from `sim/ranges.py`.

### Behaviour changes from the 2009 app (flag if unwanted)
1. The empty deal runs fully random, as in 2009 (operator, 2026-11-11). Your hand shows as "? ?" and the made-hand line reads "Random deal". As soon as one card is placed, the normal rules apply (both hole cards needed).
2. Selection after a pick: You 1 → You 2 → (Known 1 → Known 2 if on) → Flop 1-3 → Turn → River, wrapping to the first empty slot. Same order as 2009.
3. Clicking a used card in the deck selects the slot it's in (so you can clear or replace it), instead of doing nothing.
4. Made hand is shown from the flop on ("Now: …") as well as at the river ("Final: …"), with kickers.
5. Equity is the headline number; win/tie/lose sit under it as a bar. "Tie" is any split, equity counts your share of the pot.
6. Team results in partner mode: *win* = the pot goes only to you and/or your partner; *tie* = you share it with a random opponent; *equity* = the team's share of the pot. (Answers open question 3 in the legacy analysis one way; easy to change.)

## Palette

| token | hex | used for |
|---|---|---|
| bg | `#0E1116` | window |
| bar-bg | `#0B0E12` | top bar |
| surface | `#161A21` | panels |
| surface-2 | `#1D222B` | empty slots, inputs, equity blocks, buttons |
| surface-3 | `#262C37` | hover on surface-2 |
| border | `#2A303B` | panel borders, dividers |
| border-strong | `#3A4250` | button borders, dashed empty slots, off switch |
| row-line | `#1F242D` | table row rules |
| text | `#E8EBF0` | primary text, big numbers |
| text-2 | `#A3ACB9` | secondary text |
| text-3 | `#6B7482` | labels, captions, zero values |
| you (accent) | `#8B7CFF` | You, selection ring, primary button |
| you-hi | `#A398FF` | hover on accent |
| known | `#F472B6` | known hand against you |
| partner | `#2DD4BF` | partner |
| opp | `#94A3B8` | average random opponent, opponent pips |
| win | `#3DDC97` | win segment, running dot |
| tie | `#F5C451` | tie segment; also `warn` for "can't run yet" |
| lose | `#4A5260` | lose segment |
| error | `#E5484D` / text `#FF8A8E` | bad typed card |
| card face | `#F5F3EE` | card background |
| card edge | `#D9D4C7` | 1 px inner card outline |
| used card | `#2B313B` | used deck cell; glyphs keep their suit colour, lifted for the dark cell: ♥ `#FF5C7A`, ♦ `#5B9BFF`, ♣ `#2FD07F` at 55%, ♠ `#C9CED6` at 30% |
| ♠ | `#141821` | spades |
| ♥ | `#E5133A` | hearts |
| ♦ | `#0A63F5` | diamonds |
| ♣ | `#00964A` | clubs |

Tints: the selection glow is accent at 18% alpha; the "most likely" cell is the column colour at 12%; the warn box is tie at 10% fill and 35% border.

## Type

Fonts, both **SIL Open Font License 1.1**, same superfamily so they sit together:
- **Noto Sans** (variable, 400-700): all UI text.
- **Noto Sans Mono** (variable, 500-600): every number that updates live, and the typed-card entry. Fixed-width digits mean 63.70 → 63.71 never shifts the layout, and a bitmap/SDF atlas needs only one advance for digits.

Copies are in `fonts/` (see `fonts/FONTS.txt`). Ship upstream's `OFL.txt` beside them.

| role | font | size/line | weight |
|---|---|---|---|
| headline equity | Mono | 40/44 | 600 |
| secondary equity (partner mode: You, Partner) | Mono | 22/28 | 600 |
| opponents count | Mono | 28/36 | 600 |
| card rank, slot | Sans | 26/32 | 700 |
| card rank, deck | Sans | 18/24 | 700 |
| app name, empty-state headline | Sans | 16/20, 20/28 | 600 |
| body, table hand names, buttons | Sans | 13–14/20 | 400–600 |
| table numbers, stats, legend | Mono | 12–14/20 | 500–600 |
| caps label (YOU, FLOP, DECK…) | Sans | 11/16, +0.08em, uppercase | 600 |
| caption | Sans | 11–12/16 | 400 |

Scale: 11 · 12 · 13 · 14 · 16 · 20 · 22 · 26 · 28 · 40.

## Grid and spacing

- 4 px base. Steps: 4, 8, 12, 16, 20, 24.
- Window 1280×800: top bar 56; body padding 16 top, 20 sides, 20 bottom.
- Columns: **left 736**, gap 20, **right 484**. Left stacks the Table panel (≈308 tall) and the Deck panel (≈348), gap 16. Right is one Odds panel the full height (708).
- Panels: radius 12, padding 16, 1 px border.
- Radii: panel 12, slot 8, deck cell 6, button 8, mini card 4, pill/chip 999.
- **Resizing: yes, it scales with the window.** The whole layout lives in a 1280×800 virtual space and scales uniformly to fit, centred, with `bg`-coloured bands on the long side when the window isn't 16:10 (cheap in Yak2D; text stays sharp with SDF fonts). **Minimum window 1152×720** (scale 0.9, smallest text ≈10 px). No reflow: everything just gets bigger or smaller. The mock does the same (resize the browser); `png/scale-1920x1080-state-e.png` and `png/scale-1152x720-state-e.png` show it.

## Components

| component | size | states |
|---|---|---|
| **Slot** (card place) | 72×100, r8, gap 8 | *empty*: surface-2, 1.5 px dashed border-strong, faint "+". *hover*: border text-3, surface-3. *selected*: 2 px accent ring 5 px outside + 4 px glow at 18%, label "next card" in you-hi. *filled*: card face. *filled + hover*: 20 px round ✕ at top-right clears it. *off* (known hand off): 35% opacity, no input |
| **Card face** | slot 72×100 / deck 50×64 / mini 26×20 | rank top-left (Sans 700), small suit under the rank (16 px, slot only), big suit bottom-right (34 px slot, 20 px deck). 1 px inner edge, 2 px drop line at 35% black. "10" spelled out; T accepted when typing |
| **Deck grid** | 13×4 cells of 50×64, gap 4 (698×268) | rows ♠ ♥ ♦ ♣, columns A K Q … 2. *available*: face. *hover*: lift 2 px, 2 px accent outline, soft shadow. *used*: flat `#2B313B`, rank and suit stay in a lighter suit colour (see palette), an 8 px owner dot bottom-left (violet you, pink known, teal partner, white board); click selects its slot. *keyboard focus* (if added later): same as hover |
| **Card entry** | flex × 36, r8, Mono 14 | *idle*: placeholder names the slot it will fill ("Type cards into Flop 3…"). *focus*: accent border + 3 px glow. *bad*: red border + message inline ("K♦ is already in use"). Any key typed anywhere focuses it |
| **Known-hand switch** | 30×18 | off: border-strong track. on: pink track (against) or teal (with) |
| **Against / With segmented** | 112×46 each, stacked, gap 4 | shown only when known hand is on. *on*: border and 12% fill in pink or teal |
| **"+ Known hand" button** | 36 tall | over the ghosted known-hand slots when off; same as the switch |
| **Opponents stepper** | − / + 36×36, count Mono 28 | count 0-9. *disabled* in heads-up: group at 40%, count shows 0, pips empty, caption explains |
| **Seat pips** | 9 × 14 px, gap 6 | filled slate = a random opponent at the table. Click a pip to set the count (click the last one again for 0). Later: per-seat ranges |
| **Buttons** | 36 tall (ghost 32), r8, Sans 13/600 | *primary* accent (Run), *default* surface-2 with a 1 px border-strong border, *ghost* text-2 (the range tab's Done). hover one step lighter; *disabled* 40%. A `kbd` chip shows the key |
| **Clear buttons** | caps "CLEAR" at (480, 274); three 84×36 at y 298, x 480 / 568 / 656 (gap 4) | Default chrome, labelled **Card** / **Board** / **All**, each with a drawn card pictogram (outlines, no glyphs) 6 px left of the label. Plain Mono 11 text-3 key hints centred under each at y 338, no chip: "Bksp", "Ctrl Bksp", "Shift Bksp". *hover*: surface-3, and the filled slots it would clear dim to 35%. *held*: surface fill, a 1 px bg line inside the top edge, content 1 px lower. *disabled* (nothing to clear): button and hint at 40%, no hover or held look, a click does nothing |
| **Status** (top bar) | 8 px dot + text | *Running* green dot + 4 px halo, plus a 2 px green sweep along the bottom of the bar. *Exact · finished* violet dot. *Waiting for cards* amber. *Paused* grey |
| **Mode chip** | 28 tall pill | "**vs 3 random** opponents · Preflop", "**Heads-up** vs known hand · Flop", "**Team** you + partner vs 3 random · Flop", "Flop, incomplete" |
| **Warn line** | 260 wide, ≥32 tall | amber 10% box at (480, 366), 12 px under the clear buttons' key hints: the reason odds can't run |
| **Equity block** | 452 wide; 96 tall (headline) / 80 (secondary) | 3 px left rule in the person's colour; name; mini cards; big equity + "±margin"; "Now/Final: made hand"; win/tie/lose bar 8 px r4; legend in Mono 12 |
| **Stat bar** (W/T/L) | full width × 8 | green, amber, rest grey. Animate width with a 120 ms ease as numbers settle |
| **Hand-category table** | rows 22-30 (fills the panel per mode) | hand name; one column per person (You, Known/Partner, Avg opp.). Value Mono 13 right-aligned, 3 px bar along the cell bottom in the column colour (100% = cell width). *most likely*: bold, coloured, 12% pill. *0*: text-3. tiny: "<0.01". Last row "Most likely" names the category |
| **Run footer** | 3 columns | Hands simulated (or Deals/Runouts enumerated), Speed (or Finished in), Method (Monte Carlo / Exact). Margin is a 95% interval: 1.96 × sd ÷ √n |
| **Range strip** | 704 × 32 | caps "They play"; preset pills 30 tall, *on* = slate border + 16% slate fill; "Edit ▸" opens the range tab. Bluff slider 96 wide: 4 px track, amber fill, 14 px white knob with amber halo; value in Mono amber. *Disabled* (Any two / heads-up): 40% |
| **Two-equity header** | in the equity block | left: "vs any two cards" caption + Mono 20 in text-2 with ±; 1 px divider; right: "vs their range + N% bluffs" caption + the headline number |
| **Deck / Range tabs** | 30 tall segmented | *on* = surface-3 + text. Range tab header: "Tight · 128 combos · 9.7% of hands" + Done |
| **Range grid** | 13×13 cells 36×16, gap 2 | Mono 10. *off*: surface-2 (pairs surface-3), text-3. *on*: slate `#94A3B8` fill, `#0E1116` bold text. *hover*: 1 px text-2 inset. Click toggles; dragging paints (app) |
| **Empty / blocked results** | panel body | ghost spade 40 px, one-sentence reason, a typing hint; the table below at 35% with dashes, so the panel doesn't jump when results arrive |

Range keys (app): **R** toggles the Deck/Range tab; **[ ]** bluff −/+5%.

Keys: type cards anywhere (`As Kd`, `10h`, `qc`, `A♠`); **Bksp** deletes the last typed character, else clears a card (Clear card: the selected slot if it holds one, otherwise the nearest filled slot back through the order, no wrap, which it then selects); **Ctrl+Bksp** clears the board (Flop 1 to River) and selects Flop 1; **Shift+Bksp** (also with Ctrl) clears all; **← →** move the selection; **Space** run/stop; **+ / −** opponents.

## Building it in Yak2D

- **Cards: one generated atlas.** Render 52 faces + 1 back + 4 suit glyphs at 2× (144×200 per face) into a render target once at start-up, from shapes (rounded rect + suit paths) and text, then draw slots, deck cells and mini cards as sprites from it. Used/hover are draw-time tints (used = draw a flat used-colour rect and the glyphs at 28%), not extra sheets. Alternative: bake the atlas offline to PNG and commit it (runs can't write binaries).
- **Suit glyphs** aren't in Noto Sans. Draw them as shapes (four paths are in the mock's `<svg>` symbols: heart, diamond, spade = curves, club = 3 circles + a stem) or bake them into the atlas. Don't rely on a fallback font.
- **Text: SDF fonts.** Two SDF atlases (Noto Sans at 400/600/700 → three, or one variable instance per weight; Noto Sans Mono 500/600). SDF keeps 11 px caps and 40 px numbers sharp at any window scale. Bake glyphs for ASCII plus ♠♥♦♣ ± · … — ▲ ✕ ■ ▶.
- **Rounded rects, dashed borders and rings.** Rounded rects and rings are fine as Yak2D shapes or a 9-slice sprite. The dashed empty-slot border is the fiddly one: make it a 9-slice sprite with the dash baked in, or draw short line segments. The selection glow is a second, larger rounded rect at 18% alpha, not a blur.
- **Shadows**: only two, both fake: the card's 2 px drop line (an offset dark rect) and the deck-hover shadow (one soft 9-slice sprite). No blur passes.
- **Live numbers**: the engine runs on worker threads and the UI reads a snapshot each frame. Redraw the numbers at most ~10×/s (snap to the snapshot) so they're readable while running; the bars can tween every frame.
- **Hit-testing** is plain rectangles: 9 slots, 52 deck cells (cell = (x−x0)/54, (y−y0)/68), the ✕ on a hovered slot, the pips, buttons.
- **Text entry**: Yak2D gives key events; the entry needs its own caret, a text buffer, and placing each card as soon as a rank+suit pair is complete.
- **Animation budget**: card place = 120 ms scale 0.9→1 and fade; deck hover lift 80 ms; running sweep line in the top bar; bar widths ease 120 ms. All simple tweens.
- **Resizing**: see Grid. Laying out in virtual 1280×800 keeps every size in these notes literal.
