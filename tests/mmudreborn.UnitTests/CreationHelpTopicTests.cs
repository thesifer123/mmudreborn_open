using mmudreborn.Server;
using Xunit;

namespace mmudreborn.UnitTests;

// Help while choosing a race or class: a line whose first word is HELP (or that starts with `?`) is a help request,
// as stock reads it. Any other word is not, and the prompt refuses it as stock does ("fae" alone is not a race number).
public class CreationHelpTopicTests
{
    [Theory]
    [InlineData("help fae", "fae")]
    [InlineData("HELP  Dark-Elf ", "Dark-Elf")]
    [InlineData("fae", null)]
    [InlineData("Warrior", null)]
    [InlineData("help ? fae", "fae")]
    [InlineData("? fae", "fae")]
    [InlineData("help", "")]
    [InlineData("Help", "")]
    [InlineData("?", "")]
    [InlineData("", null)]
    [InlineData(null, null)]
    [InlineData("helpful", null)]
    public void Topic_reads_help_words(string? line, string? expected)
        => Assert.Equal(expected, CharacterCreation.HelpTopicFromLine(line));
}
