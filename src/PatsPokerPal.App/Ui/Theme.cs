namespace PatsPokerPal.App.Ui;

/// <summary>A straight-alpha colour, components 0..1. Converted to a Yak2D colour only in the painter.</summary>
public readonly record struct Rgba(float R, float G, float B, float A)
{
    public static Rgba Hex(string hex, float alpha = 1f)
    {
        string h = hex.TrimStart('#');
        int v = Convert.ToInt32(h, 16);
        return new Rgba(((v >> 16) & 0xFF) / 255f, ((v >> 8) & 0xFF) / 255f, (v & 0xFF) / 255f, alpha);
    }

    public Rgba WithAlpha(float alpha) => this with { A = alpha };

    public Rgba Fade(float opacity) => this with { A = A * opacity };
}

/// <summary>Font families baked in Assets/Fonts (LoadFont names).</summary>
public static class FontNames
{
    public const string Sans400 = "pp_sans400";
    public const string Sans600 = "pp_sans600";
    public const string Sans700 = "pp_sans700";
    public const string Mono500 = "pp_mono500";
    public const string Mono600 = "pp_mono600";

    public static readonly string[] All = [Sans400, Sans600, Sans700, Mono500, Mono600];
}

/// <summary>A text role: family, CSS size and line height (virtual px), letter spacing in em, uppercase.</summary>
public sealed record TextStyle(string Family, float Size, float LineHeight, float TrackingEm = 0, bool Upper = false);

/// <summary>Palette tokens, alphas and type roles from docs/ui-style-guide.md and the mock's CSS.</summary>
public static class Theme
{
    // ---- palette ----
    public static readonly Rgba Bg = Rgba.Hex("#0E1116");
    public static readonly Rgba BarBg = Rgba.Hex("#0B0E12");
    public static readonly Rgba Surface = Rgba.Hex("#161A21");
    public static readonly Rgba Surface2 = Rgba.Hex("#1D222B");
    public static readonly Rgba Surface3 = Rgba.Hex("#262C37");
    public static readonly Rgba Border = Rgba.Hex("#2A303B");
    public static readonly Rgba BorderStrong = Rgba.Hex("#3A4250");
    public static readonly Rgba RowLine = Rgba.Hex("#1F242D");
    public static readonly Rgba Text = Rgba.Hex("#E8EBF0");
    public static readonly Rgba Text2 = Rgba.Hex("#A3ACB9");
    public static readonly Rgba Text3 = Rgba.Hex("#6B7482");
    public static readonly Rgba You = Rgba.Hex("#8B7CFF");
    public static readonly Rgba YouHi = Rgba.Hex("#A398FF");
    public static readonly Rgba Known = Rgba.Hex("#F472B6");
    public static readonly Rgba Partner = Rgba.Hex("#2DD4BF");
    public static readonly Rgba Opp = Rgba.Hex("#94A3B8");
    public static readonly Rgba Win = Rgba.Hex("#3DDC97");
    public static readonly Rgba Tie = Rgba.Hex("#F5C451");
    public static readonly Rgba Warn = Tie;
    public static readonly Rgba Lose = Rgba.Hex("#4A5260");
    public static readonly Rgba Error = Rgba.Hex("#E5484D");
    public static readonly Rgba ErrorText = Rgba.Hex("#FF8A8E");
    public static readonly Rgba Face = Rgba.Hex("#F5F3EE");
    public static readonly Rgba FaceEdge = Rgba.Hex("#D9D4C7");
    public static readonly Rgba Used = Rgba.Hex("#2B313B");
    public static readonly Rgba White = Rgba.Hex("#FFFFFF");
    public static readonly Rgba Black = Rgba.Hex("#000000");

    /// <summary>Owner dot for board cards on used deck cells.</summary>
    public static readonly Rgba BoardOwner = Rgba.Hex("#E8EBF0");

    // Used deck cell glyphs: lifted suit colours (♠ ♥ ♦ ♣ order) and their alphas.
    public static readonly Rgba UsedSpade = Rgba.Hex("#C9CED6", 0.30f);
    public static readonly Rgba UsedHeart = Rgba.Hex("#FF5C7A", 0.55f);
    public static readonly Rgba UsedDiamond = Rgba.Hex("#5B9BFF", 0.55f);
    public static readonly Rgba UsedClub = Rgba.Hex("#2FD07F", 0.55f);

    // ---- alphas ----
    public const float SelectionGlowAlpha = 0.18f;
    public const float MostLikelyPillAlpha = 0.12f;
    public const float WarnFillAlpha = 0.10f;
    public const float WarnBorderAlpha = 0.35f;
    public const float OffAlpha = 0.35f;
    public const float DisabledAlpha = 0.40f;
    public const float DropLineAlpha = 0.35f;
    public const float CategoryBarAlpha = 0.75f;
    public const float SegmentOnAlpha = 0.12f;
    public const float PillOnAlpha = 0.16f;
    public const float RunningHaloAlpha = 0.18f;
    public const float GhostTableAlpha = 0.35f;

