using mmudreborn.Data.Models;
using mmudreborn.Game;
using mmudreborn.Server;
using Xunit;

namespace mmudreborn.UnitTests;

// Re-sending ATTACK pushed a due round to the next pulse, so neither side ever swung.
public sealed class CombatRoundTimerTests
{
    private static readonly DateTime Pulse = new(2026, 12, 27, 3, 0, 5, DateTimeKind.Utc);

    [Fact]
    public void Engaging_again_keeps_a_round_that_is_due_or_still_to_come()
    {
        var overdue = Pulse.AddSeconds(-5.1);
        Assert.Equal(overdue, CommandParser.ScheduledRoundOnEngage(overdue, Pulse));
        var soon = Pulse.AddSeconds(-0.2);
        Assert.Equal(soon, CommandParser.ScheduledRoundOnEngage(soon, Pulse));
    }

    [Fact]
    public void A_fresh_fight_waits_for_the_next_pulse()
        => Assert.Equal(Pulse, CommandParser.ScheduledRoundOnEngage(DateTime.MinValue, Pulse));

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Losing_the_last_attacker_clears_the_round_only_out_of_combat(bool inCombat)
    {
        var rat = new MonsterInstance { Template = new Monster { Name = "giant rat" }, DisplayName = "giant rat" };
        var player = new Player { Name = "Fighter", InCombat = inCombat, NextMonsterAttackAtUtc = Pulse };
        player.AddIncomingMonsterAttacker(rat);
        player.RemoveIncomingMonsterAttacker(rat);
        Assert.Equal(inCombat ? Pulse : DateTime.MinValue, player.NextMonsterAttackAtUtc);
    }
}
