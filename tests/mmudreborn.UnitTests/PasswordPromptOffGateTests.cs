using mmudreborn.Server;
using Xunit;

namespace mmudreborn.UnitTests;

// REROLL and SUICIDE wait on a typed password, so they run off the world gate and take it only for the change.
public class PasswordPromptOffGateTests
{
    [Theory]
    [InlineData("reroll", true)]
    [InlineData("suicide", true)]
    [InlineData("train stats", true)]
    [InlineData("train", false)]
    public void Password_prompts_run_off_the_world_gate(string input, bool offGate)
        => Assert.Equal(offGate, CommandParser.IsOffGateCommand(input));
}
