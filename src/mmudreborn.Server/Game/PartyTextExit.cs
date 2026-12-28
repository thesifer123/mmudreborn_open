using mmudreborn.Data.Models;
using mmudreborn.Game;

namespace mmudreborn.Game
{
    /// <summary>
    /// A party whose members all type the same "go path" at once. In stock (WCCMMUD.DLL 1.11p) a text exit moves
    /// only the one who typed it (0x4504b9) and never ends following; a follower catches up on a one-second tick by
    /// the leader's trail of rooms (0x422b6b, 0x41d9ee). So any order works. Here the leader's step brings the
    /// followers at once, so a member's own copy of the command is dropped when it arrives just after, and a member
    /// who went first keeps following for a few seconds while the leader comes. MegaMud's leader says "@party go path"
    /// so every member's client types it, then steps itself: which lands first is down to each player's connection.
    /// </summary>
    public static class PartyTextExit
    {
        public static readonly TimeSpan OwnCopyWindow = TimeSpan.FromSeconds(3);
        public static readonly TimeSpan AheadWindow = TimeSpan.FromSeconds(5);

        internal static Func<DateTime> Clock = () => DateTime.UtcNow;

        /// <summary>The leader's step just brought this follower through an exit that answers to these words.</summary>
        public static void BroughtAlong(Player follower, string leader, IEnumerable<string> phrases)
            => follower.PartyBroughtAlong = (leader, phrases.ToArray(), Clock() + OwnCopyWindow);

        /// <summary>True once per pull: MegaMud says "@party go path" before each step, so the next one is a new step.</summary>
        public static bool TakeOwnCopy(Player player, string? leader, string command)
        {
            if (player.PartyBroughtAlong is not { } b || leader == null || Clock() >= b.Until
                || !leader.Equals(b.Leader, StringComparison.OrdinalIgnoreCase)
                || !b.Phrases.Contains(command.Trim(), StringComparer.OrdinalIgnoreCase))
                return false;
            player.PartyBroughtAlong = null;
            return true;
        }
    }
}

namespace mmudreborn.Server
{
    public partial class CommandParser
    {
        private bool IsOwnCopyOfPartyStep(string command)
            => !_world.IsPartyLeader(_player.Name)
               && PartyTextExit.TakeOwnCopy(_player, _world.GetPartyLeaderName(_player.Name), command);

        // A follower's own text exit: they stay in the party while the leader is right behind them (or right there).
        private async Task PartyCleanupAfterTextExitAsync(Room from)
        {
            _player.PartyAheadUntil = null;
            if (!_world.IsPartyLeader(_player.Name)
                && _world.GetPartyLeaderName(_player.Name) is { } leaderName
                && _world.FindOnlinePlayer(leaderName) is { IsUnconscious: false } leader)
            {
                if (GameWorld.InSameRoom(leader, _player))
                    return;
                if (leader.CurrentMapNumber == from.MapNumber && leader.CurrentRoomNumber == from.RoomNumber)
                {
                    _player.PartyAheadUntil = PartyTextExit.Clock() + PartyTextExit.AheadWindow;
                    return;
                }
            }
            await HandleIndependentPartyTravelCleanupAsync(_player, disbandLeader: false);
        }
    }

    public partial class GameWorld
    {
        internal static bool InSameRoom(Player a, Player b)
            => a.CurrentMapNumber == b.CurrentMapNumber && a.CurrentRoomNumber == b.CurrentRoomNumber;

        // The leader never came: a party can't span two rooms, so the one who went ahead stops following.
        private void CheckAheadOfPartyLeader(Player player)
        {
            if (player.PartyAheadUntil is not { } until)
                return;
            var leader = GetPartyLeaderName(player.Name) is { } name ? FindOnlinePlayer(name) : null;
            if (leader == null || ReferenceEquals(leader, player) || InSameRoom(leader, player))
            {
                player.PartyAheadUntil = null;
                return;
            }
            if (PartyTextExit.Clock() < until)
                return;
            player.PartyAheadUntil = null;
            if (TryLeaveParty(player, out var message, out _))
                SendToPlayer(player.Name, GameAnsi.PartyNotice(message));
        }
    }
}
