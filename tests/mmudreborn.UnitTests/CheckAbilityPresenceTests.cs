using System.Threading.Tasks;
using mmudreborn.Data.Models;
using mmudreborn.Game;
using mmudreborn.Server;
using mmudreborn.UnitTests.Fakes;
using Xunit;

namespace mmudreborn.UnitTests;

// `checkability <id> 0` is a presence test. Before the fix a missing ability read as 0 and passed, so the assassin's
// Perfect Stealth (TB 9029) told every player they already had it. The block below has the same shape: the "already"
// line first (here it pays 1 exp), then the teaching line (1000 exp and the ability).
public class CheckAbilityPresenceTests
{
    private const int Block = 9029;

    private static (Player player, CommandParser parser) Setup()
    {
        var db = new InMemoryGameDatabase();
        db.Rooms[(1, 1)] = new Room { MapNumber = 1, RoomNumber = 1, Name = "Attic", Description = "x", CMD = Block };
        db.TextBlocks[Block] = "zorp stealth:checkability 186 0:addexp 1\nzorp stealth:giveability 186 0:addexp 1000";
        var world = new GameWorld(db, new InMemoryPlayerRepository());
        var client = new RecordingGameClient();
        var player = new Player { Name = "Pookie", CurrentMapNumber = 1, CurrentRoomNumber = 1, Client = client, Lives = 3, CurrentHP = 40, MaxHP = 50 };
        client.Player = player;
        world.AddPlayer(player);
        return (player, new CommandParser(client, world, player));
    }

    [Fact]
    public async Task Without_the_ability_the_presence_check_fails_and_the_teaching_runs()
    {
        var (player, parser) = Setup();
        long before = player.Experience;

        await parser.ProcessCommand("zorp stealth");

        Assert.Equal(before + 1000, player.Experience);
        Assert.True(player.QuestAbilities.ContainsKey(186));
    }

    [Fact]
    public async Task Holding_it_at_zero_passes_the_presence_check()
    {
        var (player, parser) = Setup();
        player.GrantQuestAbility(186, 0);
        long before = player.Experience;

        await parser.ProcessCommand("zorp stealth");

        Assert.Equal(before + 1, player.Experience);
    }

    [Fact]
    public async Task A_second_visit_after_learning_says_it_is_spent()
    {
        var (player, parser) = Setup();

        await parser.ProcessCommand("zorp stealth");
        long afterFirst = player.Experience;
        await parser.ProcessCommand("zorp stealth");

        Assert.Equal(afterFirst + 1, player.Experience);
    }
}
