using mmudreborn.Server;
using Xunit;

namespace mmudreborn.UnitTests;

// Help while choosing a race or class: a line that starts with a letter is read as a help topic.
public class CreationHelpTopicTests
{
    [Theory]
    [InlineData("help fae", "fae")]
    [InlineData("HELP  Dark-Elf ", "Dark-Elf")]
    [InlineData("fae", "fae")]
    [InlineData("Warrior", "Warrior")]
    [InlineData("help ? fae", "fae")]
    [InlineData("? fae", "fae")]
    [InlineData("help", "")]
    [InlineData("Help", "")]
    [InlineData("?", "")]
    [InlineData("", "")]
    [InlineData(null, "")]
    [InlineData("helpful", "helpful")]
    public void Topic_reads_help_words(string? line, string expected)
        => Assert.Equal(expected, CharacterCreation.HelpTopicFromLine(line));
}
