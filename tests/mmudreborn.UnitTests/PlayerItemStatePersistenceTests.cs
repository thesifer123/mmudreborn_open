using mmudreborn.Server;
using Xunit;

namespace mmudreborn.UnitTests;

// Item charges and light time survive a restart (Players.ItemState).
public class PlayerItemStatePersistenceTests
{
    private static readonly DateTime Now = new(2026, 12, 9, 2, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Charges_saved_then_restored_onto_fresh_instances()
    {
        var inv = new List<int> { 1046, 55, 1046 };                 // silver emblem, something, a second emblem
        var oldIds = new List<long> { 1, 2, 3 };
        var eq = new Dictionary<string, int> { ["worn-8"] = 700 };
        var eqIds = new Dictionary<string, long> { ["worn-8"] = 4 };
        var live = new Dictionary<long, GameWorld.ItemRuntimeState>
        {
            [1] = new() { RemainingCharges = 1 },                   // one recall used
            [3] = new() { RemainingCharges = 0 },                   // both used
            [4] = new() { RemainingCharges = 5 },
        };
        string json = PlayerItemStatePersistence.Capture(inv, oldIds, eq, eqIds, id => live.GetValueOrDefault(id), Now);
        Assert.NotEqual("", json);

        // after a restart: new instance ids, empty runtime state
        var newIds = new List<long> { 101, 102, 103 };
        var newEqIds = new Dictionary<string, long> { ["worn-8"] = 104 };
        var fresh = new Dictionary<long, GameWorld.ItemRuntimeState>();
        GameWorld.ItemRuntimeState Get(long id) => fresh.TryGetValue(id, out var s) ? s : fresh[id] = new();
        int applied = PlayerItemStatePersistence.Apply(json, inv, newIds, eq, newEqIds, Get);

        Assert.Equal(3, applied);
        Assert.Equal(1, fresh[101].RemainingCharges);
        Assert.Equal(0, fresh[103].RemainingCharges);
        Assert.Equal(5, fresh[104].RemainingCharges);
        Assert.False(fresh.ContainsKey(102));                       // nothing saved for it: stays at the item default
    }

    [Fact]
    public void Entry_for_a_different_item_is_ignored()
    {
        string json = PlayerItemStatePersistence.Capture(new List<int> { 1046 }, new List<long> { 1 },
            new Dictionary<string, int>(), new Dictionary<string, long>(),
            _ => new GameWorld.ItemRuntimeState { RemainingCharges = 0 }, Now);
        var fresh = new Dictionary<long, GameWorld.ItemRuntimeState>();
        int applied = PlayerItemStatePersistence.Apply(json, new List<int> { 999 }, new List<long> { 7 },
            new Dictionary<string, int>(), new Dictionary<string, long>(), id => fresh[id] = new());
        Assert.Equal(0, applied);
    }

    [Fact]
    public void Same_session_state_is_not_overwritten()
    {
        string json = PlayerItemStatePersistence.Capture(new List<int> { 1046 }, new List<long> { 1 },
            new Dictionary<string, int>(), new Dictionary<string, long>(),
            _ => new GameWorld.ItemRuntimeState { RemainingCharges = 2 }, Now);
        var current = new GameWorld.ItemRuntimeState { RemainingCharges = 1 };   // newer, already in memory
        PlayerItemStatePersistence.Apply(json, new List<int> { 1046 }, new List<long> { 9 },
            new Dictionary<string, int>(), new Dictionary<string, long>(), _ => current);
        Assert.Equal(1, current.RemainingCharges);
    }

    [Fact]
    public void Burning_light_is_saved_as_time_left_and_restored_unlit()
    {
        var lit = new GameWorld.ItemRuntimeState { ActiveLightUntilUtc = Now.AddMinutes(10) };
        string json = PlayerItemStatePersistence.Capture(new List<int> { 30 }, new List<long> { 1 },
            new Dictionary<string, int>(), new Dictionary<string, long>(), _ => lit, Now);
        var fresh = new GameWorld.ItemRuntimeState();
        PlayerItemStatePersistence.Apply(json, new List<int> { 30 }, new List<long> { 2 },
            new Dictionary<string, int>(), new Dictionary<string, long>(), _ => fresh);
        Assert.Equal(TimeSpan.FromMinutes(10), fresh.StoredLightRemaining);
    }

    [Fact]
    public void Saving_an_offline_character_keeps_its_loaded_charges()
    {
        var saved = "{\"v\":1,\"inv\":[{\"i\":1046,\"c\":1}],\"eq\":{}}";
        var p = new mmudreborn.Game.Player { Inventory = [1046], ItemState = saved };   // never entered the world: no instance ids
        var before = PlayerItemStatePersistence.RuntimeLookup;
        try
        {
            PlayerItemStatePersistence.RuntimeLookup = _ => null;
            Assert.False(PlayerItemStatePersistence.InPlay(p));
            Assert.Equal(saved, PlayerItemStatePersistence.CaptureForSave(p));
        }
        finally { PlayerItemStatePersistence.RuntimeLookup = before; }
    }

    [Fact]
    public void Nothing_to_save_is_an_empty_string_and_garbage_is_ignored()
    {
        Assert.Equal("", PlayerItemStatePersistence.Capture(new List<int> { 1 }, new List<long> { 1 },
            new Dictionary<string, int>(), new Dictionary<string, long>(), _ => null, Now));
        Assert.Equal(0, PlayerItemStatePersistence.Apply("not json", new List<int> { 1 }, new List<long> { 1 },
            new Dictionary<string, int>(), new Dictionary<string, long>(), _ => new()));
    }
}
