using System.Linq;
using System.Threading.Tasks;
using mmudreborn.Data.Models;
using mmudreborn.Game;
using mmudreborn.Game.Combat;
using mmudreborn.Server;
using mmudreborn.UnitTests.Fakes;
using Xunit;

namespace mmudreborn.UnitTests;

// A party whose members all type "go path" at once. Stock keeps every one of them, in any order.
public sealed class PartyTextExitTests
{
    private static readonly string[] Names = ["Leader", "Ann", "Ben", "Cat"];

    private static (GameWorld World, Player[] P, CommandParser[] C, RecordingGameClient[] Cl) Setup(string back = "go path, enter path", bool onward = false, bool scripted = false)
    {
        var db = new InMemoryGameDatabase();
        db.Rooms[(1, 1)] = new Room { MapNumber = 1, RoomNumber = 1, Name = "Glade", Description = "x", N = "1/2 (Text: go path, enter path)", E = "1/3" };
        db.Rooms[(1, 2)] = new Room { MapNumber = 1, RoomNumber = 2, Name = "Trail", Description = "x", S = $"1/1 (Text: {back})" };
        db.Rooms[(1, 3)] = new Room { MapNumber = 1, RoomNumber = 3, Name = "Field", Description = "x", W = "1/1" };
        db.Rooms[(1, 4)] = new Room { MapNumber = 1, RoomNumber = 4, Name = "Hollow", Description = "x" };
        if (onward)
            db.Rooms[(1, 2)].N = "1/4 (Text: go path)";
        if (scripted)
        {
            db.Rooms[(1, 1)].CMD = 900;
            db.TextBlocks[900] = "go hole:teleport 3 1";
        }
        var world = new GameWorld(db, new InMemoryPlayerRepository());
        var clients = Names.Select(_ => new RecordingGameClient()).ToArray();
        var players = Names.Select((n, i) =>
        {
            var p = new Player { Name = n, Level = 20, CurrentMapNumber = 1, CurrentRoomNumber = 1, Client = clients[i], CurrentHP = 100, MaxHP = 100, Strength = 100 };
            clients[i].Player = p;
            world.AddPlayer(p);
            p.CurrentHP = p.MaxHP = 100;
            return p;
        }).ToArray();
        foreach (var m in players.Skip(1))
        {
            Assert.True(world.TryInviteToParty(players[0], m, out var s1, out _), s1);
            Assert.True(world.TryJoinParty(m, players[0], out var s2, out _, out _, out _), s2);
        }
        return (world, players, players.Select((p, i) => new CommandParser(clients[i], world, p)).ToArray(), clients);
    }

    private static void AllThroughAndTogether(GameWorld w, Player[] p)
    {
        Assert.Equal("2,2,2,2", string.Join(",", p.Select(x => x.CurrentRoomNumber)));
        Assert.Equal(3, w.GetFollowingPartyMembers("Leader").Count);
    }

    [Theory]
    [InlineData(0, 1, 2, 3)]
    [InlineData(1, 0, 2, 3)]
    [InlineData(1, 2, 0, 3)]
    [InlineData(1, 2, 3, 0)]
    public async Task Everyone_typing_go_path_at_once_arrives_together_whoever_is_first(int a, int b, int c, int d)
    {
        var (w, p, cmd, _) = Setup();
        foreach (int i in new[] { a, b, c, d })
            await cmd[i].ProcessCommand("go path");
        AllThroughAndTogether(w, p);
    }

    [Fact]
    public async Task Only_the_leader_typing_it_still_brings_everyone()
    {
        var (w, p, cmd, _) = Setup();
        await cmd[0].ProcessCommand("go path");
        AllThroughAndTogether(w, p);
    }

    [Fact]
    public async Task A_member_already_brought_along_gets_no_error_when_the_far_side_uses_other_words()
    {
        var (w, p, cmd, cl) = Setup("go glade");
        await cmd[0].ProcessCommand("go path");
        cl[1].Lines.Clear();
        await cmd[1].ProcessCommand("enter path");
        AllThroughAndTogether(w, p);
        Assert.DoesNotContain(cl[1].Lines, l => l.Contains("don't see"));
    }

