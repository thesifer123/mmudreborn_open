using System.Threading.Tasks;
using mmudreborn.Data.Models;
using mmudreborn.Game;
using mmudreborn.Server;
using mmudreborn.UnitTests.Fakes;
using Xunit;

namespace mmudreborn.UnitTests;

// SYSOP CONFIGURE COINSWP / GCOINSW / SCRIPTEXPCAP: the three non-stock rules, typed by a sysop.
public sealed class SysopOptionalRulesTests
{
    [Fact]
    public async Task A_sysop_turns_them_on_and_off_and_bad_values_change_nothing()
    {
        var db = new InMemoryGameDatabase();
        db.Rooms[(1, 1)] = new Room { MapNumber = 1, RoomNumber = 1, Name = "Field", Description = "x" };
        var world = new GameWorld(db, new InMemoryPlayerRepository());
        var client = new RecordingGameClient();
        var sysop = new Player { Name = "Alda", IsSysop = true, Level = 10, CurrentMapNumber = 1, CurrentRoomNumber = 1, Client = client, Lives = 3, CurrentHP = 200, MaxHP = 200 };
        client.Player = sysop;
        world.AddPlayer(sysop);
        var parser = new CommandParser(client, world, sysop);

        await parser.ProcessCommand("sysop configure coinswp gold");
        await parser.ProcessCommand("sysop configure gcoinsw yes");
        await parser.ProcessCommand("sysop configure scriptexpcap on");
        Assert.Equal(3, world.CleanupCoinSweep);
        Assert.True(world.CleanupCoinSweepGangHouses);
        Assert.True(world.ScriptExpCapEnabled);

        await parser.ProcessCommand("sysop configure coinswp runic");
        await parser.ProcessCommand("sysop configure gcoinsw maybe");
        await parser.ProcessCommand("sysop configure scriptexpcap maybe");
        Assert.Equal(3, world.CleanupCoinSweep);
        Assert.True(world.CleanupCoinSweepGangHouses);
        Assert.True(world.ScriptExpCapEnabled);

        await parser.ProcessCommand("sysop configure coinswp none");
        await parser.ProcessCommand("sysop configure gcoinsw no");
        await parser.ProcessCommand("sysop configure scriptexpcap off");
        Assert.Equal(0, world.CleanupCoinSweep);
        Assert.False(world.CleanupCoinSweepGangHouses);
        Assert.False(world.ScriptExpCapEnabled);
    }
}
