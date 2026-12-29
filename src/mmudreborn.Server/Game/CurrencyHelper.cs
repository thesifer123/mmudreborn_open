namespace mmudreborn.Game;

public static class CurrencyHelper
{
    public const int CopperPerSilver = 10;
    public const int CopperPerGold = 100;
    public const int CopperPerPlatinum = 10000;
    public const int CopperPerRunic = 1000000;

    // The top coin's name. Stock lets the sysop name it (option USRCURNM, "Name for user defined
    // currency"), e.g. "dragon crowns"; unset it is "runic coins". SYSOP CONFIGURE USRCURNM sets it. "runic" is still
    // taken as a typed coin word, along with the name's first word ("dragon") and the whole name.
    public const string StockTopCoinMany = "runic coins";
    public const int TopCoinNameMaxLength = 28;   // stock's limit
    public static string TopCoinMany { get; private set; } = StockTopCoinMany;
    public static string TopCoinOne { get; private set; } = "runic coin";
    public static string TopCoinWord { get; private set; } = "runic";
    public static bool TopCoinIsStock => TopCoinMany == StockTopCoinMany;

    /// <summary>Sets the top coin's plural name; empty or null puts back stock's "runic coins".</summary>
    public static void SetTopCoinName(string? plural)
    {
        string many = string.Join(' ', (plural ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries));
        if (many.Length == 0) many = StockTopCoinMany;
        TopCoinMany = many;
        TopCoinOne = many.Length > 1 && many.EndsWith('s') ? many[..^1] : many;
        TopCoinWord = many.Split(' ')[0];
    }

    /// <summary>"1 dragon crown" / "5 dragon crowns": the top coin's name for a count.</summary>
    public static string TopCoin(long count) => count == 1 ? TopCoinOne : TopCoinMany;

    /// <summary>Where stock prints the bare metal ("5 runic"): "runic" when unnamed, else the named coin for the count.</summary>
    public static string TopCoinBare(long count) => TopCoinIsStock ? "runic" : TopCoin(count);

    /// <summary>A typed word that names the top coin: a prefix of "runic"/"runics" or of the name's first word
    /// (and its plural), or the whole singular / plural name.</summary>
    public static bool IsTopCoinWord(string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return false;
        string w = input.Trim();
        if (w.Equals(TopCoinOne, StringComparison.OrdinalIgnoreCase) || w.Equals(TopCoinMany, StringComparison.OrdinalIgnoreCase))
            return true;
        if (w.Contains(' ')) return false;
        return "runics".StartsWith(w, StringComparison.OrdinalIgnoreCase)
            || (TopCoinWord + "s").StartsWith(w, StringComparison.OrdinalIgnoreCase);
    }

    public static long ToCopper(long runic, long platinum, long gold, long silver, long copper)
    {
        return (runic * CopperPerRunic)
             + (platinum * CopperPerPlatinum)
             + (gold * CopperPerGold)
             + (silver * CopperPerSilver)
             + copper;
    }

    public static long ToCopper(Game.Player player)
    {
        return ToCopper(player.Runic, player.Platinum, player.Gold, player.Silver, player.Copper);
    }

    public static void SetFromCopper(Game.Player player, long totalCopper)
    {
        long remaining = Math.Max(0, totalCopper);

        player.Runic = (int)(remaining / CopperPerRunic);
        remaining %= CopperPerRunic;

        player.Platinum = (int)(remaining / CopperPerPlatinum);
        remaining %= CopperPerPlatinum;

        player.Gold = (int)(remaining / CopperPerGold);
        remaining %= CopperPerGold;

        player.Silver = (int)(remaining / CopperPerSilver);
        remaining %= CopperPerSilver;

        player.Copper = (int)remaining;
    }

    public static void Normalize(Game.Player player)
    {
        SetFromCopper(player, ToCopper(player));
    }
}