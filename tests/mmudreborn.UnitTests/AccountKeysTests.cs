using mmudreborn.Data.Models;
using mmudreborn.Game;
using mmudreborn.Server;
using mmudreborn.UnitTests.Fakes;
using Xunit;

namespace mmudreborn.UnitTests;

// Board-account keys (stock NOPLAYKY / GOSSKEY / AUCTKEY): NOMUD, gidiot, aidiot, and SYSOP KEYS.
public sealed class AccountKeysTests
{
    [Theory]
    [InlineData("NOMUD gidiot", "gidiot", true)]
    [InlineData("NOMUD gidiot", "GIDIOT", true)]     // keys are case-insensitive
    [InlineData("nomud", "NOMUD", true)]
    [InlineData("gidiotx", "gidiot", false)]         // whole keys only
    [InlineData("", "NOMUD", false)]
    public void Has_matches_whole_keys_ignoring_case(string keys, string key, bool has)
        => Assert.Equal(has, BbsAccountKeys.Has(keys, key));

    [Theory]
    [InlineData("gidiot  aidiot GIDIOT", "gidiot aidiot")]   // de-duplicated, order kept
    [InlineData("none", "")]
    [InlineData("  ", "")]
    public void Typed_lists_normalize(string typed, string expected)
    {
        Assert.True(BbsAccountKeys.TryNormalize(typed, out string keys, out _));
        Assert.Equal(expected, keys);
    }

    [Theory]
    [InlineData("gid-iot")]
    [InlineData("abcdefghijklmnop")]   // 16 characters
    public void Bad_keys_are_refused(string typed)
    {
        Assert.False(BbsAccountKeys.TryNormalize(typed, out _, out string bad));
        Assert.Equal(typed, bad);
    }

    [Fact]
    public async Task Gidiot_blocks_gossip_and_aidiot_auction_in_the_stock_words()
    {
        var (parser, client, _) = Build("gidiot aidiot");

        await parser.ProcessCommand("gossip hello all");
        await parser.ProcessCommand("auction selling a sword");

        Assert.Contains(client.Lines, l => l.Contains("You may not use gossip - please contact your sysop."));
        Assert.Contains(client.Lines, l => l.Contains("You may not use auction - please contact your sysop."));
        Assert.DoesNotContain(client.Lines, l => l.Contains("gossips:") || l.Contains("auctions:"));
    }

    [Fact]
    public async Task Without_the_key_or_as_a_sysop_the_channel_works()
    {
        var (parser, client, _) = Build("");
        await parser.ProcessCommand("gossip hello all");
        Assert.Contains(client.Lines, l => l.Contains("gossips:"));

        var (sysopParser, sysopClient, sysop) = Build("gidiot");
        sysop.IsSysop = true;
        await sysopParser.ProcessCommand("gossip hello all");
        Assert.Contains(sysopClient.Lines, l => l.Contains("gossips:"));
    }

    [Fact]
    public async Task Bare_gossip_still_toggles_with_the_key()
    {
        var (parser, client, _) = Build("gidiot");
        await parser.ProcessCommand("gossip");
        Assert.Contains(client.Lines, l => l.Contains("receive gossip messages"));
    }

    [Fact]
    public async Task Sysop_keys_sets_the_account_and_the_online_player()
    {
        var players = new InMemoryPlayerRepository();
        var accounts = new FakeAccountStore();
        accounts.Accounts["wren"] = new BbsUserAccount { UserName = "wren" };
        var db = new InMemoryGameDatabase();
        db.Rooms[(1, 1)] = new Room { MapNumber = 1, RoomNumber = 1 };
        var world = new GameWorld(db, players, accounts);
        var sysopClient = new RecordingGameClient();
        var sysop = new Player { Name = "Aldric", CurrentMapNumber = 1, CurrentRoomNumber = 1, CurrentHP = 100, MaxHP = 100, IsSysop = true, Client = sysopClient };
        var wren = new Player { Name = "Wren", BbsUserId = "wren", CurrentMapNumber = 1, CurrentRoomNumber = 1, CurrentHP = 100, MaxHP = 100, Client = new RecordingGameClient() };
        players.SavePlayer(wren);
        world.AddPlayer(sysop);
        world.AddPlayer(wren);
        var parser = new CommandParser(sysopClient, world, sysop);

        await parser.ProcessCommand("sysop keys wren gidiot GIDIOT aidiot");
        Assert.Equal("gidiot aidiot", accounts.Accounts["wren"].Keys);
        Assert.Equal("gidiot aidiot", wren.AccountKeys);

        await parser.ProcessCommand("sysop keys wren none");
        Assert.Equal("", accounts.Accounts["wren"].Keys);
        Assert.Equal("", wren.AccountKeys);
        Assert.Contains(sysopClient.Lines, l => l.Contains("keys: none"));
    }

    private static (CommandParser Parser, RecordingGameClient Client, Player Player) Build(string keys)
    {
        var db = new InMemoryGameDatabase();
        db.Rooms[(1, 1)] = new Room { MapNumber = 1, RoomNumber = 1 };
        var world = new GameWorld(db, new InMemoryPlayerRepository());
        var client = new RecordingGameClient();
        var player = new Player
        {
            Name = "Wren", CurrentMapNumber = 1, CurrentRoomNumber = 1, CurrentHP = 100, MaxHP = 100, Client = client,
            AccountKeys = keys, ReceiveGossipEnabled = true, ReceiveAuctionEnabled = true,
        };
        world.AddPlayer(player);
        return (new CommandParser(client, world, player), client, player);
    }

    /// <summary>A minimal board store: accounts by user name, with SetKeys.</summary>
    private sealed class FakeAccountStore : IBbsUserRepository
    {
        public Dictionary<string, BbsUserAccount> Accounts { get; } = new(StringComparer.OrdinalIgnoreCase);

        public bool SetKeys(string userName, string keys)
        {
            if (!Accounts.TryGetValue(userName, out var account))
                return false;
            account.Keys = keys;
            return true;
        }

        public BbsUserAccount? LoadUser(string userName) => Accounts.TryGetValue(userName, out var account) ? account : null;
        public BbsUserAccount? LoadUser(string userName, string password) => null;
        public bool UserExists(string userName) => Accounts.ContainsKey(userName);
        public string GetSettingText(string key, string defaultValue) => defaultValue;
        public void SetSettingText(string key, string value) { }
        public bool SetPassword(string userName, string newPasswordHash) => false;
        public bool SetDisplayName(string userName, string displayName) => false;
        public bool SetSysopStatus(string userName, bool isSysop) => false;
        public void SaveUser(BbsUserAccount account) { }
        public IReadOnlyList<BbsUserAccount> GetUsers() => Accounts.Values.ToList();
        public int SyncUsers(IReadOnlyCollection<BbsUserAccount> users, bool overwriteExistingPasswords = false) => 0;
    }
}
