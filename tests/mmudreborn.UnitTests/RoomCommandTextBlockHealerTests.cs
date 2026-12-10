using System.Threading.Tasks;
using mmudreborn.Data.Models;
using mmudreborn.Game;
using mmudreborn.Server;
using mmudreborn.UnitTests.Fakes;
using Xunit;

namespace mmudreborn.UnitTests;

// Temple healers sell through the room's CMD textblock: BUY must reach it, `monsters` must pass while the healer is
// in the room, and the sign's background-coloured blank rows must keep their line breaks.
public sealed class RoomCommandTextBlockHealerTests
{
    private const int Block = 9001;
    private const int HealerId = 47;

    private static (Player Player, RecordingGameClient Client, CommandParser Parser) Setup(bool healerPresent = false)
    {
        var db = new InMemoryGameDatabase();
        db.Rooms[(1, 1)] = new Room { MapNumber = 1, RoomNumber = 1, Name = "Temple Healer", Description = "x", CMD = Block };
        db.TextBlocks[Block] = "buy blessing:price 50\nhealer blessing:monsters:price 50";
        db.Monsters[HealerId] = new Monster { Number = HealerId, Name = "healer", HP = 300, Energy = 1000 };
        var world = new GameWorld(db, new InMemoryPlayerRepository());
        if (healerPresent)
            Assert.True(world.TrySpawnMonsterInRoom(1, 1, HealerId, ignoreRoomRestrictions: true, out _, out _));
        var client = new RecordingGameClient();
        var player = new Player { Name = "Pookie", CurrentMapNumber = 1, CurrentRoomNumber = 1, Client = client, Copper = 5000, CurrentHP = 50, MaxHP = 50 };
        client.Player = player;
        world.AddPlayer(player);
        return (player, client, new CommandParser(client, world, player));
    }

    [Fact]
    public async Task Buy_runs_the_room_command_in_a_room_with_no_shop()
    {
        var (player, client, parser) = Setup();
        await parser.ProcessCommand("buy blessing");
        Assert.True(CurrencyHelper.ToCopper(player) == 4950, string.Join(" | ", client.Lines));
        Assert.DoesNotContain(client.Lines, l => l.Contains("You cannot BUY if you are not in a shop!"));
    }

    [Fact]
    public async Task Buy_with_no_matching_room_line_still_gets_the_shop_answer()
    {
        var (player, client, parser) = Setup();
        await parser.ProcessCommand("buy sword");
        Assert.Equal(5000, CurrencyHelper.ToCopper(player));
        Assert.Contains(client.Lines, l => l.Contains("You cannot BUY if you are not in a shop!"));
    }

    [Fact]
    public async Task The_monsters_gate_passes_while_the_healer_is_in_the_room()
    {
        var (player, client, parser) = Setup(healerPresent: true);
        await parser.ProcessCommand("healer blessing");
        Assert.True(CurrencyHelper.ToCopper(player) == 4950, string.Join(" | ", client.Lines));
    }

    [Fact]
    public async Task The_monsters_gate_fails_with_no_monster_in_the_room()
    {
        var (player, _, parser) = Setup(healerPresent: false);
        await parser.ProcessCommand("healer blessing");
        Assert.Equal(5000, CurrencyHelper.ToCopper(player));
    }

    [Fact]
    public void A_row_of_background_coloured_spaces_keeps_its_line_break()
    {
        var plan = CommandParser.BuildDialogueRenderPlan(" \x1b[0;33;43m \x1b[0;33;43m   \x1b[40m", clueKeywords: null);
        Assert.True(plan.AppendNewLine);
        Assert.False(CommandParser.BuildDialogueRenderPlan("\x1b[0;40m", clueKeywords: null).AppendNewLine);
    }
}
