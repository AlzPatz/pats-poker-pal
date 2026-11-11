# Legacy: Pat's Poker Pal (WinForms, Dec 2009)

The original C# WinForms poker odds app, kept as a reference for the Yak2D rewrite. **This is for reference only.** It isn't built, no checks run against it, and it shouldn't be edited.

## Where it came from

- **Source:** `~/Documents/old_code/old_code/Coding/OldCode/other/Programming/PatsPokerPalLite`. Five other places in that tree hold identical copies.
- **Date:** the poker code was finished by 11 Feb 2009. The last edit was to `Program.cs` on 2009-12-20 19:15, which made the app start on the poker form. The shipped `Executables/PatsPokerPal.exe` was linked in the same minute, and every name in its metadata appears in this source.
- **Toolchain:** C# Express 2008 (ToolsVersion 3.5), targeting .NET Framework 3.5 (CLR 2.0). The namespace is `PatsPokerPal`.
- **`Images/`:** the 10 images `frmPPP` loads at run time (`frmPPP.cs:358-389`), copied unchanged from the original `bin/Debug/Images/`.

These are the 2009 original files with only the Suit Shoot hooks removed and swear words in comments masked with asterisks (14 comment lines in frmPPP.cs and PokerHandRanker.cs, e.g. `s**t`; no code changed). The edits are listed below. Every other file is a byte-for-byte copy, and the edited files keep their original line endings (CRLF) and encoding (UTF-8 with BOM).

A 2018 copy also exists (`drop_box/PatsPokerPalLite - Music Version`). Its poker files are byte-identical to these. It differs only in a newer Suit Shoot, a VS2017 project upgrade, and starting in the game. It adds nothing for the poker side.

## Suit Shoot removed

Suit Shoot, a small shooter game, lived in the same assembly. It has its own reference copy in the suit-shoot project.

### Files left out

- `frmSuitShoot.cs`, `frmSuitShoot.Designer.cs`, `frmSuitShoot.resx`: the game form.
- `HighScoreTable.cs`, `FlashingTextDisplay.cs`: used only by the game.
- `HScore.ppp`: the game's high-score save file.

### Lines deleted from the kept files

No other changes were made: nothing was reformatted, and the deleted lines were not replaced with anything.

- **`frmPPP.cs`:**
  - The game fields: the `//Game is Open` comment, `public bool gameOpen` (never used), the `//Game form` comment, `public frmSuitShoot frmGame;`, and the blank line after them.
  - The whole `btnGame_Click` method, which opened `frmSuitShoot`, and the blank line after it.
- **`frmPPP.Designer.cs`:**
  - the `btnGame` (the "SuitShoot!" button) construction line
  - its `// btnGame` property block
  - its `this.Controls.Add(this.btnGame);` line
  - its `private System.Windows.Forms.Button btnGame;` field
- **`Program.cs`:** the commented-out `//Application.Run(new frmSuitShoot());` line.
- **`PatsPokerPalLite.csproj`:** the `Compile` entries for `FlashingTextDisplay.cs`, `frmSuitShoot.cs`, `frmSuitShoot.Designer.cs` and `HighScoreTable.cs`, and the `EmbeddedResource` entry for `frmSuitShoot.resx`.

`FastRandom.cs`, a third-party fast random number generator, is kept because the poker form uses it too.

## Also left out

- **Build output:** `bin/` and `obj/`.
- **IDE state:** `PatsPokerPalLite.suo` and `PatsPokerPalLite/PatsPokerPalLite.csproj.user`.
- **Unused images:** the other 238 files under `bin/Debug/Images`, which are game art and working files that `frmPPP` doesn't load.

## Known path issue (left as is)

The project file (`<None Include="bin\Debug\Images\CheckCross2.png" />`) and `Properties/Resources.resx` (the `CheckCross2` entry) both point at `..\bin\Debug\Images\CheckCross2.png`. That path was the original layout. In this copy the image is at `Images/CheckCross2.png`.
