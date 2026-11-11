# preflop-order

Regenerates `src/PatsPokerPal.Engine/Data/preflop-order.tsv` (the 169 starting hands ordered by equity vs 1 random hand, used for range presets).

    dotnet run -c Release --project tools/preflop-order > src/PatsPokerPal.Engine/Data/preflop-order.tsv

Not part of PatsPokerPal.slnx.
