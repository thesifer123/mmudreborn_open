using System.Threading.Tasks;
using mmudreborn.Data.Models;
using mmudreborn.Game;
using mmudreborn.Server;
using mmudreborn.UnitTests.Fakes;
using Xunit;

namespace mmudreborn.UnitTests;

// ROB is refused in an arena in normal mode (stock's arena option), not in combat mode.
public class RobArenaModeTests
{
    private const string GuiltLine = "You are overcome with a feeling of guilt and return your hands to your own pockets";

    private static (RecordingGameClient Client, CommandParser Parser) Setup(bool combatMode)
    {
        var db = new InMemoryGameDatabase();
        db.Rooms[(1, 1)] = new Room { MapNumber = 1, RoomNumber = 1, Name = "Arena", Description = "x", RoomType = GameWorld.ArenaRoomType };
        db.Classes[9] = new CharacterClass { Number = 9, Name = "Thief" };
        db.Races[1] = new Race { Number = 1, Name = "Human" };
        var world = new GameWorld(db, new InMemoryPlayerRepository());
        world.SetArenaCombatMode(combatMode);
        var client = new RecordingGameClient();
        var a = Make("Alda", client);
        var b = Make("Brom", new RecordingGameClient());
        world.AddPlayer(a);
        world.AddPlayer(b);
        return (client, new CommandParser(client, world, a));
    }

    private static Player Make(string name, RecordingGameClient client)
    {
        var p = new Player { Name = name, ClassId = 9, RaceId = 1, Level = 30, CurrentMapNumber = 1, CurrentRoomNumber = 1, Client = client, Lives = 3, CurrentHP = 200, MaxHP = 200, WarnOnEvilEnabled = false };
        client.Player = p;
        return p;
    }

    [Fact]
    public async Task Normal_mode_arena_refuses_rob()
    {
        var (client, parser) = Setup(combatMode: false);
        await parser.ProcessCommand("rob brom");
        Assert.Contains(client.Lines, l => l.Contains(GuiltLine));
    }

    [Fact]
    public async Task Combat_mode_arena_allows_rob()
    {
        var (client, parser) = Setup(combatMode: true);
        await parser.ProcessCommand("rob brom");
        Assert.DoesNotContain(client.Lines, l => l.Contains(GuiltLine));
    }
}
