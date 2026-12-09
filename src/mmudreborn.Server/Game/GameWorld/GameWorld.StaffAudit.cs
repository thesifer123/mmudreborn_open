namespace mmudreborn.Server;

// Staff GOD notices, told at the end of the daily cleanup (Game/StaffAudit.cs).
public partial class GameWorld
{
    /// <summary>Server setting STAFFGODGOSSIP (default on).</summary>
    public bool StaffGodGossipEnabled { get; private set; } = true;

    private void LoadStaffGodGossipSetting()
        => StaffGodGossipEnabled = PlayerRepo.GetServerSettingInt(StaffAudit.SettingKey, 1) != 0;

    private void AnnounceStaffAudit()
    {
        if (!StaffGodGossipEnabled) return;
        List<string> notices; int more;
        try { (notices, more) = PlayerRepo.TakeStaffAudit(StaffAudit.MaxLines); }
        catch (Exception ex) { Console.WriteLine($"Staff notices not read: {ex.Message}"); return; }

        foreach (var line in StaffAudit.GossipLines(notices, more))
        {
            foreach (var player in GetAllOnlinePlayers())
                SendToPlayer(player.Name, line);
            Console.WriteLine($"Cleanup gossip: {System.Text.RegularExpressions.Regex.Replace(line, "\x1b\\[[0-9;]*m", "")}");
        }
    }
}
