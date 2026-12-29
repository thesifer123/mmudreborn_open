using System;
using mmudreborn.Data.Models;
using mmudreborn.Game;
using mmudreborn.Server;
using mmudreborn.UnitTests.Fakes;
using Xunit;

namespace mmudreborn.UnitTests;

// The daily cleanup's coin sweep (COINSWP / GCOINSW): off by default; when set, dropped coins of that type and
// lower come off every floor, gang houses as GCOINSW says, and a room's own placed coins stay.
public sealed class CleanupCoinSweepTests
{
    private static readonly (int Map, int Room) Floor = (1, 1);
    private static readonly (int Map, int Room) Stash = (1, 2);
    private static readonly (int Map, int Room) Shrine = (1, 3);   // its own 87 copper, never visited
    private static readonly (int Map, int Room) House = (1, 4);    // a gang house room

    private static GameWorld CreateWorld()
    {
        var db = new InMemoryGameDatabase();
        Room R((int Map, int Room) k, string name) => new() { MapNumber = k.Map, RoomNumber = k.Room, Name = name, Description = "x" };
        db.Rooms[Floor] = R(Floor, "Path");
        db.Rooms[Stash] = R(Stash, "Alley");
        var shrine = R(Shrine, "Shrine"); shrine.GroundCurrency = 87; db.Rooms[Shrine] = shrine;
        var house = R(House, "Gang Hall"); house.GangHouseId = 3; db.Rooms[House] = house;
        return new GameWorld(db, new InMemoryPlayerRepository());
    }

    private static long Vis(GameWorld w, (int Map, int Room) k, long denom) => w.GetVisibleGroundCurrencyDenominationCount(k.Map, k.Room, denom);
    private static long Hid(GameWorld w, (int Map, int Room) k, long denom) => w.GetHiddenGroundCurrencyDenominationCount(k.Map, k.Room, denom);

    [Fact]
    public void The_sweep_is_off_by_default()
    {
        var w = CreateWorld();
        Assert.Equal(0, w.CleanupCoinSweep);
        Assert.False(w.CleanupCoinSweepGangHouses);
        w.DropCurrencyInRoom(Floor.Map, Floor.Room, runic: 0, platinum: 0, gold: 4, silver: 6, copper: 9);
        w.RunDailyCleanup(DateTime.UtcNow);
        Assert.Equal(9, Hid(w, Floor, 1));
        Assert.Equal(6, Hid(w, Floor, CurrencyHelper.CopperPerSilver));
    }

    [Fact]
    public void Copper_sweeps_dropped_copper_everywhere_and_keeps_a_rooms_own_coins()
    {
        var w = CreateWorld();
        w.SetCleanupCoinSweep(1);                   // COPPER
        w.SetCleanupCoinSweepGangHouses(true);
        w.DropCurrencyInRoom(Floor.Map, Floor.Room, runic: 0, platinum: 0, gold: 4, silver: 6, copper: 9);
        w.DropCurrencyInRoom(House.Map, House.Room, runic: 0, platinum: 0, gold: 0, silver: 0, copper: 5);
        Assert.Equal(87, w.GetVisibleGroundCurrency(Shrine.Map, Shrine.Room));   // seeds 8 silver 7 copper
        w.DropCurrencyInRoom(Shrine.Map, Shrine.Room, runic: 0, platinum: 0, gold: 0, silver: 0, copper: 3);

        w.RunDailyCleanup(DateTime.UtcNow);

        Assert.Equal(0, Hid(w, Floor, 1));
        Assert.Equal(6, Hid(w, Floor, CurrencyHelper.CopperPerSilver));
        Assert.Equal(4, Hid(w, Floor, CurrencyHelper.CopperPerGold));
        Assert.Equal(0, Vis(w, House, 1) + Hid(w, House, 1));                   // gang houses too
        Assert.Equal(7, Vis(w, Shrine, 1));                                     // its own copper stays
        Assert.Equal(0, Hid(w, Shrine, 1));
    }

    [Fact]
    public void The_sweep_follows_coinswp_and_gcoinsw()
    {
        var w = CreateWorld();
        w.SetCleanupCoinSweep(2);                   // SILVER
        w.SetCleanupCoinSweepGangHouses(false);
        w.DropCurrencyInRoom(Floor.Map, Floor.Room, runic: 0, platinum: 0, gold: 4, silver: 6, copper: 9);
        w.DropCurrencyInRoom(House.Map, House.Room, runic: 0, platinum: 0, gold: 0, silver: 0, copper: 5);
        w.RunDailyCleanup(DateTime.UtcNow);
        Assert.Equal(0, Hid(w, Floor, CurrencyHelper.CopperPerSilver));
        Assert.Equal(4, Hid(w, Floor, CurrencyHelper.CopperPerGold));
        Assert.Equal(5, Vis(w, House, 1) + Hid(w, House, 1));                   // gang house left alone

        w.SetCleanupCoinSweep(0);                   // NONE
        w.DropCurrencyInRoom(Stash.Map, Stash.Room, runic: 0, platinum: 0, gold: 0, silver: 0, copper: 2);
        w.RunDailyCleanup(DateTime.UtcNow);
        Assert.Equal(2, Hid(w, Stash, 1));
    }

    [Fact]
    public void The_settings_are_stored()
    {
        var repo = new InMemoryPlayerRepository();
        var w = new GameWorld(new InMemoryGameDatabase(), repo);
        w.SetCleanupCoinSweep(3);
        w.SetCleanupCoinSweepGangHouses(true);
        var again = new GameWorld(new InMemoryGameDatabase(), repo);
        Assert.Equal(3, again.CleanupCoinSweep);
        Assert.True(again.CleanupCoinSweepGangHouses);
    }
}
