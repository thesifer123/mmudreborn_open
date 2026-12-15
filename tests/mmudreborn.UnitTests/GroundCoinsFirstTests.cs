using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using mmudreborn.Data.Models;
using mmudreborn.Game;
using mmudreborn.Server;
using mmudreborn.UnitTests.Fakes;
using Xunit;

namespace mmudreborn.UnitTests;

// Coins lead the room's "You notice ... here." list, as stock.
public sealed class GroundCoinsFirstTests
{
    private static readonly Regex Ansi = new(@"\x1b\[[0-9;]*m");

    [Fact]
    public async Task Coins_come_before_the_items_on_the_floor()
    {
        var db = new InMemoryGameDatabase();
        db.Rooms[(1, 1)] = new Room { MapNumber = 1, RoomNumber = 1, Name = "Temple Healer", Description = "x", GroundCurrency = 750_000 };
        db.Items[5] = new Item { Number = 5, Name = "small sign" };
        var world = new GameWorld(db, new InMemoryPlayerRepository());
        world.DropItemInRoom(1, 1, 5);
        var client = new RecordingGameClient();
        var player = new Player { Name = "Pookie", CurrentMapNumber = 1, CurrentRoomNumber = 1, Client = client, CurrentHP = 50, MaxHP = 50 };
        client.Player = player;
        world.AddPlayer(player);

        await new CommandParser(client, world, player).ProcessCommand("look");

        string notice = string.Join(" ", client.Lines.Select(l => Ansi.Replace(l, ""))
            .SkipWhile(l => !l.StartsWith("You notice")).TakeWhile(l => !l.StartsWith("Obvious exits")));
        Assert.StartsWith("You notice 75 platinum pieces, small sign", notice);
    }
}
