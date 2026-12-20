using mmudreborn.Game;

namespace mmudreborn.Server;

/// <summary>
/// The board-account keys stock MajorMUD names in MUGMMUD.MSG: NOPLAYKY (NOMUD, may not play), GOSSKEY (gidiot,
/// no gossip) and AUCTKEY (aidiot, no auction). The keys live on the board account (BbsUserAccount.Keys), so a
/// suicide and reroll does not shed them. Any other key is kept and does nothing.
/// </summary>
public static class AccountKeyNames
{
    public const string NoPlay = "NOMUD";
    public const string NoGossip = "gidiot";
    public const string NoAuction = "aidiot";
}

public partial class CommandParser
{
    /// <summary>True (and the stock line sent) when the account's key blocks this channel; sysops are exempt.</summary>
    private async Task<bool> AccountKeyBlocksChannelAsync(string key, string channel)
    {
        if (_player.IsSysop || !BbsAccountKeys.Has(_player.AccountKeys, key))
            return false;
        await _client.SendLineAsync($"You may not use {channel} - please contact your sysop.");
        return true;
    }

    /// <summary>SYSOP KEYS &lt;character&gt; [KEY ...|NONE]: show or set the keys of the character's board account.</summary>
    private async Task HandleSysopKeysAsync(string args)
    {
        var parts = (args ?? "").Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0)
        {
            await _client.SendLineAsync("Syntax: SYSOP KEYS <character> [KEY ...|NONE]");
            await _client.SendLineAsync($"Keys: {AccountKeyNames.NoPlay} (may not play), {AccountKeyNames.NoGossip} (no gossip), {AccountKeyNames.NoAuction} (no auction).");
            await _client.SendLineAsync("Example: SYSOP KEYS Bob gidiot");
            return;
        }

        var target = _world.PlayerRepo.LoadPlayerByName(Player.NormalizeNamePart(parts[0]));
        if (target == null || string.IsNullOrWhiteSpace(target.BbsUserId))
        {
            await _client.SendLineAsync($"Cannot find user {parts[0]}");
            return;
        }

        var repo = _world.BbsUserRepo;
        var account = repo?.LoadUser(target.BbsUserId);
        if (repo == null || account == null)
        {
            await _client.SendLineAsync($"{target.Name} has no board account ({target.BbsUserId}).");
            return;
        }

        if (parts.Length == 1)
        {
            await _client.SendLineAsync($"{target.Name} (account {account.UserName}) keys: {(account.Keys.Length == 0 ? "none" : account.Keys)}");
            return;
        }

        if (!BbsAccountKeys.TryNormalize(parts[1], out string keys, out string bad))
        {
            await _client.SendLineAsync($"'{bad}' is not a key: keys are 1-15 letters or digits.");
            return;
        }

        if (!repo.SetKeys(account.UserName, keys))
        {
            await _client.SendLineAsync($"Could not update {account.UserName}'s keys.");
            return;
        }

        var online = _world.GetAllOnlinePlayers()
            .FirstOrDefault(p => p.Name.Equals(target.Name, StringComparison.OrdinalIgnoreCase));
        if (online != null)
            online.AccountKeys = keys;
        Console.WriteLine($"[mmudreborn door] {_player.Name} set {account.UserName}'s keys to '{keys}'");
        await _client.SendLineAsync($"{target.Name} (account {account.UserName}) keys: {(keys.Length == 0 ? "none" : keys)}");
        if (online != null && BbsAccountKeys.Has(keys, AccountKeyNames.NoPlay))
            await _client.SendLineAsync($"{AccountKeyNames.NoPlay} takes effect the next time they enter the game.");
    }
}
