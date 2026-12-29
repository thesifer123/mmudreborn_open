using System.Threading.Tasks;
using mmudreborn.Data.Models;
using mmudreborn.Game;
using mmudreborn.Server;
using mmudreborn.UnitTests.Fakes;
using Xunit;

namespace mmudreborn.UnitTests;

// A script's addexp ignores the level-ahead cap as in stock, unless SCRIPTEXPCAP is on.
public class ScriptExperienceLevelAheadTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Script_experience_stops_at_the_level_ahead_cap_only_when_the_setting_is_on(bool on)
    {
        var db = new InMemoryGameDatabase();
        db.Rooms[(1, 1)] = new Room { MapNumber = 1, RoomNumber = 1, Name = "Field", Description = "x", CMD = 500 };
        db.Classes[9] = new CharacterClass { Number = 9, Name = "Bard", ExpTable = 100 };
        db.Races[1] = new Race { Number = 1, Name = "Human", ExpTable = 100 };
        db.TextBlocks[500] = "zorp prize:addexp 1000";
        var world = new GameWorld(db, new InMemoryPlayerRepository());
        world.SetLevelAheadCap(16);
        Assert.False(world.ScriptExpCapEnabled);
        world.SetScriptExpCapEnabled(on);
        var client = new RecordingGameClient();
        var a = new Player { Name = "Alda", ClassId = 9, RaceId = 1, Level = 10, CurrentMapNumber = 1, CurrentRoomNumber = 1, Client = client, Lives = 3, CurrentHP = 200, MaxHP = 200 };
        client.Player = a;
        world.AddPlayer(a);
        var parser = new CommandParser(client, world, a);

        await parser.ProcessCommand("zorp prize");
        Assert.Equal(1000, a.Experience);

        long cap = Player.GetTotalExpForLevel(10 + 16 + 1, 100, 100);
        Assert.True(cap > 0);
        a.Experience = cap;
        await parser.ProcessCommand("zorp prize");
        Assert.Equal(on ? cap : cap + 1000, a.Experience);
        Assert.Equal(on, client.Lines.Exists(l => l.Contains("You have progressed too far without training")));
    }
}
