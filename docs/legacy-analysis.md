# Pat's Poker Pal (legacy, Dec 2009): what it does

Source: `legacy/PatsPokerPalLite/PatsPokerPalLite/` (read-only). Paths below are relative to that folder. .NET Framework 3.5 WinForms (`PatsPokerPalLite.csproj:13`). `Program.cs` runs `frmPPP`. The Suit Shoot launch (`Application.Run(new frmSuitShoot())`) is commented out there.

> **Line numbers** below refer to the original 2009 files. The copy in `legacy/` has the Suit Shoot hooks removed (see `legacy/README.md`), so in `frmPPP.cs` lines after 26 sit 5 lower and lines after 3158 sit 26 lower; `frmPPP.Designer.cs`, `Program.cs` and the `.csproj` shift likewise. The Suit Shoot files cited here (frmSuitShoot.*, HighScoreTable.cs, FlashingTextDisplay.cs) are not in this repo.

**Scope (per operator):** the UI is being redesigned from scratch. Only the poker logic carries over, so §1 lists features (requirements), not layout.

**How this was checked:** I ported `PokerHandRanker`'s table build to Python and compared it with an independent poker comparator over all 7,462 rank classes, then checked every one of HandNamer's 7,462 strings. The scripts are in `docs/legacy-tools/` beside this file (`ranker.py`, `check_order.py`, `check_names.py`, `bugs.py`). The engine bugs in §4 come from reading the code and were confirmed with concrete hands run through that port.

---

## 1. Features the old UI exposed (requirements, not design)

### What the user can set
- **Nine card slots**, picked from a 52-card grid: the player's 2 hole cards, a second known hand's 2 hole cards, flop ×3, turn and river (`frmPPP.cs:326-334`, slot map `CardArray[0..8]`: 0-1 second hand, 2-3 player, 4-6 flop, 7 turn, 8 river; see `RunOddsSetup` `frmPPP.cs:3007-3032`).
  - Click a slot to select it (`frmPPP.cs:1013-1077`). Click a card in the grid to put it in the selected slot (`frmPPP.cs:552-604`). A card that is already used can't be picked again (`frmPPP.cs:561`). Putting a card in an occupied slot releases the old one (`frmPPP.cs:564-573`).
  - After a pick, selection moves to the next empty slot: the player's cards first, then the second hand's, then the board in order (`UpdateSelectedCard`, `frmPPP.cs:795-925`).
  - **Clear Card** empties the selected slot (`frmPPP.cs:928-1008`). **Clear All** empties every slot and replays the deck shuffle animation (`frmPPP.cs:742-792`, `PackFlipShuffle` `frmPPP.cs:3306-3360`).
  - Hovering the grid highlights the card under the mouse. Used cards are drawn greyed (`frmPPP.cs:452-549`, `1766-1769`).
- **"Second player" toggle** (`picIsSecondPlayerCheck`, `frmPPP.cs:3179-3262`): turns on the second known hand (slots 0-1). Toggling it either way clears those two cards.
- **"Accomplice" toggle** (`picIsAccompCheck`, `frmPPP.cs:3264-3281`): only visible while the second player is on (`frmPPP.cs:1272-1311`). On means the second hand is on your side (a team) and there are also unknown opponents. Off means heads-up against the second hand.
- **Number of unknown opponents**, 0-9 (`numNumberOpponents`; clamped to 9 at `frmPPP.cs:1091`, forced to ≥1 in accomplice mode at `frmPPP.cs:2268`). It is disabled in heads-up (`frmPPP.cs:1289`).
- **Continuous calculation toggle** (`pictureBox11`, `frmPPP.cs:3283-3304`). On: the simulation runs whenever the inputs are valid. Off: a **Calculate/Halt** button starts and stops it (`btnContCalc`, `frmPPP.cs:1096-1111`, `1163-1183`).
- **SuitShoot!** button opens the mini-game in a separate window, at most one open at a time (`btnGame_Click`, `frmPPP.cs:3158-3177`). It is out of scope.

There are no other settings: no iteration count, no seed, no precision setting. The decimal-places value is fixed at 2 (`frmPPP.cs:35`). Each simulation step runs for 100 ms (`frmPPP.cs:33`).

