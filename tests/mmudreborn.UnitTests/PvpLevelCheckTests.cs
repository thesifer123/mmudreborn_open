using System.Threading.Tasks;
using mmudreborn.Data.Models;
using mmudreborn.Game;
using mmudreborn.Server;
using mmudreborn.UnitTests.Fakes;
using Xunit;

namespace mmudreborn.UnitTests;

// Stock's PvP level check, shared by attacks, spells and ROB, and the arena in normal mode, which skips it.
public class PvpLevelCheckTests
{
    private static (GameWorld World, Player A, Player B, RecordingGameClient Client, CommandParser Parser) Setup(
        int levelA = 30, int levelB = 32, int range = 9, int roomType = 0)
    {
        var db = new InMemoryGameDatabase();
        db.Rooms[(1, 1)] = new Room { MapNumber = 1, RoomNumber = 1, Name = "Field", Description = "x", RoomType = roomType };
        db.Classes[9] = new CharacterClass { Number = 9, Name = "Bard", MageryType = 4, MageryLvl = 3, CombatLvl = 5 };
        db.Races[1] = new Race { Number = 1, Name = "Human" };
        var world = new GameWorld(db, new InMemoryPlayerRepository());
        world.SetPvpLevelRange(range);
        var client = new RecordingGameClient();
        var a = Make("Alda", levelA, client);
        var b = Make("Brom", levelB, new RecordingGameClient());
        world.AddPlayer(a);
        world.AddPlayer(b);
        return (world, a, b, client, new CommandParser(client, world, a));
    }

    private static Player Make(string name, int level, RecordingGameClient client)
    {
        var p = new Player { Name = name, ClassId = 9, RaceId = 1, Level = level, CurrentMapNumber = 1, CurrentRoomNumber = 1, Client = client, Lives = 3, CurrentHP = 200, MaxHP = 200, WarnOnEvilEnabled = false };
        client.Player = p;
        return p;
    }

    [Theory]
    [InlineData(30, 39, 0, false, 9, true)]
    [InlineData(30, 40, 0, false, 9, false)]
    [InlineData(40, 30, 0, false, 9, false)]
    [InlineData(3, 4, 0, false, 9, false)]      // under level 4, either side
    [InlineData(4, 3, 0, false, 9, false)]
    [InlineData(3, 4, 0, true, 9, false)]       // even to strike back
    [InlineData(30, 80, 0, true, 9, true)]      // striking back
    [InlineData(30, 80, 210, false, 9, true)]   // a Fiend
    [InlineData(30, 80, 209, false, 9, false)]
    [InlineData(30, 30, 300, true, -1, false)]  // -1: nobody, outside an arena
    [InlineData(30, 30, 0, false, 0, true)]
    public void Level_check_follows_stock(int attacker, int victim, int evil, bool struckFirst, int range, bool allowed)
        => Assert.Equal(allowed, CommandParser.PvpLevelCheckAllows(attacker, victim, evil, struckFirst, range));

    [Fact]
    public async Task Out_of_range_is_an_unbalanced_combat_round()
    {
        var (_, a, _, client, parser) = Setup(30, 60);
        await parser.ProcessCommand("attack brom");
        Assert.Contains(client.Lines, l => l.Contains(CommandParser.UnbalancedPvpMessage));
        Assert.Null(a.PlayerCombatTarget);
    }

    [Fact]
    public async Task Range_minus_one_lets_players_fight_only_in_an_arena()
    {
        var field = Setup(range: -1);
        Assert.Equal(-1, field.World.PvpLevelRange);
        await field.Parser.ProcessCommand("attack brom");
        Assert.Null(field.A.PlayerCombatTarget);

        var arena = Setup(levelA: 30, levelB: 80, range: -1, roomType: GameWorld.ArenaRoomType);
        await arena.Parser.ProcessCommand("attack brom");
        Assert.Same(arena.B, arena.A.PlayerCombatTarget);
        Assert.Equal(0, (int)arena.A.EvilPoints);   // no evil in a normal-mode arena
        Assert.Equal(0, arena.World.EvilTimers.AlreadyEvil("Alda", "Brom"));
    }

    [Fact]
    public async Task In_range_outside_an_arena_costs_evil()
    {
        var (_, a, b, _, parser) = Setup();
        await parser.ProcessCommand("attack brom");
        Assert.Same(b, a.PlayerCombatTarget);
        Assert.True(a.EvilPoints > 0);
    }
}
