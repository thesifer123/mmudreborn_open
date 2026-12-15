namespace mmudreborn.Server;

// Staff GOD notices, the recording side (Game/StaffAudit.cs).
public partial class CommandParser
{
    // The verb as the player typed it (SYS / SYSOP), so the notice reads the way the command was entered.
    private string _typedVerb = "";

    private void RecordStaffGod(string args)
    {
        if (!_world.StaffGodGossipEnabled) return;
        string verb = string.IsNullOrWhiteSpace(_typedVerb) ? "SYSOP" : _typedVerb;
        string text = StaffAudit.GodText(_player.Name, $"{verb} {args}");
        try
        {
            _world.PlayerRepo.AddStaffAudit(StaffAudit.GodSource, text);
            Console.WriteLine($"Staff notice: {text}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Staff notice not kept ({ex.Message}): {text}");
        }
    }
}