### The four modes (derived, not chosen directly; `CalculateGameState` `frmPPP.cs:2259-2292`)
| mode | when | what's simulated |
|---|---|---|
| LOAN ("NO OPPONENT") | no second player, 0 opponents | only the player's hand-type distribution, no win/lose |
| SINGLE | no second player, ≥1 opponent | player vs N random hands |
| HEADSUP | second player on, accomplice off | player vs one known hand, no random opponents |
| ACCOMPLICE | second player on, accomplice on | player + known partner vs N random hands |

### Stage gating (`CalculateTopStageAndCompleteness`, `frmPPP.cs:2295-2385`)
The highest stage that has any card in it (hands, flop, turn, river) is the "top stage". Odds run only when every stage up to it is complete; otherwise the window shows "No - Incomplete Stages" (`frmPPP.cs:1149-1151`). For example, you can't set the turn without the full flop. Once the second player is on, the "hands" stage needs all four hole cards (`frmPPP.cs:2314-2318`). With no cards at all, the whole deal is random. Changing any input resets all counts (`boolSTATEJUSTCHANGED` → `RunOddsSetup` `frmPPP.cs:1132-1158`, `2947-3037`).

### What it shows
- **Hand-type probabilities** (9 categories: SF, 4K, FH, FL, ST, 3K, 2P, 1P, HC), each as a % with 2 dp, in three columns: player, second hand, and "opponent" (the average per random opponent) (`UpdateFormLabels` `frmPPP.cs:1817-1898`). A column shows `n/a` when it doesn't apply.
- **Most likely hand** per column: the category with the highest %, as "Pair @ 43.10%" (`CalculateTopHandTypes` `frmPPP.cs:3375-…`, shown at `1829`, `1849`, `1882`). At the river the player and second hand instead get the exact hand name from HandNamer (`frmPPP.cs:2021-2098`).
- **Win / Draw / Lose %** for the player (`frmPPP.cs:1904-1945`) and for the second hand (`frmPPP.cs:1976-2018`). In accomplice mode there is also a **team** Win / Draw / Lose (`frmPPP.cs:1949-1972`). Which of these boxes are visible depends on the mode (`MakeWinLoseDrawBoxesShow` `frmPPP.cs:2109-2197`).
- **Status**: hands simulated so far (`#,##0`), hands per second, whether it is calculating, and a mode/stage line such as "SINGLE PLAYER: FLOP" (`frmPPP.cs:1148`, `1791-1807`).
- The window title changes to "MAX INTEGER SIZE RECHED" if the hand count reaches int.MaxValue (`frmPPP.cs:1188-1191`).

Card art (kept for reference; not needed by a redesign): `Images/PackDark|Light|Grey.bmp` are 430×185 sheets of 13 columns (A,2,…,K) × 4 rows (♠,♥,♣,♦), with a 33 px horizontal and 46 px vertical pitch for 34×47 cells (`frmPPP.cs:497`, `1383-1391`). Dark is normal, Light is hover, Grey is in use. The `Boring Back of Card*.png` files are 34×47 backs. `CheckTick/CheckCross2.png` are the 15×15 toggles. `CheckThree/CheckFour.png` are loaded nowhere (commented out at `frmPPP.cs:388-394`).

---

## 2. Inputs and flow (engine view)

- **Game:** Texas Hold'em only. Each player's 7 cards are 2 hole cards plus 5 shared board cards (`frmPPP.cs:2531-2538`, `2660-2665`).
- **Card encoding:**
  - In the UI: rank 0-12 means 2..A and suit 0-3 means ♠♥♣♦ (`frmPPP.cs:1637-1703`). "No card" is rank 13, with suit 4 or 5 used inconsistently (`frmPPP.cs:333`, `754`, `950`).
  - In the engine: rank 2-14, suit 0-3 (`+2` at `frmPPP.cs:3010`, `2468`).
- **Main loop:**
  - A hand-rolled game loop on the UI thread with `Application.DoEvents()`, started from the form's `Shown` event (`frmPPP.cs:3362-3373`, `1119-1361`).
  - Each pass: if anything changed, it recomputes mode and stage and resets counters. If calculating, it simulates for about 100 ms (`RunStepCalculation`), then recomputes percentages (`CalculateHandOdds`) and refreshes the labels.
  - There are no threads and no background worker.
