# Pat's Poker Pal

A Texas Hold'em odds calculator: pick your hole cards, an optional known hand (against you, or as a partner), the
number of random opponents and the board, and it shows your equity, win/tie/lose, the made hand and the
hand-category odds by the river. It is a modern rewrite of a 2009 WinForms app (kept read-only in `legacy/`).

- `src/PatsPokerPal.Engine`: the odds engine (hand ranking, exact enumeration and Monte Carlo).
- `src/PatsPokerPal.App`: the desktop app on [Yak2D](https://www.nuget.org/packages/Yak2D) 1.2.3, drawing the
  approved mock (`docs/ui-mock/`) in a 1280×800 virtual space scaled uniformly to the window (minimum 1152×720).
  This version draws the mock's states from real engine results; mouse and keyboard input come later.
- `tests/`: xunit tests for both.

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
| `PPP_STATE` | Mock state to show, `a` to `f` (`docs/ui-mock/design-notes.md`). The engine runs before the first frame: exact states run to completion, Monte Carlo states run seeded on one worker for a fixed hand count, then freeze. Unset or anything else shows state `a`. |
| `PPP_SHOT_DIR` | Directory to save `<dir>/state-<x>.png` of the window after the first full frame. |
| `PPP_SHOT_EXIT` | `1` exits after the shot is written (only the exact value `1`). |
| `PPP_WINDOW` | Forces the window size, `WxH` (e.g. `1920x1080`), for the scale checks. |

Setting `PPP_SHOT_DIR`, `PPP_SHOT_EXIT` or `PPP_WINDOW` is check mode: the window isn't sized from the monitor
and no minimum size is set.

Example: capture state e at 1152×720 and exit (run from `/` to show the app doesn't depend on the current
directory):

```sh
cd / && PPP_STATE=e PPP_WINDOW=1152x720 PPP_SHOT_DIR=/tmp/shots PPP_SHOT_EXIT=1 \
  ~/path/to/repo/src/PatsPokerPal.App/bin/Debug/net10.0/PatsPokerPal.App
```

## Licences

The fonts in `src/PatsPokerPal.App/Assets/Fonts` are baked from Noto Sans, Noto Sans Mono and Noto Sans Symbols 2
(SIL Open Font License 1.1; see `Assets/Fonts/OFL.txt` and `Assets/NOTICE`).
