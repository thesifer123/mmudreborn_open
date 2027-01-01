using System.Linq;
using System.Threading.Tasks;
using mmudreborn.Data.Models;
using mmudreborn.Game;
using mmudreborn.Server;
using mmudreborn.UnitTests.Fakes;
using Xunit;

namespace mmudreborn.UnitTests;

// DRAG in a party. Stock's _cmd_drag has no party check; the "while in a party" line is the mover's, for a follower
// brought along behind the leader while dragging someone.
public sealed class PartyDragTests
{
    private const string Refusal = "You may not drag someone while in a party!";
    private static readonly string[] Names = ["Leader", "Ann", "Ben", "Zed"];

    // Leader, Ann and Ben are a party in room 1; Zed is a stranger there. West leads to room 2; "go path" to room 3.
    private static (GameWorld World, Player[] P, CommandParser[] C, RecordingGameClient[] Cl) Setup()
    {
        var db = new InMemoryGameDatabase();
        db.Rooms[(1, 1)] = new Room { MapNumber = 1, RoomNumber = 1, Name = "Shelf", Description = "x", W = "1/2", N = "1/3 (Text: go path)" };
        db.Rooms[(1, 2)] = new Room { MapNumber = 1, RoomNumber = 2, Name = "Sand", Description = "x", E = "1/1" };
        db.Rooms[(1, 3)] = new Room { MapNumber = 1, RoomNumber = 3, Name = "Trail", Description = "x" };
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
        foreach (var m in players.Skip(1).Take(2))
        {
            Assert.True(world.TryInviteToParty(players[0], m, out var s1, out _), s1);
            Assert.True(world.TryJoinParty(m, players[0], out var s2, out _, out _, out _), s2);
        }
        return (world, players, players.Select((p, i) => new CommandParser(clients[i], world, p)).ToArray(), clients);
    }

    private static string Rooms(Player[] p) => string.Join(",", p.Select(x => x.CurrentRoomNumber));

    private static bool Saw(RecordingGameClient c, string text) => c.Lines.Any(l => l.Contains(text));

    [Fact]
    public async Task The_leader_drags_a_downed_member_out_and_the_rest_follow()
    {
        var (w, p, cmd, cl) = Setup();
        p[1].CurrentHP = -5;
        await cmd[0].ProcessCommand("drag ann w");
        Assert.False(Saw(cl[0], Refusal));
        Assert.Equal("2,2,2,1", Rooms(p));
        Assert.Equal("Leader", w.GetPartyLeaderName("Ben"));
    }

    [Fact]
    public async Task The_leader_drags_a_downed_stranger()
    {
        var (_, p, cmd, _) = Setup();
        p[3].CurrentHP = -5;
        await cmd[0].ProcessCommand("drag zed w");
        Assert.Equal("2,2,2,2", Rooms(p));
    }

    [Fact]
    public async Task A_member_drags_the_downed_leader_and_the_party_stays_together()
    {
        var (w, p, cmd, cl) = Setup();
        p[0].CurrentHP = -5;
        await cmd[1].ProcessCommand("drag leader w");
        w.AdvanceFastTicksForTests(2);
        Assert.False(Saw(cl[1], Refusal));
        Assert.Equal("2,2,2,1", Rooms(p));
        Assert.Equal(["Ann", "Ben"], w.GetFollowingPartyMembers("Leader").Select(x => x.Name).OrderBy(x => x));
    }

    [Theory]
    [InlineData("w", 2)]
    [InlineData("go path", 3)]
    public async Task A_member_dragging_someone_lets_go_when_the_leader_walks_off(string step, int room)
    {
        var (w, p, cmd, cl) = Setup();
        p[3].CurrentHP = -5;
        await cmd[1].ProcessCommand("drag zed");
        Assert.True(w.TryGetDraggedPlayer(p[1], out _));
        Assert.False(Saw(cl[1], Refusal));
        await cmd[0].ProcessCommand(step);
        w.AdvanceFastTicksForTests(2);
        Assert.Equal($"{room},{room},{room},1", Rooms(p));
        Assert.True(Saw(cl[1], Refusal));
        Assert.False(w.TryGetDraggedPlayer(p[1], out _));
        Assert.Equal(2, w.GetFollowingPartyMembers("Leader").Count);
    }

    [Theory]
    [InlineData("drag zed w", true)]
    [InlineData("w", false)]
    public async Task Only_a_typed_compass_move_ends_following(string step, bool following)
    {
        var (w, p, cmd, _) = Setup();
        p[3].CurrentHP = -5;
        if (!following)
            await cmd[1].ProcessCommand("drag zed");
        await cmd[1].ProcessCommand(step);
        Assert.Equal("1,2,1,2", Rooms(p));
        Assert.Equal(following, w.IsInParty("Ann"));
    }

    [Fact]
    public async Task Someone_on_their_feet_still_cant_be_dragged()
    {
        var (_, p, cmd, cl) = Setup();
        await cmd[0].ProcessCommand("drag ann w");
        Assert.True(Saw(cl[0], "too healthy to be dragged"));
        Assert.Equal("1,1,1,1", Rooms(p));
    }
}
