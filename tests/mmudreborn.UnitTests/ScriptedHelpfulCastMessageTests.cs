using System.Threading.Tasks;
using mmudreborn.Data.Models;
using mmudreborn.Game;
using mmudreborn.Server;
using mmudreborn.UnitTests.Fakes;
using Xunit;

namespace mmudreborn.UnitTests;

// A textblock's helpful `cast` prints the spell's own cast message, in blue, as stock (a temple healer's heal).
public class ScriptedHelpfulCastMessageTests
{
    private const int Block = 20001;

    private static (Player Player, RecordingGameClient Client, CommandParser Parser) Setup(int castMessage)
    {
        var db = new InMemoryGameDatabase();
        db.Rooms[(1, 1)] = new Room { MapNumber = 1, RoomNumber = 1, Name = "Temple Healer", Description = "x", CMD = Block };
        db.TextBlocks[Block] = "zorp healer:cast 219";
        db.Messages[317] = new RoomMessage { Number = 317, Line1 = "The healer casts minor healing on you!", Line2 = "The healer heals you of %d damage!", Line3 = "The healer heals %s of %s damage!" };
        var spell = new GameSpell { Number = 219, Name = "minor healing", Short = "mihe", MinBase = 2, MaxBase = 10, Targets = 2, SpellType = 3, AttType = 4, CastMessageB = castMessage, MessageStyle = 1 };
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
    public async Task A_scripted_helper_with_no_message_row_stays_quiet()
    {
        var (player, client, parser) = Setup(castMessage: 0);

        await parser.ProcessCommand("zorp healer");

        Assert.DoesNotContain(client.Lines, l => l.Contains("casts"));
        Assert.True(player.CurrentHP > 20);
    }
}
