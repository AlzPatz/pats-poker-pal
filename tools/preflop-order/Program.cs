using PatsPokerPal.Engine;
const string R = "AKQJT98765432";
var rows = new List<(string name, int combos, double eq, double margin)>();
for (int i = 0; i < 13; i++)
for (int j = i; j < 13; j++)
foreach (var suited in i == j ? new[] { false } : new[] { true, false })
{
    string a = R[i] + "s", b = R[j] + (suited ? "s" : "h");
    string name = i == j ? $"{R[i]}{R[j]}" : $"{R[i]}{R[j]}{(suited ? "s" : "o")}";
    int combos = i == j ? 6 : suited ? 4 : 12;
    var setup = new SimulationSetup { PlayerHole = Card.ParseMany($"{a} {b}").ToArray(), RandomOpponents = 1 };
    using var e = new OddsEngine(setup, seed: 1234 + rows.Count, workerCount: 8);
    e.Start(600_000); await e.Completion;
    var o = e.Snapshot().Player.Outcome!;
    rows.Add((name, combos, o.EquityPercent, o.EquityMarginPercent));
}
var sorted = rows.OrderByDescending(r => r.eq).ToList();
Console.WriteLine("# Pat's Poker Pal: the 169 preflop starting hands, strongest first.");
Console.WriteLine("# Order = equity vs 1 random hand (heads-up, to the river), Monte Carlo 600,000 deals each with PatsPokerPal.Engine (seeded).");
Console.WriteLine("# Columns: rank<TAB>hand<TAB>combos<TAB>equity%<TAB>margin95%<TAB>cumulative%  (cumulative = share of the 1326 combos up to and including this hand)");
int cum = 0; int k = 0;
foreach (var r in sorted) { cum += r.combos; k++; Console.WriteLine($"{k}\t{r.name}\t{r.combos}\t{r.eq:F2}\t{r.margin:F2}\t{100.0 * cum / 1326:F2}"); }
