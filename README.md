# Pat's Poker Pal

[Legacy Code Updated: A Texas Holdem Live Odds Calculator from many moons ago. GUI updated to use yak2d for fun]

AI generated talky below:

A Texas Hold'em odds calculator: pick your hole cards, an optional known hand (against you, or as a partner), the
number of random opponents and the board, and it shows your equity, win/tie/lose, the made hand and the
hand-category odds by the river. It is a modern rewrite of a 2009 WinForms app (kept read-only in `legacy/`).

- `src/PatsPokerPal.Engine`: the odds engine (hand ranking, exact enumeration and Monte Carlo).
- `src/PatsPokerPal.App`: the desktop app on [Yak2D](https://www.nuget.org/packages/Yak2D) 1.3.0, drawing the
  approved mock (`docs/ui-mock/`) in a 1280×800 virtual space scaled uniformly to the window (minimum 1152×720).
  Pick cards with the mouse or by typing, switch the known hand and partner mode, set the opponents, and the odds
  run live, restarting by themselves whenever the deal changes.
- `tests/`: xunit tests for both.

## Using the app

The window opens centred at about 85% of the screen (16:10) and can be resized freely. F11 or Alt+Enter toggles
borderless fullscreen and Esc leaves it. Size, position and maximised state are remembered in `window.json` under
the user's application-data folder (`~/.config/PatsPokerPal/` on Linux, `%APPDATA%\PatsPokerPal\` on Windows); check
mode neither reads nor writes it. On small screens the minimum size shrinks to fit the screen.

Click a slot to select it, then click a deck card to place it there; the selection moves on to the next empty slot
(You 1, You 2, Known 1, Known 2 if the known hand is on, Flop 1–3, Turn, River, wrapping). Clicking a used deck card
selects the slot holding it. Hovering a filled slot shows a ✕ that clears it.

Keys:

| key | does |
|---|---|
| type a card anywhere | `As Kd`, `10h`, `Th`, `qc`, `A♠`: each complete rank + suit goes into the selected slot at once; a used or invalid card is rejected with a red message in the entry field |
| Bksp | deletes the last typed character; otherwise clears a card: the selected slot if it holds one, else the nearest filled slot before it (which it then selects) |
| Ctrl+Bksp | clears the board (flop, turn and river) and selects Flop 1 |
| Shift+Bksp | clears all (also with Ctrl) |
| ← → | move the selection |
| Space | Run / Stop (right after a typed card it is the separator of `As Kd`) |
| + − | opponents, 0 to 9 |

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
dotnet test PatsPokerPal.slnx -p:NuGetAudit=false    # the check
```

## Capture mode (environment keys)

The app reads these keys at start (all of them live in `src/PatsPokerPal.App/Tools/CaptureSettings.cs`):

| key | meaning |
|---|---|
| `PPP_STATE` | Freezes a mock state, `a` to `h` (`docs/ui-mock/design-notes.md`; `g` and `h` play the Tight 10% preset with 25% bluffs, `h` with the range tab open), with no input and no live engine. The engine runs before the first frame: exact states run to completion, Monte Carlo states run seeded on one worker for a fixed hand count, then freeze. Unset (or anything else) runs the live app, starting from state `a`'s empty deal. |
| `PPP_SHOT_DIR` | Directory to save `<dir>/state-<x>.png` of the window after the first full frame (`state-a.png` for the live app). With `PPP_INPUT_SCRIPT` the shot waits until the last scripted tick has run. |
| `PPP_SHOT_EXIT` | `1` exits after the shot is written (only the exact value `1`). |
| `PPP_WINDOW` | Forces the window size, `WxH` (e.g. `1920x1080`), for the scale checks. |
| `PPP_INPUT_SCRIPT` | Replays input in the live app (ignored with `PPP_STATE`), for frame checks. Comma-separated entries `t:click=x/y`, `t:move=x/y` and `t:key=value`, where `t` is the fixed update number (60 per second, the first update is 1) and `x/y` are in the 1280×800 virtual space whatever the window size. `key=` values `Space`, `Bksp`, `CtrlBksp`, `ShiftBksp`, `Left`, `Right`, `Plus`, `Minus` (or `+`, `-`) press that key; any other value is typed, e.g. `key=As`, `key=10h`, `key=A♠`. Malformed entries are ignored. |

Setting `PPP_SHOT_DIR`, `PPP_SHOT_EXIT`, `PPP_WINDOW` or `PPP_INPUT_SCRIPT` is check mode: the window isn't sized
from the monitor and no minimum size is set.

Example: click the You 1 slot, type A♥ K♥, add two opponents (vs 3), and save the frame once tick 90 has run. Live
Monte Carlo numbers differ from run to run; the layout doesn't. To let the engine run longer before the shot, add a
later harmless step such as `600:move=0/0`. A Space straight after a typed card is the card separator, so to pause
after typing send `key=Space` twice.

```sh
cd / && PPP_INPUT_SCRIPT="30:click=72/166,60:key=Ah Kh,90:key=Plus,90:key=Plus" PPP_SHOT_DIR=/tmp/shots PPP_SHOT_EXIT=1 \
  ~/path/to/repo/src/PatsPokerPal.App/bin/Debug/net10.0/PatsPokerPal.App
```

Example: capture state e at 1152×720 and exit (run from `/` to show the app doesn't depend on the current
directory):

```sh
cd / && PPP_STATE=e PPP_WINDOW=1152x720 PPP_SHOT_DIR=/tmp/shots PPP_SHOT_EXIT=1 \
  ~/path/to/repo/src/PatsPokerPal.App/bin/Debug/net10.0/PatsPokerPal.App
```

## Licences

The fonts in `src/PatsPokerPal.App/Assets/Fonts` are baked from Noto Sans, Noto Sans Mono and Noto Sans Symbols 2
(SIL Open Font License 1.1; see `Assets/Fonts/OFL.txt` and `Assets/NOTICE`).
