using mmudreborn.Game;

namespace mmudreborn.Server;

// The daily cleanup's coin sweep (non-stock, off by default). Stock has the same two options, but only its offline
// utility reads them; its nightly cleanup never sweeps coins.
//   COINSWP  sweep coins of this type and lower   NONE / COPPER / SILVER / GOLD / PLATINUM
//   GCOINSW  sweep gang houses too                YES / NO (stock's own default is NO)
// Each cleanup, before dropped coins are hidden, the dropped coins of that type and every cheaper one are taken off
// every floor, visible and hidden. A room's own placed coins are part of the world and stay. NONE (the default)
// sweeps nothing, so the cleanup only hides the night's coins as before.
public partial class GameWorld
{
    public const int CleanupCoinSweepDefault = 0;               // NONE
    public const bool CleanupCoinSweepGangHousesDefault = false;  // NO

    /// <summary>0 none, 1 copper, 2 silver, 3 gold, 4 platinum.</summary>
    public int CleanupCoinSweep { get; private set; } = CleanupCoinSweepDefault;
    public bool CleanupCoinSweepGangHouses { get; private set; } = CleanupCoinSweepGangHousesDefault;

    public static readonly string[] CleanupCoinSweepNames = ["NONE", "COPPER", "SILVER", "GOLD", "PLATINUM"];

    private void LoadCleanupCoinSweepSettings()
    {
        CleanupCoinSweep = Math.Clamp(PlayerRepo.GetServerSettingInt("COINSWP", CleanupCoinSweepDefault), 0, 4);
        CleanupCoinSweepGangHouses = PlayerRepo.GetServerSettingInt("GCOINSW", CleanupCoinSweepGangHousesDefault ? 1 : 0) != 0;
    }

    public void SetCleanupCoinSweep(int level)
    {
        CleanupCoinSweep = Math.Clamp(level, 0, 4);
        PlayerRepo.SetServerSettingInt("COINSWP", CleanupCoinSweep);
    }

    public void SetCleanupCoinSweepGangHouses(bool on)
    {
        CleanupCoinSweepGangHouses = on;
        PlayerRepo.SetServerSettingInt("GCOINSW", on ? 1 : 0);
    }

    /// <summary>Returns the number of coins swept.</summary>
    private long SweepCleanupCoins()
    {
        int level = CleanupCoinSweep;
        if (level <= 0) return 0;

        long swept = 0;
        foreach (var key in _roomGroundCurrency.Keys.ToList())
        {
            var room = GetRoom(key.Map, key.Room);
            if (!CleanupCoinSweepGangHouses && room != null && (room.GangHouseId != 0 || room.IsGangHouse))
                continue;

            var placed = GroundCurrencyStacks.FromCopperNormalized(room == null ? 0 : Math.Max(0, room.GroundCurrency));

            // A player may take or drop coins here at the same moment: write only over the pile we read.
            for (int attempt = 0; attempt < 8; attempt++)
            {
                if (!_roomGroundCurrency.TryGetValue(key, out var cur)) break;

                var kept = cur.Visible.Min(placed);
                var removed = new long[5];
                var newVisible = kept.Add(SweepCoinStacks(cur.Visible.Subtract(kept), level, removed));
                var newHidden = SweepCoinStacks(cur.Hidden, level, removed);
                if (newVisible == cur.Visible && newHidden == cur.Hidden) break;

                bool empty = newVisible.IsEmpty && newHidden.IsEmpty;
                bool written = empty
                    ? _roomGroundCurrency.TryRemove(new KeyValuePair<(int Map, int Room), (GroundCurrencyStacks, GroundCurrencyStacks)>(key, cur))
                    : _roomGroundCurrency.TryUpdate(key, (newVisible, newHidden), cur);
                if (!written) continue;

                swept += removed.Sum();
                break;
            }
        }

        if (swept > 0)
            PersistRoomGroundState();
        return swept;
    }

    /// <summary>Clears the coins at or below the level; returns what is left and adds what went to `removed`
    /// (index 0 top coin, 1 platinum, 2 gold, 3 silver, 4 copper).</summary>
    private static GroundCurrencyStacks SweepCoinStacks(GroundCurrencyStacks s, int level, long[] removed)
    {
        long[] c = [s.Runic, s.Platinum, s.Gold, s.Silver, s.Copper];
        for (int j = 0; j < 5; j++)
        {
            int rank = 5 - j;   // copper 1 .. platinum 4, top coin 5
            if (rank > level || c[j] <= 0) continue;
            removed[j] += c[j];
            c[j] = 0;
        }
        return new GroundCurrencyStacks(c[0], c[1], c[2], c[3], c[4]);
    }
}