- **Iterations:** unbounded. It runs until halted or until an input changes, capped at int.MaxValue hands (`frmPPP.cs:1188`, `2403`).

---

## 3. The odds engine (`RunStepCalculation`, `frmPPP.cs:2389-2941`)

**Method:** plain Monte Carlo, with no exact enumeration even when only one or two cards remain. The code comment says an exact turn/river calculator was planned but never written (`frmPPP.cs:157`).

**Setup** (`RunOddsSetup`, `frmPPP.cs:2947-3037`):
- Zeroes the counters.
- Copies the "used" grid into a working `boolCardsUsedProbability[13,4]`.
- Pre-loads the known cards into `Player7Cards` (slots 2-8), `OppAccomp7Cards` (slots 0,1 then 4-8) and `Opp7Cards`.

**One iteration:**
1. `CardToStartFrom` = 0 / 2 / 5 / 6 / 7 for stage NONE / HANDS / FLOP / TURN / RIVER (`frmPPP.cs:2412-2437`).
2. Player's 7 cards. Indices below `CardToStartFrom` are known and are just marked used. The rest are drawn by **rejection sampling**: pick rank `RND.Next(0,13)` and suit `RND.Next(0,4)`, and retry while the card is used (`frmPPP.cs:2459-2471`). Board cards are dealt as part of the player's hand (indices 2-6).
3. HEADSUP/ACCOMPLICE: the second hand's hole cards are random at stage NONE, otherwise known. Its indices 2-6 are copied from the player's board (`frmPPP.cs:2623-2670`).
4. SINGLE/ACCOMPLICE: for each of N opponents, board = player's indices 2-6, plus 2 random hole cards. Each opponent's rank is added to `OppHandCounts`, and the best (lowest) rank is kept as `highRank` (`frmPPP.cs:2529-2572`).
5. **Scoring** (lower rank = better):
   - SINGLE: Win if player < best opponent, Draw if equal, else Lose (`frmPPP.cs:2577-2582`).
   - HEADSUP: the same against the known hand (`frmPPP.cs:2689-2694`).
   - ACCOMPLICE: a 3-way decision tree with an extra "draw-win" bucket (`[3]`) for when player and partner tie for the best hand (`frmPPP.cs:2846-2921`). This has a bug; see B2.
6. Every drawn card is released (`frmPPP.cs:2484`, `2585-2587`, `2697-2701`, `2924-2930`).

**Ties/splits:** a tie is one "Draw" however many hands split. There is no pot-equity weighting: a 3-way split counts the same as a 2-way one. Win% is "strictly best against every opponent".

**Reported numbers** (`CalculateHandOdds`, `frmPPP.cs:3044-3141`):
- Per-category % = count / handCount. The 9 category bands are hard-coded rank ranges (`frmPPP.cs:3079-3087`).
- Opponent category % divides by `handCount × N`, so it describes the average single opponent, not the best one (`frmPPP.cs:3128-3138`).
- W/D/L % = result / handCount, rounded and shown with 2 dp; exactly 100.0 is shown as "100%" (`frmPPP.cs:1916-1926`).

**Sanity check:** a Python replica of the SINGLE logic gives AA vs 1 random hand preflop W/D/L = 84.9 / 0.6 / 14.5 %, which matches published equity (≈85.2 / 0.5). The sampling is unbiased; rejection sampling against an occupancy grid is correct.

**FastRandom** (`FastRandom.cs`):
- Colin Green's 2005 drop-in `System.Random` replacement (header `FastRandom.cs:5-39`).
- Algorithm: Marsaglia xorshift128 (`t = x^(x<<11); x=y; y=z; z=w; w = w^(w>>19) ^ t^(t>>8)`, `FastRandom.cs:107-109`). Fixed y, z, w constants; seed goes into x (`FastRandom.cs:45`, `78-87`). Period 2^128−1.
- Seeded from `Environment.TickCount` (`FastRandom.cs:57`, used at `frmPPP.cs:214`), so runs are not reproducible.
- `Next(lo,hi)` scales a 31-bit value by a double (`FastRandom.cs:163`), which is fine for ranges of 13 and 4.
- It is third-party code and the file has no licence text; see Q4.

