using mmudreborn.Game;

namespace mmudreborn.Server;

// Stock MUGMMUD.MSG INACTIVE: a player who types no command for this many seconds is logged off with stock's line,
// as a normal exit (no drop-carrier penalty). 0 (the default) never logs anyone off.
public partial class GameWorld
{
    public const string InactiveLogOffLine = "You have been inactive for too long.   Bye!";

    public int InactiveSeconds { get; private set; }

    private void LoadInactiveSetting()
        => InactiveSeconds = Math.Max(0, PlayerRepo.GetServerSettingInt("InactiveSeconds", 0));

    public void SetInactiveSeconds(int seconds)
    {
        InactiveSeconds = Math.Max(0, seconds);
        PlayerRepo.SetServerSettingInt("InactiveSeconds", InactiveSeconds);
    }

    public static bool IsIdledOut(DateTime lastInputUtc, DateTime utcNow, int limitSeconds)
        => limitSeconds > 0 && lastInputUtc != default && (utcNow - lastInputUtc).TotalSeconds >= limitSeconds;

    // Run on the slow tick. Closing the line lets the session save and leave as it does on QUIT.
    internal bool LogOffIfIdle(Player player, DateTime utcNow)
    {
        if (player.IdledOut || !IsIdledOut(player.LastInputUtc, utcNow, InactiveSeconds))
            return false;

        player.IdledOut = true;
        SendToPlayer(player.Name, InactiveLogOffLine, reprompt: false);
        player.Client?.Disconnect();
        return true;
    }
}
