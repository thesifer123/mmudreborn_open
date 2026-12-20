using System;
using System.Threading.Tasks;
using mmudreborn.Data.Models;
using mmudreborn.Game;
using mmudreborn.Server;
using mmudreborn.UnitTests.Fakes;
using Xunit;

namespace mmudreborn.UnitTests;

// INACTIVE: no command for that many seconds logs a player off; 0 = never.
public class InactiveLogOffTests
{
    [Theory]
    [InlineData(23_999, 24_000, false)]
    [InlineData(24_000, 24_000, true)]
    [InlineData(999_999, 0, false)]   // 0 = never
    public void Idle_log_off_follows_inactive(int idle, int limit, bool off)
    {
        var now = new DateTime(2026, 12, 16, 20, 0, 0, DateTimeKind.Utc);
        Assert.Equal(off, GameWorld.IsIdledOut(now.AddSeconds(-idle), now, limit));
        Assert.False(GameWorld.IsIdledOut(default, now, 1));
    }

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
    public void Off_by_default()
    {
        var (world, player, _) = Setup();
        Assert.Equal(0, world.InactiveSeconds);
        Assert.False(world.LogOffIfIdle(player, DateTime.UtcNow.AddDays(30)));
        Assert.False(player.IdledOut);
    }

    [Fact]
    public async Task A_command_resets_the_clock_and_silence_logs_off_once()
    {
        var (world, player, parser) = Setup();
        world.SetInactiveSeconds(600);
        player.LastInputUtc = DateTime.UtcNow.AddHours(-1);

        await parser.ProcessCommand("look");
        Assert.True(DateTime.UtcNow - player.LastInputUtc < TimeSpan.FromMinutes(1));
        Assert.False(world.LogOffIfIdle(player, DateTime.UtcNow));

        var later = player.LastInputUtc.AddSeconds(600);
        Assert.True(world.LogOffIfIdle(player, later));
        Assert.True(player.IdledOut);
        Assert.False(world.LogOffIfIdle(player, later.AddSeconds(30)));   // told once
    }
}