**Performance notes:** each 7-card evaluation tries all 21 five-card subsets (`PokerHandRanker.cs:138-233`), each a prime product plus a table lookup. Per iteration that is (1 + known + N) × 21 lookups into a 418 MB table, so it is cache-hostile.

---

## 4. Hand ranking and bugs

### PokerHandRanker (`PokerHandRanker.cs`)
- **Representation:** the Cactus Kev prime idea (credited at `PokerHandRanker.cs:14`). Ranks 2..A map to primes 2..41 (`PokerHandRanker.cs:37-51`). The product of the 5 primes is unique for each multiset of ranks.
- **Tables:** built eagerly in the constructor and indexed **directly by the product**, with no hashing (`PokerHandRanker.cs:54-55`, `75-100`).
  - `NonSuitedHandRanks` has 41⁴·37+1 = 104,553,158 ints, about **418 MB**.
  - `FlushHandRanks` has 41·37·31·29·23+1 = 31,367,010 ints, about **125 MB**.
  - That is ~543 MB at startup, with all but 7,462 entries zero. It is also filled with a redundant explicit zeroing loop (`PokerHandRanker.cs:83-94`).
- **Rank scale:** 1 (royal flush) .. 7462 (7-5-4-3-2 high), lower is better (`PokerHandRanker.cs:61-71`). Bands: SF 1-10, 4K 11-166, FH 167-322, FL 323-1599, ST 1600-1609, 3K 1610-2467, 2P 2468-3325, 1P 3326-6185, HC 6186-7462.
- **Build:** nested descending loops per category, with a running counter (`PokerHandRanker.cs:377-663`). Flush table: straight flushes, then the 1,277 non-straight distinct-rank sets (`PokerHandRanker.cs:670-765`). The wheel is a special case at the bottom of the straights: non-suited 1609 (`PokerHandRanker.cs:489-490`), flush 10 (`PokerHandRanker.cs:721-722`).
- **7-card evaluation:** `CalculateHandRank` tries all 21 ways to drop 2 of the 7 cards (the "moving hole" loop) and takes the minimum (`PokerHandRanker.cs:280-368`). The overload that also returns the best five cards and the flush suit (`PokerHandRanker.cs:113-273`) is **never called** by the form.
- **Verdict: correct.**
  - All 7,462 classes come out in strictly correct poker order, the tables are fully populated, and there are no collisions (`docs/legacy-tools/check_order.py`).
  - Hands checked:
    - Wheel `A♥2♣3♦4♠5♥K♣Q♦` → 1609 "Five-High Straight". Adding a 6 → 1608 "Six-High Straight".
    - Steel wheel `A♥2♥3♥4♥5♥` → 10 "Five-High Straight Flush".
    - Flush beats straight: `2♥5♥9♥J♥K♥T♠Q♦` → 980 "King-High Flush", not the K-high straight.
    - Kickers: Q♥J♣ beats Q♠T♣ on A♦K♣8♥7♠2♦ (6187 < 6195).
    - Board-plays split: Q3 vs Q4 on the same board both give 6209.
  - Behaviour note: suits are only compared within one 5-card subset, which is right. There are no suit tie-breaks, also right.

### HandNamer (`HandNamer.cs`)
- A 7,462-case `switch` (`HandNamer.cs:17-7491`) that returns strings like `" Pair of Kings"`, `" Two Pair - Aces and Kings"`, `" Three of a Kind - Queens"`, `" Full House  Aces Full over Kings"` (two spaces), `" King-High Flush"`, `" Royal Flush"`. Every string has a leading space; the form calls `.Trim()`.
- Pairs, flushes and high cards are named without kickers. Straights and high cards use "X-High".
- **Verdict: all 7,462 names match the ranker's classes exactly** (`docs/legacy-tools/check_names.py`, 0 mismatches). It can be generated from a ~20-line function instead of 7.5k lines.

