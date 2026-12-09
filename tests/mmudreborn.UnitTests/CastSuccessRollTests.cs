using mmudreborn.Server;
using Xunit;

namespace mmudreborn.UnitTests;

// The typed-cast success roll and the alter-spell-damage percentage (ability 165), as stock computes them.
public sealed class CastSuccessRollTests
{
    // chance = Spellcasting + difficulty; the cast succeeds when a 0..99 roll comes in UNDER it.
    [Theory]
    [InlineData(60, 0, 59, true)]
    [InlineData(60, 0, 60, false)]
    [InlineData(60, -50, 9, true)]
    [InlineData(60, -50, 10, false)]
    [InlineData(40, 15, 54, true)]
    [InlineData(40, 15, 55, false)]
    public void Roll_must_come_in_under_spellcasting_plus_difficulty(int spellCasting, int difficulty, int roll, bool expected)
        => Assert.Equal(expected, CommandParser.CastRollSucceeds(spellCasting, difficulty, roll));

    // The chance is capped at 98: rolls of 98 and 99 fail however skilled the caster.
    [Theory]
    [InlineData(98, 0)]
    [InlineData(99, 0)]
    [InlineData(150, 100)]
    [InlineData(500, 199)]
    public void Chance_is_capped_at_98(int spellCasting, int difficulty)
    {
        Assert.True(CommandParser.CastRollSucceeds(spellCasting, difficulty, 97));
        Assert.False(CommandParser.CastRollSucceeds(spellCasting, difficulty, 98));
        Assert.False(CommandParser.CastRollSucceeds(spellCasting, difficulty, 99));
    }

    // A difficulty of 200 or more skips the roll altogether, even for a caster with no skill.
    [Theory]
    [InlineData(0, 200, 99)]
    [InlineData(-50, 200, 99)]
    [InlineData(0, 250, 99)]
    public void Difficulty_200_or_more_always_succeeds(int spellCasting, int difficulty, int roll)
        => Assert.True(CommandParser.CastRollSucceeds(spellCasting, difficulty, roll));

    // No skill and no help from the spell: every roll fails, including 0.
    [Fact]
    public void Zero_chance_never_succeeds()
    {
        Assert.False(CommandParser.CastRollSucceeds(0, 0, 0));
        Assert.False(CommandParser.CastRollSucceeds(30, -30, 0));
        Assert.False(CommandParser.CastRollSucceeds(30, -100, 0));
    }

    // Ability 165 is a percentage, rounded down — small bonuses do nothing to small hits.
    [Theory]
    [InlineData(19, 5, 19)]    // 19 * 1.05 = 19.95
    [InlineData(20, 5, 21)]
    [InlineData(30, 5, 31)]    // 31.5
    [InlineData(9, 10, 9)]     // 9.9
    [InlineData(10, 10, 11)]
    [InlineData(100, 10, 110)]
    [InlineData(57, 0, 57)]
    public void Alter_spell_damage_is_a_percentage_rounded_down(int amount, int percent, int expected)
    {
        Assert.Equal(expected, CommandParser.ApplyAlterSpellDamagePercent(amount, percent, magicResistReducedDamage: false));
        Assert.Equal(expected, CommandParser.ApplyAlterSpellDamagePercent(amount, percent, magicResistReducedDamage: true));
    }
}