    // ---- type roles (family, size/line, tracking) ----
    public const float CapsTracking = 0.08f;
    public const float TableHeadTracking = 0.06f;
    public const float TightTracking = -0.02f;

    public static readonly TextStyle Caps = new(FontNames.Sans600, 11, 16, CapsTracking, Upper: true);
    public static readonly TextStyle TableHead = new(FontNames.Sans600, 11, 16, TableHeadTracking, Upper: true);
    public static readonly TextStyle AppName = new(FontNames.Sans600, 16, 20);
    public static readonly TextStyle Caption12 = new(FontNames.Sans400, 12, 20);
    public static readonly TextStyle Caption12Tight = new(FontNames.Sans400, 12, 16);
    public static readonly TextStyle Caption12Bold = new(FontNames.Sans600, 12, 20);
    public static readonly TextStyle Caption11 = new(FontNames.Sans400, 11, 14);
    public static readonly TextStyle Body13 = new(FontNames.Sans400, 13, 20);
    public static readonly TextStyle Body13Line16 = new(FontNames.Sans400, 13, 16);
    public static readonly TextStyle Button13 = new(FontNames.Sans600, 13, 20);
    public static readonly TextStyle Button13Line16 = new(FontNames.Sans600, 13, 16);
    public static readonly TextStyle Medium12 = new(FontNames.Sans600, 12, 16);
    public static readonly TextStyle EqName = new(FontNames.Sans600, 14, 20);
    public static readonly TextStyle MadeBold = new(FontNames.Sans600, 12, 16);
    public static readonly TextStyle Made = new(FontNames.Sans400, 12, 16);
    public static readonly TextStyle Kbd = new(FontNames.Mono500, 11, 16);
    public static readonly TextStyle Headline = new(FontNames.Mono600, 40, 44, TightTracking);
    public static readonly TextStyle Secondary = new(FontNames.Mono600, 22, 28);
    public static readonly TextStyle Margin = new(FontNames.Mono500, 13, 16);
    public static readonly TextStyle Legend = new(FontNames.Mono500, 12, 16);
    public static readonly TextStyle LegendLabel = new(FontNames.Sans400, 12, 16);
    public static readonly TextStyle Count = new(FontNames.Mono600, 28, 36);
    public static readonly TextStyle Stepper = new(FontNames.Sans600, 18, 18);
    public static readonly TextStyle CellValue = new(FontNames.Mono500, 13, 0);
    public static readonly TextStyle CellValueTop = new(FontNames.Mono600, 13, 0);
    public static readonly TextStyle CellName = new(FontNames.Sans400, 13, 0);
    public static readonly TextStyle LikelyValue = new(FontNames.Sans600, 12, 26);
    public static readonly TextStyle FooterKey = new(FontNames.Sans400, 11, 14);
    public static readonly TextStyle FooterValue = new(FontNames.Mono600, 14, 20);
    public static readonly TextStyle FooterMethod = new(FontNames.Sans600, 14, 20);
    public static readonly TextStyle Entry = new(FontNames.Mono500, 14, 20);
    public static readonly TextStyle EmptyBig = new(FontNames.Sans600, 20, 28);
    public static readonly TextStyle Hint = new(FontNames.Sans400, 13, 20);
    public static readonly TextStyle HintMono = new(FontNames.Mono500, 13, 20);
    public static readonly TextStyle SlotLabel = new(FontNames.Sans400, 11, 16);
    public static readonly TextStyle UsedRank = new(FontNames.Sans700, 18, 24, TightTracking);
    public static readonly TextStyle Bluff = new(FontNames.Mono600, 13, 20);

    // Dual equity (index.html .alt / .k / .av) and the range editor (.rc, .rcount, .rnote, .pbtn). The mock's
    // weight 500 Sans has no bake; Sans 600 stands in, as elsewhere (Assets/README.md).
    public static readonly TextStyle AltCaption = new(FontNames.Sans600, 11, 14);
    public static readonly TextStyle AltValue = new(FontNames.Mono600, 20, 26);
    public static readonly TextStyle RangeCell = new(FontNames.Mono500, 10, 16);
    public static readonly TextStyle RangeCellOn = new(FontNames.Mono600, 10, 16);
    public static readonly TextStyle RangeCount = new(FontNames.Mono600, 13, 18);
    public static readonly TextStyle RangeNote = new(FontNames.Sans400, 11, 15);
    public static readonly TextStyle RangeNoteBold = new(FontNames.Sans600, 11, 15);
    public static readonly TextStyle RangePresetPercent = new(FontNames.Mono500, 11, 14);
}
