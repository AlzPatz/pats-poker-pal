# Pat's Poker Pal

A Texas Holdem Live Odds Calculator from around 2007-2009, updated to use yak2d for rendering and given a new simple
GUI. The original 2009 WinForms app is kept read-only in `legacy/`.

Pick your hand cards, an optional known hand (against you, or as a partner), the number of random opponents and the
board, and it shows your equity, win/tie/lose, the made hand and the hand-category odds by the river.

- `src/PatsPokerPal.Engine`: the odds engine (hand ranking, exact enumeration and Monte Carlo).
- `src/PatsPokerPal.App`: the desktop app on [Yak2D](https://www.nuget.org/packages/Yak2D) 1.3.0, drawing the
  approved mock (`docs/ui-mock/`) in a 1280×800 virtual space scaled uniformly to the window (minimum 1152×720).
- `tests/`: xunit tests for both.

## Using the app
Pretty simple really

Click a slot to select it, then click a deck card to place it there; the selection moves on to the next empty slot
(You 1, You 2, Known 1, Known 2 if the known hand is on, Flop 1–3, Turn, River, wrapping). Clicking a used deck card
selects the slot holding it. Hovering a filled slot shows a ✕ that clears it. Cards can also be typed.

The Clear buttons under the slots:
- **Card** (Bksp): steps back like backspace, clearing the nearest filled slot back from the selected one.
- **Board** (Ctrl+Bksp): clears the flop, turn and river and selects Flop 1.
- **All** (Shift+Bksp): clears every slot.

Hovering a Clear button dims the cards it would clear. A button with nothing to clear is greyed out.

The odds start whenever the deal is valid and restart on any change; exact cases finish by themselves and show
"Exact". When the deal can't run, the odds panel says why.

Opponent ranges: the "They play" strip picks the hands the random opponents hold (Any two, Loose 40%, Standard 25%,
Tight 10%), and the Bluffing slider sets how often each of them holds any two cards instead (0 to 100% in steps
of 5; off under Any two). The whole strip is off in heads-up, where the known hand has fixed cards. Edit ▶ (or the
Opponent range tab above the deck) opens the 13×13 hand grid: click a hand to add or remove it, or hold the button
and drag to paint several (the first hand decides add or remove); the range becomes Custom. Done goes back to the
deck. With a range set, each equity block shows two numbers: "vs any two cards" (the true odds) and "vs their range
+ N% bluffs" (the headline, which the bar, legend and table follow), and the footer counts both runs ("2 × …",
"Monte Carlo ×2"). The odds restart on every preset, hand or bluff change.

Window: F11 or Alt+Enter toggles borderless fullscreen and Esc leaves it. The window remembers its size and
position (and whether it was maximised) between runs.

## Screenshots

<table>
  <tr>
    <td><img src="docs/screenshots/preflop.png" alt="Preflop"><br>Pocket aces vs 3 random opponents, preflop, Monte Carlo running</td>
    <td><img src="docs/screenshots/full-board.png" alt="Full board"><br>Full board (K♥ 9♣ on K A 7 4 Q), exact result vs 2 opponents</td>
  </tr>
  <tr>
    <td><img src="docs/screenshots/heads-up.png" alt="Heads-up"><br>Heads-up against a known hand on the flop, both equities, exact</td>
    <td><img src="docs/screenshots/partner.png" alt="Partner mode"><br>Partner mode: you and a partner as a team vs 3 random</td>
  </tr>
  <tr>
    <td><img src="docs/screenshots/range-editor.png" alt="Range editor"><br>Opponent range editor: Tight 10% with 25% bluffs, the 13×13 grid</td>
    <td></td>
  </tr>
</table>

## Build, run and check

Needs the .NET 10 SDK. Packages restore from the local NuGet cache (no network needed once cached).

```sh
dotnet build src/PatsPokerPal.App
dotnet run --project src/PatsPokerPal.App
dotnet test PatsPokerPal.slnx
```

For checks and captures the app reads these environment variables: `PPP_STATE` (mock state a–h), `PPP_SHOT_DIR`
(save `state-<x>.png` there after the first full frame), `PPP_SHOT_EXIT` (`1` exits after the shot), `PPP_WINDOW`
(fixed window size `WxH`, e.g. `1152x720`) and `PPP_INPUT_SCRIPT` (scripted input for the live app, e.g.
`t:click=x/y,t:move=x/y,t:key=As`). The window placement is not saved while any of them is set.

## Licence

The code is MIT; see [`LICENSE`](LICENSE).

The fonts in `src/PatsPokerPal.App/Assets/Fonts` are baked from Noto Sans, Noto Sans Mono and Noto Sans Symbols 2
(SIL Open Font License 1.1; see `Assets/Fonts/OFL.txt` and `Assets/NOTICE`).

`legacy/` is the original 2009 code, kept for reference under the same licence, except `FastRandom.cs` (Colin Green,
2005), which keeps its author's notice.
