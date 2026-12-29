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
            new GameSpell { Name = "Snaring Grasp", MessageStyle = 1 }, "%s is snared and held fast!", "Bone Naga", "Pookie", 7));

    [Fact]
    public void The_generic_form_names_caster_spell_and_victim()
        => Assert.Equal("Bone Naga casts slow on Pookie!", CommandParser.FormatMonsterControlRoomLine(
            new GameSpell { Name = "slow", MessageStyle = 0 }, "%s casts %s on %s!", "Bone Naga", "Pookie", 7));

    [Fact]
    public void The_victims_line_gets_no_names_in_the_flavour_form()
    {
        Assert.Equal("Coils crush you for 7!", CommandParser.FormatMonsterControlVictimLine(
            new GameSpell { Name = "Snaring Grasp", MessageStyle = 1 }, "Coils crush you for %d!", "Bone Naga", 7));
        Assert.Equal("Bone Naga casts slow on you!", CommandParser.FormatMonsterControlVictimLine(
            new GameSpell { Name = "slow", MessageStyle = 0 }, "%s casts %s on you!", "Bone Naga", 7));
    }
}
