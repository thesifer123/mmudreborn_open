using System.Text.Json;
using System.Text.Json.Serialization;
using mmudreborn.Game;

namespace mmudreborn.Server;

/// <summary>
/// Item charges and light burn time survive a restart.
///
/// Each carried item's runtime state (remaining charges, stored light time) lives in memory only, keyed by
/// instance ids minted fresh at every login, so a restart used to refill every limited-use item (a gang emblem's 2 uses,
/// wands, potions with charges, lanterns). This saves that state with the player (Players.ItemState) as a list aligned
/// with Inventory and a map keyed like Equipment, and puts it back on the new instances when the player enters the
/// world. Each entry carries the item number, so a stale entry (pack changed outside the game) is ignored, not misapplied.
/// </summary>
public static class PlayerItemStatePersistence
{
    /// <summary>Set by GameWorld: reads the live runtime state for an instance id (null = none yet).</summary>
    public static Func<long, GameWorld.ItemRuntimeState?>? RuntimeLookup { get; set; }

    public sealed class Entry
    {
        [JsonPropertyName("i")] public int ItemId { get; set; }
        [JsonPropertyName("c")] public int? Charges { get; set; }
        [JsonPropertyName("l")] public int? LightSeconds { get; set; }
    }

    public sealed class State
    {
        [JsonPropertyName("v")] public int Version { get; set; } = 1;
        [JsonPropertyName("inv")] public List<Entry?> Inventory { get; set; } = [];
        [JsonPropertyName("eq")] public Dictionary<string, Entry> Equipment { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>The JSON to save for this player: live runtime state when the world has it, else what was loaded.</summary>
    public static string CaptureForSave(Player player)
    {
        var lookup = RuntimeLookup;
        // Only a character whose items are in play has live state to read. An offline character saved by the engine
        // (the daily cleanup at startup does this) has no instance ids yet: keep what was loaded, never wipe it.
        if (lookup == null || !InPlay(player)) return player.ItemState ?? "";
        var json = Capture(player.Inventory, player.InventoryInstanceIds, player.Equipment, player.EquipmentInstanceIds, lookup, DateTime.UtcNow);
        player.ItemState = json;
        return json;
    }

    /// <summary>True when every carried and worn item has an instance id (the player entered the world this session).</summary>
    public static bool InPlay(Player player)
        => player.InventoryInstanceIds.Count == player.Inventory.Count
           && player.Equipment.Keys.All(player.EquipmentInstanceIds.ContainsKey)
           && (player.Inventory.Count > 0 || player.Equipment.Count > 0);

    public static string Capture(IReadOnlyList<int> inventory, IReadOnlyList<long> inventoryIds,
        IReadOnlyDictionary<string, int> equipment, IReadOnlyDictionary<string, long> equipmentIds,
        Func<long, GameWorld.ItemRuntimeState?> lookup, DateTime nowUtc)
    {
        var state = new State();
        bool any = false;
        for (int k = 0; k < inventory.Count; k++)
        {
            var e = k < inventoryIds.Count ? ToEntry(inventory[k], lookup(inventoryIds[k]), nowUtc) : null;
            state.Inventory.Add(e);
            any |= e != null;
        }
        foreach (var (slot, itemId) in equipment)
        {
            if (!equipmentIds.TryGetValue(slot, out var id)) continue;
            var e = ToEntry(itemId, lookup(id), nowUtc);
            if (e != null) { state.Equipment[slot] = e; any = true; }
        }
        return any ? JsonSerializer.Serialize(state) : "";
    }

    private static Entry? ToEntry(int itemId, GameWorld.ItemRuntimeState? rs, DateTime nowUtc)
    {
        if (rs == null) return null;
        int? light = null;
        var remaining = rs.ActiveLightUntilUtc > nowUtc ? rs.ActiveLightUntilUtc - nowUtc : rs.StoredLightRemaining;
        if (remaining > TimeSpan.Zero) light = (int)Math.Ceiling(remaining.TotalSeconds);
        if (rs.RemainingCharges == null && light == null) return null;
        return new Entry { ItemId = itemId, Charges = rs.RemainingCharges, LightSeconds = light };
    }

    /// <summary>
    /// Puts saved state back on the player's (freshly minted) instances. Only fills instances that have no charges yet,
    /// so a same-session relog (whose in-memory state RestorePlayerItemRuntimeState already restored) is never overwritten with older data.
    /// Returns how many entries were applied.
    /// </summary>
    public static int Apply(string? json, IReadOnlyList<int> inventory, IReadOnlyList<long> inventoryIds,
        IReadOnlyDictionary<string, int> equipment, IReadOnlyDictionary<string, long> equipmentIds,
        Func<long, GameWorld.ItemRuntimeState> getOrCreate)
    {
        if (string.IsNullOrWhiteSpace(json)) return 0;
        State? state;
        try { state = JsonSerializer.Deserialize<State>(json); }
        catch (JsonException) { return 0; }
        if (state == null) return 0;
        int applied = 0;
        for (int k = 0; k < state.Inventory.Count && k < inventory.Count && k < inventoryIds.Count; k++)
        {
            var e = state.Inventory[k];
            if (e != null && e.ItemId == inventory[k] && Put(getOrCreate(inventoryIds[k]), e)) applied++;
        }
        foreach (var (slot, e) in state.Equipment)
        {
            if (equipment.TryGetValue(slot, out var itemId) && itemId == e.ItemId
                && equipmentIds.TryGetValue(slot, out var id) && Put(getOrCreate(id), e)) applied++;
        }
        return applied;
    }

    private static bool Put(GameWorld.ItemRuntimeState rs, Entry e)
    {
        bool did = false;
        if (e.Charges != null && rs.RemainingCharges == null) { rs.RemainingCharges = e.Charges; did = true; }
        if (e.LightSeconds is > 0 && rs.StoredLightRemaining <= TimeSpan.Zero && rs.ActiveLightUntilUtc <= DateTime.UtcNow)
        { rs.StoredLightRemaining = TimeSpan.FromSeconds(e.LightSeconds.Value); did = true; }
        return did;
    }
}