    [Fact]
    public async Task A_member_brought_along_can_walk_back_once_the_moment_has_passed()
    {
        var (w, p, cmd, _) = Setup();
        await cmd[0].ProcessCommand("go path");
        p[1].PartyBroughtAlong = p[1].PartyBroughtAlong!.Value with { Until = System.DateTime.UtcNow };
        await cmd[1].ProcessCommand("go path");
        Assert.Equal(1, p[1].CurrentRoomNumber);
        p[1].PartyAheadUntil = System.DateTime.UtcNow;   // the leader stays put, so the walker leaves the party
        w.AdvanceMediumTicksForTests(1);
        Assert.False(w.IsInParty("Ann"));
        Assert.Equal(2, w.GetFollowingPartyMembers("Leader").Count);
    }

    [Fact]
    public async Task A_member_who_went_ahead_leaves_the_party_when_the_leader_never_comes()
    {
        var (w, p, cmd, cl) = Setup();
        await cmd[1].ProcessCommand("go path");
        w.AdvanceMediumTicksForTests(1);
        Assert.True(w.IsInParty("Ann"));
        p[1].PartyAheadUntil = System.DateTime.UtcNow;
        w.AdvanceMediumTicksForTests(1);
        Assert.False(w.IsInParty("Ann"));
        Assert.Contains(cl[1].Lines, l => l.Contains("no longer following Leader"));
        Assert.Equal(2, w.GetFollowingPartyMembers("Leader").Count);
    }

    [Fact]
    public async Task A_member_who_went_ahead_stays_when_the_leader_comes_and_keeps_following_after()
    {
        var (w, p, cmd, _) = Setup();
        await cmd[1].ProcessCommand("go path");
        await cmd[0].ProcessCommand("go path");
        p[1].PartyAheadUntil = System.DateTime.UtcNow;
        w.AdvanceMediumTicksForTests(1);
        AllThroughAndTogether(w, p);
        await cmd[0].ProcessCommand("go path");
        Assert.Equal("1,1,1,1", string.Join(",", p.Select(x => x.CurrentRoomNumber)));
    }

    [Fact]
    public async Task A_member_who_went_ahead_and_came_back_is_still_in_the_party()
    {
        var (w, p, cmd, _) = Setup();
        await cmd[1].ProcessCommand("go path");
        await cmd[1].ProcessCommand("go path");
        Assert.Equal(1, p[1].CurrentRoomNumber);
        Assert.True(w.IsInParty("Ann"));
    }

    [Fact]
    public async Task Walking_off_by_compass_still_leaves_the_party()
    {
        var (w, p, cmd, _) = Setup();
        await cmd[1].ProcessCommand("e");
        Assert.Equal(3, p[1].CurrentRoomNumber);
        Assert.False(w.IsInParty("Ann"));
    }

    // MegaMud: the leader says "@party go path", each member's client types it, the leader steps. Two such steps in
    // a row with the same words, over every order the lines can arrive in (the leader's place in each step).
    [Theory]
    [InlineData(0, 0)] [InlineData(0, 1)] [InlineData(0, 2)] [InlineData(0, 3)]
    [InlineData(1, 0)] [InlineData(1, 1)] [InlineData(1, 2)] [InlineData(1, 3)]
    [InlineData(2, 0)] [InlineData(2, 1)] [InlineData(2, 2)] [InlineData(2, 3)]
    [InlineData(3, 0)] [InlineData(3, 1)] [InlineData(3, 2)] [InlineData(3, 3)]
    public async Task Two_MegaMud_party_steps_in_a_row_keep_everyone(int leaderFirstStep, int leaderSecondStep)
    {
        var (w, p, cmd, _) = Setup("go gate", onward: true);
        foreach (int place in new[] { leaderFirstStep, leaderSecondStep })
        {
            var order = new[] { 1, 2, 3 }.ToList();
            order.Insert(place, 0);
            foreach (int i in order)
                await cmd[i].ProcessCommand("go path");
        }
        Assert.Equal("4,4,4,4", string.Join(",", p.Select(x => x.CurrentRoomNumber)));
        Assert.Equal(3, w.GetFollowingPartyMembers("Leader").Count);
    }

    // A scripted "go hole" teleports one person and ends the party, as in stock. Everyone
    // still arrives, whoever is first; MegaMud's leader then re-invites.
    [Theory]
    [InlineData(0)] [InlineData(1)] [InlineData(2)] [InlineData(3)]
    public async Task A_scripted_go_hole_still_takes_everyone_who_types_it(int leaderPlace)
    {
        var (_, p, cmd, _) = Setup(scripted: true);
        var order = new[] { 1, 2, 3 }.ToList();
        order.Insert(leaderPlace, 0);
        foreach (int i in order)
            await cmd[i].ProcessCommand("go hole");
        Assert.Equal("3,3,3,3", string.Join(",", p.Select(x => x.CurrentRoomNumber)));
    }
}
