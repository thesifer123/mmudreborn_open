using System.Threading.Tasks;
using mmudreborn.Data.Models;
using mmudreborn.Game;
using mmudreborn.Server;
using mmudreborn.UnitTests.Fakes;
using Xunit;

namespace mmudreborn.UnitTests;

// LOOK at the town square's map sign never waits for a key under the world gate.
public class SignLookTests
{
    [Fact]
    public async Task The_town_map_sign_does_not_wait_for_a_key_under_the_world_gate()
    {
        var client = KeyCountingProxy.Make();
        var db = new InMemoryGameDatabase();
        db.Rooms[(1, 224)] = new Room { MapNumber = 1, RoomNumber = 224, Name = "Town Square", Description = "x", Placed = "796" };
        db.Items[796] = new Item { Number = 796, Name = "large sign", ReadTextBlock = 996 };
        var world = new GameWorld(db, new InMemoryPlayerRepository());
        var player = new Player { Name = "Pookie", CurrentMapNumber = 1, CurrentRoomNumber = 224, Client = client, CurrentHP = 50, MaxHP = 50 };
        client.Player = player;
        world.AddPlayer(player);
        await new CommandParser(client, world, player).ProcessCommand("look large sign");
        Assert.Equal(0, ((KeyCountingProxy)(object)client).Waits);
    }
}

// RecordingGameClient is sealed, so this stands in front of it: it counts the key waits and keeps all text sent.
public class KeyCountingProxy : System.Reflection.DispatchProxy
{
    private readonly RecordingGameClient _inner = new();
    public int Waits { get; private set; }
    public string Text { get; private set; } = "";
    public static IGameClient Make() => Create<IGameClient, KeyCountingProxy>();

    protected override object? Invoke(System.Reflection.MethodInfo? m, object?[]? args)
    {
        if (m!.Name == nameof(IGameClient.ReadKeyAsync)) Waits++;
        if (m.Name is "SendAsync" or "SendLineAsync" && args is { Length: > 0 }) Text += args[0] + "\n";
        return m.Invoke(_inner, args);
    }
}
