using mmudreborn.Data.Models;
using mmudreborn.Game;

namespace mmudreborn.Server;

// Followers catching up with their leader, as stock does it on its one-second character update.
//
// A text exit ("go path") moves only the player who typed it and never ends following. Once a second each
// follower whose leader is in another room looks for the room they are standing in among the rooms the leader
// recently passed through, and takes the exit the leader took from there, one room per second. So a party whose
// members all type the same words (MegaMud's "@party go path") ends up together whatever order the lines arrive
// in: a member pulled along who then walks back is brought through again, and one who went first is simply there
// when the leader arrives. A leader who has never been in the follower's room leaves the follower where they
// are, still following.
public partial class GameWorld
{
    private void CatchUpWithPartyLeader(Player follower)
    {
        if (follower.IsOutOfRealm || GetPartyLeaderName(follower.Name) is not { } leaderName
            || !_onlinePlayers.TryGetValue(leaderName, out var leader)
            || ReferenceEquals(leader, follower) || leader.IsOutOfRealm
            || (leader.CurrentMapNumber == follower.CurrentMapNumber && leader.CurrentRoomNumber == follower.CurrentRoomNumber)
            || GetClientForPlayer(leader.Name) is not { } leaderClient)
        {
            return;
        }

        var leaderParser = new CommandParser(leaderClient, this, leader);
        if (follower.IsUnconscious)
        {
            leaderParser.DropUnconsciousStraggler(follower);
            return;
        }

        var room = GetRoom(follower.CurrentMapNumber, follower.CurrentRoomNumber);
        var exit = room == null ? null : FindExitTowardLeader(room, leader.MovementTrail);
        if (exit != null)
            leaderParser.CatchUpFollowerAsync(follower, room!, exit).GetAwaiter().GetResult();   // under the world gate
    }

    // The exit the leader took out of this room, newest visit first. A visit whose next room no exit here leads
    // to (the leader was teleported) is passed over for an older one. Action exits are never followed.
    internal static RoomExitDefinition? FindExitTowardLeader(Room room, MovementTrail? trail)
    {
        for (int i = 1; trail != null && i < trail.Count; i++)
        {
            if (trail[i] != (room.MapNumber, room.RoomNumber))
                continue;

            var next = trail[i - 1];
            foreach (var exit in room.GetExitDefinitions().Values.OrderBy(def => def.DirectionIndex))
            {
                if (exit.HasDestination && !exit.IsRemoteAction && (exit.TargetMap, exit.TargetRoom) == next)
                    return exit;
            }
        }

        return null;
    }
}
