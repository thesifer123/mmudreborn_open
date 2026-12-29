using System;
using System.Threading.Tasks;
using mmudreborn.Data.Models;
using mmudreborn.Game;
using mmudreborn.Server;
using mmudreborn.UnitTests.Fakes;
using Xunit;

namespace mmudreborn.UnitTests;

// INACTIVE: the idle log-off, swept every INACTIVE seconds; 0 = never.
public class InactiveLogOffTests
{
    private static (GameWorld World, Player Player, CommandParser Parser) Setup()
    {
        var db = new InMemoryGameDatabase();
        db.Rooms[(1, 1)] = new Room { MapNumber = 1, RoomNumber = 1, Name = "Square", Description = "x" };
        var world = new GameWorld(db, new InMemoryPlayerRepository());
        var client = new RecordingGameClient();
        var player = new Player { Name = "Pookie", CurrentMapNumber = 1, CurrentRoomNumber = 1, Client = client, CurrentHP = 50, MaxHP = 50 };
        client.Player = player;
        world.AddPlayer(player);
        return (world, player, new CommandParser(client, world, player));
    }

    [Fact]
    public void Stock_default_and_range()
    {
        var (world, _, _) = Setup();
        Assert.Equal(5000, world.InactiveSeconds);
        foreach (int ok in new[] { 0, 60, 32000 }) Assert.True(GameWorld.IsValidInactiveSeconds(ok));
        foreach (int bad in new[] { -1, 59, 32001 }) Assert.False(GameWorld.IsValidInactiveSeconds(bad));
    }

    // Each sweep logs off whoever has typed nothing since the one before, so silence lasts one to two periods.
    [Fact]
    public async Task Silence_across_two_sweeps_logs_off_and_a_command_between_them_does_not()
    {
        var (world, player, parser) = Setup();
        world.SetInactiveSeconds(600);
        var t = DateTime.UtcNow.AddSeconds(1);

        world.LogOffInactivePlayers(t.AddSeconds(600));   // marks
        Assert.False(player.IdledOut);
        await parser.ProcessCommand("look");
        world.LogOffInactivePlayers(t.AddSeconds(1200));  // typed since: marked again
        Assert.False(player.IdledOut);
        world.LogOffInactivePlayers(t.AddSeconds(1500));  // not due yet
        Assert.False(player.IdledOut);
        world.LogOffInactivePlayers(t.AddSeconds(1800));
        Assert.True(player.IdledOut);
    }

    [Fact]
    public void Sysops_are_exempt_and_zero_never_logs_off()
    {
        var (world, player, _) = Setup();
        world.SetInactiveSeconds(0);
        for (int d = 1; d < 5; d++) world.LogOffInactivePlayers(DateTime.UtcNow.AddDays(d));
        Assert.False(player.IdledOut);

        player.IsSysop = true;
        world.SetInactiveSeconds(600);
        for (int d = 1; d < 5; d++) world.LogOffInactivePlayers(DateTime.UtcNow.AddDays(d));
        Assert.False(player.IdledOut);
    }
}
