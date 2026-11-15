# Pat's Poker Pal: UI style guide

Draft for `docs/ui-style-guide.md`. Status: **proposed** (mock v1, 2026-11-10), awaiting the operator's look review. The full rationale, component sizes and Yak2D notes are in the mock asset's `design-notes.md`; this file holds the rules a build must follow.

## Rules
1. Dark instrument panel: no felt, wood, chips or skeuomorphic table. Cards are the only bright objects.
2. Colour means a person: You = violet `#8B7CFF`, known hand against you = pink `#F472B6`, partner = teal `#2DD4BF`, average random opponent = slate `#94A3B8`. Use the person's colour everywhere that person appears (label swatch, equity block rule, table column, used-card dot). Never use these for decoration.
3. Win / tie / lose = `#3DDC97` / `#F5C451` / `#4A5260`. Lose is grey, never red.
4. Four-colour deck: ♠ `#141821`, ♥ `#E5133A`, ♦ `#0A63F5`, ♣ `#00964A` on face `#F5F3EE`, vivid enough to tell apart at a glance. Used deck cards keep a lighter suit colour.
5. Every live number is Noto Sans Mono (tabular); all other text is Noto Sans. Both OFL 1.1. No other fonts.
6. Caps labels: 11 px, 600, +0.08em, `#6B7482`.
7. 4 px spacing grid; panel radius 12, slot 8, deck cell 6, button 8.
8. Layout lives in a 1280×800 virtual space, scaled uniformly to the window (bands of `bg` when not 16:10); minimum window 1152×720. No reflow.
9. Input left (deal over deck), answer right (equity → hand categories → run stats). Keep this order.
10. With no cards picked, a fully random deal runs (2009 behaviour). Odds start by themselves when the deal is valid and stop when exact. When they can't run, say why in one sentence in the results panel and under the board.
11. Partner mode stays hidden until the known hand is switched on.
12. Keep all the detail; when space is short, shrink row heights, never drop a number.
13. When opponents play a range, always show both equities: "vs any two cards" (true odds) and "vs their range + N% bluffs" (headline). Never hide the true odds.
14. Bluff/range controls use amber for the bluff share and slate for the range, matching the opponent colour.
15. Shadows and glows are faked with offset or larger translucent shapes. No blur.
16. Every probability shows 1 decimal place, rounded half away from zero: headline equity (`82.3%`), win/tie/lose (`Win 82.1%`), the hand-category table and the ± margin. A table value that is non-zero but rounds to 0.0 shows `<0.1`; a true zero shows `0`. The margin reads `±x.x`, `±<0.1` when it rounds to 0.0 but isn't zero, and `±0` when exact and complete. While an exact count is still running its figures are dimmed and show progress (`n%`) instead of a margin. Speed (`0.4M/s`), hand counts and times keep their own formats. (Decision 2ea95b9a; the 2 dp in the mock PNGs is superseded.)
17. Anything that acts is a real button. The clear buttons (Card, Board, All, with their key hints underneath) use the Default button chrome, the same as Stop and "+ Known hand": surface-2 with a 1 px border-strong border, surface-3 on hover, surface with a 1 px bg top line and the content 1 px lower while held, 40% with no hover when there is nothing to clear. They are not ghost buttons. (Decision 9333b1c4, clear-mock v1.)

## Tokens
```
bg #0E1116   bar-bg #0B0E12   surface #161A21   surface-2 #1D222B   surface-3 #262C37
border #2A303B   border-strong #3A4250   row-line #1F242D
text #E8EBF0   text-2 #A3ACB9   text-3 #6B7482
you #8B7CFF   you-hi #A398FF   known #F472B6   partner #2DD4BF   opp #94A3B8
win #3DDC97   tie/warn #F5C451   lose #4A5260   error #E5484D   error-text #FF8A8E
face #F5F3EE   face-edge #D9D4C7   used #2B313B (glyphs: heart #FF5C7A, diamond #5B9BFF, club #2FD07F @ 55%; spade #C9CED6 @ 30%)
spade #141821   heart #E5133A   diamond #0A63F5   club #00964A
alpha: selection glow 18%, most-likely pill 12%, warn fill 10% / border 35%
type scale: 11 12 13 14 16 20 22 26 28 40
```
