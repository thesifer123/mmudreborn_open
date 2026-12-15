using System.Threading.Tasks;
using mmudreborn.Data.Models;
using mmudreborn.Game;
using mmudreborn.Server;
using mmudreborn.UnitTests.Fakes;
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

    // The world keeps running while the password is typed, so the character may have left the realm by the time the
    // commit takes the gate (a permadeath, a dropped connection). Then nothing is committed, as for TRAIN STATS.
    [Theory]
    [InlineData(true, 2)]
    [InlineData(false, 3)]
    public async Task An_off_gate_suicide_commits_only_for_a_character_still_in_the_realm(bool online, int livesAfter)
    {
        var db = new InMemoryGameDatabase();
        db.Rooms[(1, 1)] = new Room { MapNumber = 1, RoomNumber = 1, Name = "Square", Description = "x" };
        var world = new GameWorld(db, new InMemoryPlayerRepository());
        var client = new RecordingGameClient();
        var player = new Player { Name = "Pookie", CurrentMapNumber = 1, CurrentRoomNumber = 1, Client = client, Lives = 3, CurrentHP = 50, MaxHP = 50 };
        client.Player = player;
        if (online)
            world.AddPlayer(player);
        var parser = new CommandParser(client, world, player) { RunningOffGate = true };

        await parser.ProcessCommand("suicide");

        Assert.Equal(livesAfter, player.Lives);
    }
}
