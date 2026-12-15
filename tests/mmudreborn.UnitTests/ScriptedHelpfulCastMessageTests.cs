using System.Threading.Tasks;
using mmudreborn.Data.Models;
using mmudreborn.Game;
using mmudreborn.Server;
using mmudreborn.UnitTests.Fakes;
using Xunit;

namespace mmudreborn.UnitTests;

// A textblock's helpful `cast` prints the spell's own cast message in the palette's beneficial colour (blue, cyan on palettes
// 2 and 3), as stock (a temple healer's heal), and stock's "You cast %s on %s." when the spell has no message row.
public class ScriptedHelpfulCastMessageTests
{
    private const int Block = 20001;

    private static (Player Player, RecordingGameClient Client, CommandParser Parser) Setup(int castMessage, int messageStyle = 1)
    {
        var db = new InMemoryGameDatabase();
        db.Rooms[(1, 1)] = new Room { MapNumber = 1, RoomNumber = 1, Name = "Temple Healer", Description = "x", CMD = Block };
        db.TextBlocks[Block] = "zorp healer:cast 219";
        db.Messages[317] = new RoomMessage { Number = 317, Line1 = "The healer casts minor healing on you!", Line2 = "The healer heals you of %d damage!", Line3 = "The healer heals %s of %s damage!" };
        var spell = new GameSpell { Number = 219, Name = "minor healing", Short = "mihe", MinBase = 2, MaxBase = 10, Targets = 2, SpellType = 3, AttType = 4, CastMessageB = castMessage, MessageStyle = messageStyle };
        spell.Abilities[18] = 0;
        spell.AbilitySlots.Add(new(18, 0));
        db.Spells[219] = spell;
        var world = new GameWorld(db, new InMemoryPlayerRepository());
        var client = new RecordingGameClient();
        var player = new Player { Name = "Pookie", CurrentMapNumber = 1, CurrentRoomNumber = 1, Client = client, Lives = 3, CurrentHP = 20, MaxHP = 50 };
        client.Player = player;
        world.AddPlayer(player);
        return (player, client, new CommandParser(client, world, player));
    }

    [Fact]
    public async Task A_scripted_heal_says_the_healer_casts_it()
    {
        var (player, client, parser) = Setup(castMessage: 317);

        await parser.ProcessCommand("zorp healer");

        Assert.Contains(client.Lines, l => l.Contains("\x1b[1;34mThe healer casts minor healing on you!"));
        Assert.True(player.CurrentHP > 20, string.Join(" | ", client.Lines));
    }

    [Fact]
    public async Task A_scripted_helper_with_no_message_row_gets_the_stock_fallback()
    {
        var (player, client, parser) = Setup(castMessage: 0, messageStyle: 0);

        await parser.ProcessCommand("zorp healer");

        Assert.Contains(client.Lines, l => l.Contains("\x1b[1;34mYou cast minor healing on Pookie."));
        Assert.True(player.CurrentHP > 20);
    }

    [Fact]
    public async Task On_palette_2_the_helpful_line_is_cyan()
    {
        var (player, client, parser) = Setup(castMessage: 317);
        player.PaletteId = 2;

        await parser.ProcessCommand("zorp healer");

        Assert.Contains(client.Lines, l => l.Contains("\x1b[1;36mThe healer casts minor healing on you!"));
    }
}
