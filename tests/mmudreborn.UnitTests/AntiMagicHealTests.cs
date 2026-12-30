using mmudreborn.Data.Models;
using mmudreborn.Game;
using mmudreborn.Server;
using mmudreborn.UnitTests.Fakes;
using Xunit;

namespace mmudreborn.UnitTests;

// Anti-magic (ability 51) and magic resist don't shrink a heal.
public class AntiMagicHealTests
{
    private const int Healing = 13, Rain = 145;

    private static (Player Healer, RecordingGameClient Client, CommandParser Parser, Player Hurt) Setup(int targetClass, int magicResist, int typeOfResists)
    {
        var db = new InMemoryGameDatabase();
        db.Rooms[(1, 1)] = new Room { MapNumber = 1, RoomNumber = 1, Name = "Path", Description = "x" };
        db.Classes[2] = new CharacterClass { Number = 2, Name = "Witchunter", Abilities = new() { [51] = 0 } };
        db.Classes[1] = new CharacterClass { Number = 1, Name = "Warrior" };
        db.Classes[4] = new CharacterClass { Number = 4, Name = "Cleric", MageryType = 2, MageryLvl = 3 };
        foreach (var (n, name, code, targets) in new[] { (Healing, "minor healing", "mihe", 2), (Rain, "healing rain", "rain", 13) })
        {
            var s = new GameSpell { Number = n, Name = name, Short = code, Targets = targets, Magery = 2, MageryLvl = 1, ReqLevel = 1, ManaCost = 2, MinBase = 18, MaxBase = 18, SpellType = 3, AttType = 4, TypeOfResists = typeOfResists, Diff = CommandParser.CastAlwaysSucceedsDifficulty };
            s.Abilities[18] = 0;
            s.AbilitySlots.Add(new(18, 0));
            db.Spells[n] = s;
        }
        var world = new GameWorld(db, new InMemoryPlayerRepository());
        (Player, RecordingGameClient) Add(string name, int cls)
        {
            var c = new RecordingGameClient();
            var p = new Player { Name = name, ClassId = cls, Level = 20, CurrentMapNumber = 1, CurrentRoomNumber = 1, Client = c, Lives = 3 };
            c.Player = p;
            world.AddPlayer(p);
            p.MaxHP = 200; p.CurrentHP = 100; p.CurrentMana = p.MaxMana = 100;
            return (p, c);
        }
        var (healer, client) = Add("Healer", 4);
        var (hurt, _) = Add("Hurt", targetClass);
        healer.SetQuestAbilityValue(Player.GetLearnedSpellbookAbilityId(Healing), 1);
        healer.SetQuestAbilityValue(Player.GetLearnedSpellbookAbilityId(Rain), 1);
        Assert.True(world.TryInviteToParty(healer, hurt, out var asked, out _), asked);
        Assert.True(world.TryJoinParty(hurt, healer, out var why, out _, out _, out _), why);
        hurt.MagicResist = magicResist;
        return (healer, client, new CommandParser(client, world, healer), hurt);
    }

    [Theory]
    [InlineData("mihe hurt", 2, 0, 1)]
    [InlineData("mihe hurt", 2, 40, 1)]
    [InlineData("mihe hurt", 2, 150, 1)]
    [InlineData("mihe hurt", 2, 150, 2)]
    [InlineData("mihe hurt", 1, 150, 1)]
    [InlineData("rain", 2, 40, 1)]
    [InlineData("rain", 2, 150, 1)]
    [InlineData("rain", 1, 150, 1)]
    public async Task A_heal_gives_its_full_roll_whatever_the_targets_magic_resist(string cast, int cls, int magicResist, int typeOfResists)
    {
        var (healer, client, parser, hurt) = Setup(cls, magicResist, typeOfResists);

        await parser.ProcessCommand(cast);

        Assert.True(hurt.CurrentHP == 118, $"{hurt.CurrentHP}: {string.Join(" | ", client.Lines)}");
        Assert.Equal(98, healer.CurrentMana);
    }
}