### Suspected / confirmed bugs (all in `frmPPP.cs`, none in the ranker)
| # | bug | hand / setup that shows it | where |
|---|---|---|---|
| B1 | **River "most likely hand" scans only ranks 0-7262**, but 7-card hands reach rank 7414. For a weak high-card hand, every count sits above 7262, so the label shows **"Unrecognized Hand - You should never see this! @ 0.00%"**. | Player 9♣8♦, board 7♥5♠4♣3♦2♥ (any mode, all 5 board cards set) → rank 7414 "Nine-High". Any river hand of J-T-6-5-3 high or worse fails. | `2032`, `2042`, `2057`, `2084`. The debug dump has the same bound at `3151`. |
| B2 | **ACCOMPLICE scoring: when the player ties the best opponent but the accomplice beats both**, it records player Draw / accomplice **Lose** / opponents Draw. It should be accomplice Win. | Board 2♣7♦9♥J♠K♦; player A♥3♣ (A-high, 6239); accomplice K♥K♣ (trip kings, 1698); one opponent holds A♠4♦ (A-high, 6239). | `2875-2884` (the `tempPRank == highRank && tempPRank != tempORank` branch never checks `tempORank < tempPRank`) |
| B3 | **Team Draw double-counts 3-way ties.** In the "all draw" branch both `PlayerResults[1]` and `OppAccompResults[1]` are incremented, and Team Draw = P[1]+A[1]. Team Lose = total − teamWin − that sum, so it goes negative. | ACCOMPLICE, board A♠K♠Q♠J♠T♠ (royal flush on board): every hand ties → Team Draw **200%**, Team Lose **−100%**. | `1957-1962` with `2885-2891` |
| B4 | **Overflow crash after long runs with many opponents**: `(int)(handCount * numNumberOpponents.Value)` is a decimal→int cast. It throws `OverflowException` once the product passes int.MaxValue. | SINGLE with 9 opponents, continuous calc, after 238,609,295 hands (minutes of running) → unhandled exception on the UI thread. | `3128` |
| B5 | **SINGLE mode at the river: the opponent "most likely" box shows `n/a`.** The river branch requires `chkSecondAccomp`, which is always false without a second player. | Player + full board, 3 opponents → opponent column has %s but most-likely is "n/a". | `2073`, `2095` |
| B6 | **Most-likely tie text**: if two categories have exactly the same %, the label shows "Top Hands Tied in Percentage @ 101.00%". The sentinel 101 is printed as a percentage. | Most likely early in a run, while the counts are small and two categories can be exactly equal (e.g. 1 hand each after 2 hands). It becomes rare after many hands. Not reproduced: reasoned from the strict `>` comparisons. | `3487-3491`, shown at `1829` |
| B7 | **Ties are not equity.** A 2-way and a 5-way split count the same; there is no split-pot share. This is a design limit, not a crash, but it differs from standard equity calculators. | AA vs 8 opponents: Draw% counts any split. | `2577-2582`, `2846-2921` |
| B8 | Minor: the "all cards set" check tests `CardArray[0,0]` twice (copy-paste; harmless). No-card suit is 4 in some places, 5 in others. The second "Opp" W/D/L labels show the accomplice's results; the unknown opponents' own W/D/L (`OppResults`) is only used inside Team Lose. | — | `861`; `333` vs `754`/`950`; `1976-2018` |
| B9 | Memory: ~543 MB of lookup tables, rebuilt at every launch (§4). This is not a correctness bug, but it's the main thing not to port as-is. | — | `PokerHandRanker.cs:54-100` |

---

## 5. Port notes: what moves, what stays

### Pure logic (moves to a .NET 8 class library almost verbatim, plus tests)
- `PokerHandRanker.cs`: no UI dependencies. Keep the algorithm and rank scale (1..7462, lower better), but **swap the direct-indexed 543 MB arrays** for one of:
  - a `Dictionary<int,ushort>` or perfect hash over the 7,462 products;
  - the standard Cactus Kev / two-plus-two style tables;
  - building the 7,462-entry table at static init.

  The public API should become `Rank Evaluate(ReadOnlySpan<Card> sevenCards)` instead of `ref int[,]` plumbing.
- `HandNamer.cs`: replace the switch with a generated name function. Pin today's strings with a test that compares all 7,462 names (the `docs/legacy-tools/names.tsv` dump is the golden file).
- `FastRandom.cs`: portable as-is. Either keep it behind an `IRandom` so tests can seed it, or use `System.Random(seed)` (xoshiro in .NET 6+). Licence: see Q4.

