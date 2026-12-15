using mmudreborn.Data.Models;
using mmudreborn.Game;
using mmudreborn.Server;
using mmudreborn.UnitTests.Fakes;
using Xunit;

namespace mmudreborn.UnitTests;

// Staff GOD notices: with STAFFGODGOSSIP on, SYSOP GOD is kept and gossiped as the Sysop at the daily cleanup.
public sealed class StaffAuditTests
{
    [Fact]
    public void God_text_is_the_typed_command_upper_case_with_who()
    {
        Assert.Equal("Sysop GOD Power Used: Aldric - SYS GOD BOB SAINT", StaffAudit.GodText("Aldric", "sys  god bob saint "));
        Assert.Equal("Sysop GOD Power Used: Sysop - SYSOP GOD", StaffAudit.GodText("", "sysop god"));
    }

    [Fact]
    public void Gossip_lines_and_the_overflow_line()
    {
        var lines = StaffAudit.GossipLines(["a", "b"], 3);
        Assert.Equal("\x1b[0;37;40mSysop gossips: \x1b[0;35ma\x1b[0m", lines[0]);
        Assert.Equal(3, lines.Count);
        Assert.Contains("...and 3 more staff notices (see the server log).", lines[2]);
    }

    [Fact]
    public async Task Sysop_god_is_kept_and_told_once_at_the_daily_cleanup()
    {
        var repo = new InMemoryPlayerRepository();
        var db = new InMemoryGameDatabase();
        db.Rooms[(1, 1)] = new Room { MapNumber = 1, RoomNumber = 1 };
        var world = new GameWorld(db, repo);
        var sysopClient = new RecordingGameClient();
        var sysop = new Player { Name = "Aldric", CurrentMapNumber = 1, CurrentRoomNumber = 1, CurrentHP = 100, MaxHP = 100, IsSysop = true, Client = sysopClient };
        var watcherClient = new RecordingGameClient();
        var watcher = new Player { Name = "Wren", CurrentMapNumber = 1, CurrentRoomNumber = 1, CurrentHP = 100, MaxHP = 100, Client = watcherClient };
        world.AddPlayer(sysop);
        world.AddPlayer(watcher);
        var parser = new CommandParser(sysopClient, world, sysop);

        // Off by default: nothing is kept until a sysop turns it on.
        Assert.False(world.StaffGodGossipEnabled);
        await parser.ProcessCommand("sys god wren saint");
        Assert.Empty(repo.StaffAudit);

        await parser.ProcessCommand("sysop configure staffgodgossip on");
        Assert.True(world.StaffGodGossipEnabled);
        Assert.Equal(1, repo.GetServerSettingInt(StaffAudit.SettingKey, 0));

        await parser.ProcessCommand("sys god wren saint");
        await parser.ProcessCommand("sys list");                    // the rest of SYSOP stays quiet
        Assert.Equal(new[] { "Sysop GOD Power Used: Aldric - SYS GOD WREN SAINT" }, repo.StaffAudit.Select(r => r.Text));

        world.RunDailyCleanup(DateTime.UtcNow);
        Assert.Contains(watcherClient.Lines, l => l.Contains("Sysop gossips: \x1b[0;35mSysop GOD Power Used: Aldric - SYS GOD WREN SAINT"));

        int told = watcherClient.Lines.Count(l => l.Contains("Sysop gossips:"));
        world.RunDailyCleanup(DateTime.UtcNow);                  // told once
        Assert.Equal(told, watcherClient.Lines.Count(l => l.Contains("Sysop gossips:")));
    }
}
