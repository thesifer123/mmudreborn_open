using System.Threading.Tasks;
using mmudreborn.Data.Models;
using mmudreborn.Game;
using mmudreborn.Server;
using mmudreborn.UnitTests.Fakes;
using Xunit;

namespace mmudreborn.UnitTests;

// EVILKEEP: the account's next character starts with a share of the old one's evil points after a reroll or final death.
public class EvilKeepTests
{
    [Theory]
    [InlineData(300f, 25, 75)]
    [InlineData(120f, 25, 30)]
    [InlineData(3f, 25, 0)]
    [InlineData(0f, 25, 0)]
    [InlineData(-100f, 25, 0)]    // good standing isn't carried
    [InlineData(300f, 0, 0)]
    [InlineData(300f, 100, 300)]
    [InlineData(250.4f, 50, 125)]
    public void Kept_evil_is_the_percent_of_evil_points(float evil, int percent, int expected)
        => Assert.Equal(expected, GameWorld.KeptEvilPoints(evil, percent));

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
    public void Off_by_default()
    {
        var (world, _, _, _) = Setup(120f);
        Assert.Equal(0, world.RerollKeepEvilPercent);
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
    public void A_final_death_saves_only_the_evil_and_only_when_there_is_some()
    {
        var (world, repo, player, _) = Setup(200f);
        world.SaveEvilCarryOnFinalDeath(player);
        Assert.Null(repo.LoadPendingReroll("pookieacct"));   // EVILKEEP off

        world.SetRerollKeepEvilPercent(50);
        world.SaveEvilCarryOnFinalDeath(player);
        var pending = repo.LoadPendingReroll("pookieacct");
        Assert.NotNull(pending);
        Assert.Equal(100, pending!.PreservedEvilPoints);
        Assert.True(string.IsNullOrWhiteSpace(pending.PreservedName));
        Assert.Equal(0, pending.KeptExperience);
        Assert.False(pending.PreservedIsSysop);
    }
}