### Engine code living in the form (extract from `frmPPP.cs`)
| concern | form code | becomes |
|---|---|---|
| mode derivation | `CalculateGameState` `2259-2292` | `SimulationSetup` record: player hole, optional second hand, `IsTeam`, opponents 0-9, board 0-5 → mode |
| stage validity | `CalculateTopStageAndCompleteness` `2295-2385` | `Validate()` that returns the reason it's not runnable |
| setup | `RunOddsSetup` `2947-3037` | engine `Reset(setup)` |
| simulation | `RunStepCalculation` `2389-2941` (4 near-copies of the deal loop) | one deal routine (shared board + K known hands + N random hands, partial deck shuffle instead of rejection sampling) and one scorer. Fix B2/B3 here and add equity if Q2 says so |
| aggregation | `CalculateHandOdds` `3044-3141`, `CalculateTopHandTypes` `3375-3766` (390 lines of if/else) | `SimulationResult`: counts per rank, per category, W/D/L per seat, team, hands, hands/sec. "Most likely" = argmax; ties handled explicitly (B6) |
| river exact names | `UpdateFormLabels` `2021-2098` | `result.ExactHand` when no unknown cards remain (fixes B1, B5) |
| card/text helpers | `ConvertSuitNumberToText` / `ConvertRankNumberToText` `1637-1703` | a `Card` struct with `ToString()` |
| loop/timing | `MainControlLoop` `1119-1361` (UI-thread busy loop with DoEvents) | engine runs batches on a worker (`Task`/thread, one RNG per thread, merge counts). The UI polls a snapshot each frame. Use `long` counters (no int.MaxValue cap, fixes B4) |

### WinForms-bound (drop; a redesign replaces it)
GDI+ blitting of card sheet cells into PictureBoxes (`frmPPP.cs:452-549`, `607-737`, `1705-1771`), the border PictureBoxes (`1396-1634`), the shuffle animation (`3306-3360`), image check-boxes, label formatting, and the SuitShoot launcher.

### What Yak2D will need
- **Text:** many numeric labels updating every frame, so a bitmap or SDF font.
- **Sprites:** the card sheet as a texture atlas, 13×4 cells. The pitch (33×46) is smaller than the cell size (34×47) because neighbouring cards share a 1 px border, so take UVs from the pitch. Also card backs and hover/used tints, which can be shader tints instead of three sheets. The `.bmp` sheets should be converted to PNG with alpha. Note from desk memory: runs can't create binary files, so do any conversion outside a run or commit it first.
- **Mouse picking:** hit-testing the 52-card grid and the 9 slots (the old code divides the picture box into 13×4 equal cells, `frmPPP.cs:1375-1393`), plus hover state.
- **A frame loop that doesn't block on the simulation**: background engine plus per-frame snapshot.

### Suggested tests for the library
- All 7,462 classes ordered (port `check_order.py`).
- Named hands: wheel, steel wheel, flush > straight, kicker order, board-plays split.
- HandNamer golden file.
- Seeded Monte Carlo within tolerance of known equities (AA vs 1 ≈ 85.2/0.5/14.3; AKs vs QQ etc.).
- Exact-river regressions for B1 and B5.
- Accomplice/team scoring tables for B2 and B3.

---

## Open questions for the operator
1. **Exact vs Monte Carlo:** should the rewrite enumerate exactly when that is cheap (turn/river, heads-up), as the 2009 comment planned (`frmPPP.cs:157`), and use Monte Carlo only preflop and on the flop with many opponents?
2. **Ties:** keep "Draw = any tie", or report split-pot **equity** (a share of the pot) the way modern calculators do? Or show both?
3. **Accomplice/team mode:** keep it? It's the most unusual feature, and the old app's maths for it was wrong (B2, B3). If kept, should "team win" mean either of you wins outright, or any share of the pot?
4. **FastRandom licence:** it's Colin Green's 2005 code with no licence text in the file. Keep it, or switch to `System.Random` (seedable, fast in .NET 8)? Do you want a fixed seed for reproducible results?
5. **Unknown hands with partial info:** the old app needs both of the second hand's hole cards or none, and opponents are always fully random. Do you want ranges or one known card in the rewrite?
6. **Stop condition:** keep the endless run with a Calculate/Halt toggle, or add a target (N hands, or stop when the error margin is below X%)? Should results show a confidence interval?
7. **Hand names:** keep the existing strings (no kickers, "Full House  Aces Full over Kings" with two spaces), or improve them (kickers, tidy spacing)?
