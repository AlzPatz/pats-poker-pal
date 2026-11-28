# Pat's Poker Pal

A Texas Holdem Live Odds Calculator from around 2007-2009.

Updated to use yak2d for rendering.

Given a new simple GUI.

Usage: pick your hand cards, an optional known hand (against you, or as a partner), the
number of random opponents and the board, and it shows your equity, win/tie/lose, the made hand and the
hand-category odds by the river. The original 2009 WinForms app is kept read-only in `legacy/`.

- `src/PatsPokerPal.Engine`: the odds engine (hand ranking, exact enumeration and Monte Carlo).
- `src/PatsPokerPal.App`: the desktop app on [Yak2D](https://www.nuget.org/packages/Yak2D) 1.3.0, drawing the
  approved mock (`docs/ui-mock/`) in a 1280×800 virtual space scaled uniformly to the window (minimum 1152×720).
  Pick cards with the mouse or by typing, switch the known hand and partner mode, set the opponents, and the odds
  run live, restarting by themselves whenever the deal changes.
- `tests/`: xunit tests for both.

## Using the app
Pretty simple really

Click a slot to select it, then click a deck card to place it there; the selection moves on to the next empty slot
(You 1, You 2, Known 1, Known 2 if the known hand is on, Flop 1–3, Turn, River, wrapping). Clicking a used deck card
selects the slot holding it. Hovering a filled slot shows a ✕ that clears it.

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

## Build, run and check

Needs the .NET 10 SDK. Packages restore from the local NuGet cache (no network needed once cached).

```sh
dotnet build src/PatsPokerPal.App
dotnet run --project src/PatsPokerPal.App
```

## Licences

The fonts in `src/PatsPokerPal.App/Assets/Fonts` are baked from Noto Sans, Noto Sans Mono and Noto Sans Symbols 2
(SIL Open Font License 1.1; see `Assets/Fonts/OFL.txt` and `Assets/NOTICE`).
