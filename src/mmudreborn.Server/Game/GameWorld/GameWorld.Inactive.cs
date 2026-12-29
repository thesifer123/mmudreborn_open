using mmudreborn.Game;

namespace mmudreborn.Server;

// INACTIVE (stock CNF option): every INACTIVE seconds the board looks at each player. One who has typed nothing
// since the last look is logged off with the stock line, as a normal exit (no drop-carrier penalty); everyone
// else is marked for the next look. So a silent player goes after between one and two INACTIVE periods. Sysops
// are exempt. 0 (not a stock value) never logs anyone off.
public partial class GameWorld
{
    public const int InactiveDefaultSeconds = 5000;
    public const int InactiveMinSeconds = 60;
    public const int InactiveMaxSeconds = 32000;
    public const string InactiveLogOffLine = "You have been inactive for too long.   Bye!";

    private DateTime _nextInactiveSweepUtc;

    public int InactiveSeconds { get; private set; }

    public static bool IsValidInactiveSeconds(int seconds)
        => seconds == 0 || seconds is >= InactiveMinSeconds and <= InactiveMaxSeconds;

    private void LoadInactiveSetting()
    {
        int stored = PlayerRepo.GetServerSettingInt("InactiveSeconds", InactiveDefaultSeconds);
        InactiveSeconds = IsValidInactiveSeconds(stored) ? stored : InactiveDefaultSeconds;
        _nextInactiveSweepUtc = DateTime.UtcNow.AddSeconds(InactiveSeconds);
    }

    public void SetInactiveSeconds(int seconds)
    {
        InactiveSeconds = seconds;
        _nextInactiveSweepUtc = DateTime.UtcNow.AddSeconds(seconds);
        PlayerRepo.SetServerSettingInt("InactiveSeconds", InactiveSeconds);
    }

    internal void LogOffInactivePlayers(DateTime utcNow)
    {
        if (InactiveSeconds <= 0 || utcNow < _nextInactiveSweepUtc)
            return;
        _nextInactiveSweepUtc = utcNow.AddSeconds(InactiveSeconds);

        foreach (var player in _onlinePlayers.Values)
        {
            // The TRAIN STATS editor reads its keys without going through ProcessCommand, so it can't clear the mark.
            if (player.IdledOut || player.IsOutOfRealm)
                continue;

            if (!player.SilentSinceInactiveSweep || player.IsSysop)
            {
                player.SilentSinceInactiveSweep = true;
                continue;
            }

            player.IdledOut = true;
            SendToPlayer(player.Name, InactiveLogOffLine, reprompt: false);
            player.Client?.Disconnect();   // the session then saves and leaves as it does on QUIT
        }
    }
}
