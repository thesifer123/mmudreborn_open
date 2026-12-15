namespace mmudreborn.Server;

/// <summary>
/// Staff GOD notices: every SYSOP GOD a staff member types (full or tester sysop, after the access checks) is kept in
/// the StaffAudit table as "Sysop GOD Power Used: &lt;who&gt; - &lt;the command as typed, upper case&gt;", and at the end
/// of the daily cleanup each notice not yet told is gossiped to everyone online as the Sysop, oldest first, at most
/// 40, then "...and N more staff notices (see the server log).". Rows survive a restart. Only GOD is announced; the
/// rest of SYSOP stays quiet. Server setting STAFFGODGOSSIP (default 0 = off, nothing recorded or told; SYSOP CONFIGURE STAFFGODGOSSIP ON).
/// </summary>
public static class StaffAudit
{
    public const string SettingKey = "STAFFGODGOSSIP";
    public const int MaxLines = 40;
    public const string GodSource = "god";

    /// <summary>The command as typed, upper case, single-spaced, with who used it.</summary>
    public static string GodText(string who, string typedLine)
    {
        var sb = new System.Text.StringBuilder();
        foreach (char raw in typedLine ?? "")
        {
            if (raw < ' ') continue;
            if (raw == ' ' && (sb.Length == 0 || sb[^1] == ' ')) continue;
            sb.Append(char.ToUpperInvariant(raw));
        }
        return $"Sysop GOD Power Used: {(string.IsNullOrWhiteSpace(who) ? "Sysop" : who)} - {sb.ToString().TrimEnd()}";
    }

    /// <summary>The gossip lines for the notices taken, plus the overflow line when more were left.</summary>
    public static List<string> GossipLines(IReadOnlyList<string> notices, int more)
    {
        var lines = notices.Select(Gossip).ToList();
        if (more > 0) lines.Add(Gossip($"...and {more} more staff notices (see the server log)."));
        return lines;
    }

    // "Sysop gossips: " in white on black, the notice in magenta, like a gossip line.
    private static string Gossip(string msg) => $"\x1b[0;37;40mSysop gossips: \x1b[0;35m{msg}\x1b[0m";
}
