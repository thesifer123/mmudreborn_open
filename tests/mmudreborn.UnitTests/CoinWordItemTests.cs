using System.Linq;
using System.Threading.Tasks;
using mmudreborn.Data.Models;
using mmudreborn.Game;
using mmudreborn.Server;
using mmudreborn.UnitTests.Fakes;
using Xunit;

namespace mmudreborn.UnitTests;

// "hide plat" after the platinum coins were hidden said "Your command had
// no effect." instead of hiding the platinum greatsword. A lone coin word with none of those coins is an item name for
// HIDE, DROP and GIVE, as for GET.
public class CoinWordItemTests
{
    private const int Greatsword = 77;

    private static (Player Player, Player Bob, RecordingGameClient Client, CommandParser Parser, GameWorld World) Setup(int platinum)
    {
        var db = new InMemoryGameDatabase();
        db.Rooms[(1, 1)] = new Room { MapNumber = 1, RoomNumber = 1, Name = "Halls", Description = "x" };
        db.Items[Greatsword] = new Item { Number = Greatsword, Name = "platinum greatsword", ItemType = 1, Gettable = true };
        var world = new GameWorld(db, new InMemoryPlayerRepository());
        var client = new RecordingGameClient();
        var player = new Player { Name = "Pookie", CurrentMapNumber = 1, CurrentRoomNumber = 1, Client = client, CurrentHP = 50, MaxHP = 50, Strength = 100, Platinum = platinum };
        client.Player = player;
        player.Inventory.Add(Greatsword);
        world.AddPlayer(player);
        var bob = new Player { Name = "Bob", CurrentMapNumber = 1, CurrentRoomNumber = 1, Client = new RecordingGameClient(), CurrentHP = 50, MaxHP = 50, Strength = 100 };
        world.AddPlayer(bob);
        return (player, bob, client, new CommandParser(client, world, player), world);
    }

    [Fact]
    public async Task Hide_plat_with_no_platinum_hides_the_greatsword()
    {
        var (player, _, client, parser, _) = Setup(platinum: 0);
        await parser.ProcessCommand("hide plat");
        Assert.DoesNotContain(Greatsword, player.Inventory);
        Assert.DoesNotContain(client.Lines, l => l.Contains("no effect"));
    }

    [Fact]
    public async Task Hide_plat_with_platinum_still_hides_the_coins_first()
    {
        var (player, _, _, parser, _) = Setup(platinum: 75);
        await parser.ProcessCommand("hide plat");
        Assert.Equal(0, player.Platinum);
        Assert.Contains(Greatsword, player.Inventory);
    }

    [Fact]
    public async Task Drop_plat_with_no_platinum_drops_the_greatsword()
    {
        var (player, _, client, parser, world) = Setup(platinum: 0);
        await parser.ProcessCommand("drop plat");
        Assert.DoesNotContain(Greatsword, player.Inventory);
        Assert.Contains(world.GetVisibleGroundItems(1, 1), g => g.ItemId == Greatsword);
        Assert.DoesNotContain(client.Lines, l => l.Contains("You don't have plat"));
    }

    [Fact]
    public async Task Give_plat_to_someone_hands_over_the_greatsword()
    {
        var (player, bob, client, parser, _) = Setup(platinum: 75);
        await parser.ProcessCommand("give plat to bob");
        Assert.DoesNotContain(Greatsword, player.Inventory);
        Assert.Contains(Greatsword, bob.Inventory);
        Assert.Equal(75, player.Platinum);
        Assert.DoesNotContain(client.Lines, l => l.StartsWith("Syntax:"));
    }
}
