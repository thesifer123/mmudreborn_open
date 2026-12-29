using System.Threading.Tasks;
using mmudreborn.Data.Models;
using mmudreborn.Game;
using mmudreborn.Server;
using mmudreborn.UnitTests.Fakes;
using Xunit;

namespace mmudreborn.UnitTests;

// EVILKEEP: the account's next character starts with a share of the old one's evil points (signed) after a reroll or final death.
public class EvilKeepTests
{
    [Theory]
    [InlineData(300f, 25, false, 75)]
    [InlineData(3f, 25, false, 0)]
    [InlineData(0f, 25, false, 0)]
    [InlineData(-100f, 25, false, -25)]   // good standing is carried too
    [InlineData(250.4f, 50, false, 125)]
    [InlineData(300f, 50, true, 300)]     // a second loss the same day keeps them all
    [InlineData(-100f, 50, true, -100)]
    [InlineData(300f, 0, false, 0)]
    [InlineData(300f, 0, true, 0)]
    public void Kept_evil_is_the_percent_of_evil_points(float evil, int percent, bool lostOneToday, int expected)
        => Assert.Equal(expected, GameWorld.KeptEvilPoints(evil, percent, lostOneToday));

    private static (GameWorld World, InMemoryPlayerRepository Repo, Player Player, CommandParser Parser) Setup(float evil)
    {
        var db = new InMemoryGameDatabase();
        db.Rooms[(1, 1)] = new Room { MapNumber = 1, RoomNumber = 1, Name = "Square", Description = "x" };
        var repo = new InMemoryPlayerRepository();
        var world = new GameWorld(db, repo);
        var client = new RecordingGameClient();
        var player = new Player { Name = "Pookie", BbsUserId = "pookieacct", CurrentMapNumber = 1, CurrentRoomNumber = 1, Client = client, CurrentHP = 50, MaxHP = 50, EvilPoints = evil };
        client.Player = player;
        world.AddPlayer(player);
        return (world, repo, player, new CommandParser(client, world, player));
    }

    [Fact]
    public void Half_by_default_as_stock()
    {
        var (world, _, _, _) = Setup(120f);
        Assert.Equal(50, world.RerollKeepEvilPercent);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(25, 30)]
    public async Task Reroll_carries_the_kept_evil(int percent, int expected)
    {
        var (world, repo, _, parser) = Setup(120f);
        world.SetRerollKeepEvilPercent(percent);

        await parser.ProcessCommand("reroll");

        var pending = repo.LoadPendingReroll("pookieacct");
        Assert.NotNull(pending);
        Assert.Equal(expected, pending!.PreservedEvilPoints);
    }

    [Fact]
    public async Task A_second_loss_the_same_day_keeps_all_of_it()
    {
        var (_, repo, player, parser) = Setup(120f);
        player.LastCharacterLossDay = GameWorld.TodayKey();

        await parser.ProcessCommand("reroll");

        var pending = repo.LoadPendingReroll("pookieacct")!;
        Assert.Equal(120, pending.PreservedEvilPoints);
        Assert.Equal(GameWorld.TodayKey(), pending.LossDay);
    }

    [Fact]
    public void A_final_death_saves_only_the_evil_and_the_day()
    {
        var (world, repo, player, _) = Setup(200f);
        world.SetRerollKeepEvilPercent(0);
        world.SaveEvilCarryOnFinalDeath(player);
        Assert.Null(repo.LoadPendingReroll("pookieacct"));   // EVILKEEP off

        world.SetRerollKeepEvilPercent(50);
        world.SaveEvilCarryOnFinalDeath(player);
        var pending = repo.LoadPendingReroll("pookieacct");
        Assert.NotNull(pending);
        Assert.Equal(100, pending!.PreservedEvilPoints);
        Assert.Equal(GameWorld.TodayKey(), pending.LossDay);
        Assert.True(string.IsNullOrWhiteSpace(pending.PreservedName));
        Assert.Equal(0, pending.KeptExperience);
        Assert.False(pending.PreservedIsSysop);
    }
}
