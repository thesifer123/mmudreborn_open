using System.Threading.Tasks;
using mmudreborn.Data.Models;
using mmudreborn.Game;
using mmudreborn.Server;
using mmudreborn.UnitTests.Fakes;
using Xunit;

namespace mmudreborn.UnitTests;

// A known spell's exact short name beats a command abbreviation: `purg` is song of purging, not PURGE.
public class SpellShortOverCommandTests
{
    private const int Purging = 1498;

    private static (Player player, RecordingGameClient client, CommandParser parser) Setup()
    {
        var db = new InMemoryGameDatabase();
        db.Rooms[(1, 1)] = new Room { MapNumber = 1, RoomNumber = 1, Name = "Path", Description = "x" };
        db.Classes[9] = new CharacterClass { Number = 9, Name = "Bard", MageryType = 4, MageryLvl = 3 };
        var purging = new GameSpell { Number = Purging, Name = "song of purging", Short = "purg", Targets = 2, Magery = 4, MageryLvl = 1, ReqLevel = 1, ManaCost = 10 };
        purging.Abilities[20] = 0;
        purging.AbilitySlots.Add(new(20, 0));
        db.Spells[Purging] = purging;
        var world = new GameWorld(db, new InMemoryPlayerRepository());
        var client = new RecordingGameClient();
        var player = new Player { Name = "Pookie", ClassId = 9, Level = 30, CurrentMapNumber = 1, CurrentRoomNumber = 1, Client = client, Lives = 3, CurrentHP = 40, MaxHP = 50, CurrentMana = 100, MaxMana = 100 };
        player.SetQuestAbilityValue(Player.GetLearnedSpellbookAbilityId(Purging), 1);
        client.Player = player;
        world.AddPlayer(player);
        return (player, client, new CommandParser(client, world, player));
    }

    private static bool Knows(Player p) => p.GetQuestAbilityValue(Player.GetLearnedSpellbookAbilityId(Purging)) > 0;

    [Fact]
    public async Task A_spell_short_that_abbreviates_a_command_casts_the_spell()
    {
        var (player, client, parser) = Setup();

        await parser.ProcessCommand("purg purg");

        Assert.True(Knows(player), string.Join(" | ", client.Lines));
        Assert.DoesNotContain(client.Lines, l => l.Contains("Purging spell"));
        Assert.DoesNotContain(client.Lines, l => l.Contains("don't know a spell like that"));
    }

    [Fact]
    public async Task The_command_typed_in_full_still_purges()
    {
        var (player, client, parser) = Setup();

        await parser.ProcessCommand("purge purg");

        Assert.False(Knows(player), string.Join(" | ", client.Lines));
    }
}
