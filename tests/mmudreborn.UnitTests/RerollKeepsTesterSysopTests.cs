using System.Threading.Tasks;
using mmudreborn.Data.Models;
using mmudreborn.Game;
using mmudreborn.Server;
using mmudreborn.UnitTests.Fakes;
using Xunit;

namespace mmudreborn.UnitTests;

// A reroll carries the tester-sysop role to the new character, as it carries the sysop flag.
public class RerollKeepsTesterSysopTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Reroll_carries_the_tester_sysop_role(bool tester)
    {
        var db = new InMemoryGameDatabase();
        db.Rooms[(1, 1)] = new Room { MapNumber = 1, RoomNumber = 1, Name = "Square", Description = "x" };
        var repo = new InMemoryPlayerRepository();
        var world = new GameWorld(db, repo);
        var client = new RecordingGameClient();
        var player = new Player { Name = "Pookie", BbsUserId = "pookieacct", CurrentMapNumber = 1, CurrentRoomNumber = 1, Client = client, CurrentHP = 50, MaxHP = 50, IsTesterSysop = tester };
        client.Player = player;
        world.AddPlayer(player);

        await new CommandParser(client, world, player).ProcessCommand("reroll");

        var pending = repo.LoadPendingReroll("pookieacct");
        Assert.NotNull(pending);
        Assert.Equal(tester, pending!.PreservedTesterSysop);
    }
}
