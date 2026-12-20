using mmudreborn.Data.Models;
using mmudreborn.Server;
using Xunit;

namespace mmudreborn.UnitTests;

// The room hears who was caught by a monster's control spell, not the monster's own name.
public class MonsterControlRoomLineTests
{
    [Fact]
    public void The_flavour_form_names_the_victim()
        => Assert.Equal("Pookie is snared and held fast!", CommandParser.FormatMonsterControlRoomLine(
            new GameSpell { Name = "Snaring Grasp", MessageStyle = 1 }, "%s is snared and held fast!", "Bone Naga", "Pookie"));

    [Fact]
    public void The_generic_form_names_caster_spell_and_victim()
        => Assert.Equal("Bone Naga casts slow on Pookie!", CommandParser.FormatMonsterControlRoomLine(
            new GameSpell { Name = "slow", MessageStyle = 0 }, "%s casts %s on %s!", "Bone Naga", "Pookie"));
}
