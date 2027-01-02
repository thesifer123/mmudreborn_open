using mmudreborn.Data.Models;
using mmudreborn.Game;
using mmudreborn.Server;
using mmudreborn.UnitTests.Fakes;
using Xunit;

namespace mmudreborn.UnitTests;

// Rank byte player+0x6ac: 0 mid, 1 front, 2 back. The fighter marshal (0x42b13a) has no jump after the front case.
public sealed class PartyRankModifierTests
{
    private static Player Add(GameWorld world, string name)
    {
        var p = new Player { Name = name, Level = 10, MaxHP = 50, CurrentHP = 50, CurrentMapNumber = 1, CurrentRoomNumber = 1 };
        p.Client = new RecordingGameClient { Player = p };
        world.AddPlayer(p);
        return p;
    }

    [Fact]
    public void Each_rank_gives_stocks_accuracy_and_defence()
    {
        var db = new InMemoryGameDatabase();
        db.Rooms[(1, 1)] = new Room { MapNumber = 1, RoomNumber = 1, Name = "Here" };
        var world = new GameWorld(db, new InMemoryPlayerRepository());
        var leader = Add(world, "Lead");
        var member = Add(world, "Tail");
        Assert.True(world.TryInviteToParty(leader, member, out _, out _));
        Assert.True(world.TryJoinParty(member, leader, out _, out _, out _, out _));

        Assert.Equal((5, 5), (leader.PartyAccuracyModifier, leader.PartyDefenceModifier));     // the leader starts in front
        Assert.Equal((0, 0), (member.PartyAccuracyModifier, member.PartyDefenceModifier));     // a joiner in the middle
        Assert.True(world.TrySetPartyRank(member, GameWorld.PartyRank.Back, out _, out _));
        Assert.Equal((-10, 15), (member.PartyAccuracyModifier, member.PartyDefenceModifier));
    }
}
