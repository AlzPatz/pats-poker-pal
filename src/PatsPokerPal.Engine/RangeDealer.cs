namespace PatsPokerPal.Engine;

/// <summary>
/// Monte Carlo dealing with an opponent range. Each deal first draws <c>leadCards</c> uniformly (board remainder,
/// then a random player hole), then each opponent in turn: with probability <c>bluff</c> any two of the cards
/// still free; otherwise a uniformly random combo of the range among those whose cards are both still free; when
/// there is none, any two of the free cards, counted as a fallback.
/// </summary>
internal sealed class RangeDealer
{
    /// <summary>Uniform rejection tries before scanning for the available combos.</summary>
    private const int RejectionTries = 8;

    private readonly Card[] _pool;
    private readonly int[] _position = new int[52];
    private readonly int[] _comboA;
    private readonly int[] _comboB;
    private readonly int _leadCards;
    private readonly int _opponents;
    private readonly double _bluff;
    private readonly Random _rng;

    /// <param name="pool">The unknown cards (copied).</param>
    /// <param name="range">The opponents' range; its combos touching cards outside the pool are dropped.</param>
    /// <param name="bluff">Probability 0..1 of dealing any two instead of a range combo.</param>
    public RangeDealer(Card[] pool, Range range, double bluff, int leadCards, int opponents, Random rng)
    {
        ArgumentNullException.ThrowIfNull(pool);
        ArgumentNullException.ThrowIfNull(range);
        ArgumentNullException.ThrowIfNull(rng);
        _pool = (Card[])pool.Clone();
        _leadCards = leadCards;
        _opponents = opponents;
        _bluff = bluff;
        _rng = rng;
        Need = leadCards + 2 * opponents;
        if (Need > _pool.Length)
        {
            throw new ArgumentException("Not enough cards in the pool for the deal.", nameof(pool));
        }

        Array.Fill(_position, -1);
        for (int i = 0; i < _pool.Length; i++)
        {
            _position[_pool[i].Index] = i;
        }

        var a = new List<int>();
        var b = new List<int>();
        foreach (var (c1, c2) in range.Combinations())
        {
            if (_position[c1.Index] >= 0 && _position[c2.Index] >= 0)
            {
                a.Add(c1.Index);
                b.Add(c2.Index);
            }
        }

        _comboA = a.ToArray();
        _comboB = b.ToArray();
    }

    /// <summary>Cards each deal draws: lead cards, then two per opponent.</summary>
    public int Need { get; }

    /// <summary>Range combos left after the cards outside the pool.</summary>
    public int AvailableCombos => _comboA.Length;

    /// <summary>Opponent hands dealt as any two because no range combo was free, over all deals.</summary>
    public long Fallbacks { get; private set; }

    /// <summary>Deals once. Returns the drawn cards (valid until the next deal) and the fallbacks of this deal.</summary>
    public ReadOnlySpan<Card> Deal(out int fallbacks)
    {
        fallbacks = 0;
        int p = 0;
        for (int i = 0; i < _leadCards; i++)
        {
            DrawRandom(ref p);
        }

        for (int o = 0; o < _opponents; o++)
        {
            if (_bluff > 0 && _rng.NextDouble() < _bluff)
            {
                DrawRandom(ref p);
                DrawRandom(ref p);
                continue;
            }

            int combo = PickCombo(p);
            if (combo < 0)
            {
                fallbacks++;
                DrawRandom(ref p);
                DrawRandom(ref p);
                continue;
            }

            Place(_comboA[combo], ref p);
            Place(_comboB[combo], ref p);
        }

        Fallbacks += fallbacks;
        return _pool.AsSpan(0, Need);
    }

    /// <summary>A uniformly random combo whose cards are both at positions &gt;= <paramref name="p"/>, or -1.</summary>
    private int PickCombo(int p)
    {
        int count = _comboA.Length;
        if (count == 0)
        {
            return -1;
        }

        for (int t = 0; t < RejectionTries; t++)
        {
            int k = _rng.Next(count);
            if (_position[_comboA[k]] >= p && _position[_comboB[k]] >= p)
            {
                return k;
            }
        }

        int available = 0;
        for (int k = 0; k < count; k++)
        {
            if (_position[_comboA[k]] >= p && _position[_comboB[k]] >= p)
            {
                available++;
            }
        }

        if (available == 0)
        {
            return -1;
        }

        int pick = _rng.Next(available);
        for (int k = 0; k < count; k++)
        {
            if (_position[_comboA[k]] >= p && _position[_comboB[k]] >= p && pick-- == 0)
            {
                return k;
            }
        }

        return -1;
    }

    /// <summary>Partial Fisher-Yates step: a uniform free card moves to position p.</summary>
    private void DrawRandom(ref int p)
    {
        Swap(p, _rng.Next(p, _pool.Length));
        p++;
    }

    /// <summary>Moves the given free card to position p.</summary>
    private void Place(int cardIndex, ref int p)
    {
        Swap(p, _position[cardIndex]);
        p++;
    }

    private void Swap(int i, int j)
    {
        if (i == j)
        {
            return;
        }

        (_pool[i], _pool[j]) = (_pool[j], _pool[i]);
        _position[_pool[i].Index] = i;
        _position[_pool[j].Index] = j;
    }
}
