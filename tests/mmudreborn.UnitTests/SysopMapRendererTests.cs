using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using mmudreborn.Data.Models;
using mmudreborn.Server;
using Xunit;

namespace mmudreborn.UnitTests;

public class SysopMapRendererTests
{
    private static readonly Regex Ansi = new(@"\x1b\[[0-9;]*m");

    private static List<string> Draw(Dictionary<int, Room> rooms, int start)
        => SysopMapRenderer.Render(rooms[start], k => k.Map == 1 && rooms.TryGetValue(k.Room, out var r) ? r : null)
            .Select(l => Ansi.Replace(l, "")).ToList();

    private static Room R(int n, string name = "x") => new() { MapNumber = 1, RoomNumber = n, Name = name };

    [Fact]
    public void A_cross_is_drawn_with_links_and_you_in_the_middle()
    {
        // 1 in the middle; 2 north, 3 south, 4 east, 5 west, all two-way.
        var rooms = new Dictionary<int, Room> { [1] = R(1, "Square"), [2] = R(2), [3] = R(3), [4] = R(4), [5] = R(5) };
        rooms[1].N = "1/2"; rooms[2].S = "1/1";
        rooms[1].S = "1/3"; rooms[3].N = "1/1";
        rooms[1].E = "1/4"; rooms[4].W = "1/1";
        rooms[1].W = "1/5"; rooms[5].E = "1/1";

        var lines = Draw(rooms, 1);
        Assert.Equal("[SYSOP MAP] 1/1 Square", lines[0]);
        var map = lines.Skip(1).Take(lines.Count - 2).ToList();
        Assert.Equal(new[]
        {
            "     *",
            "     |",
            "     |",
            "  *--X--*",
            "     |",
            "     |",
            "     *",
        }, map);
        Assert.StartsWith("X you", lines[^1]);
    }

    [Fact]
    public void Shops_lairs_stairs_diagonals_and_stubs()
    {
        var rooms = new Dictionary<int, Room>
        {
            [1] = R(1), [2] = R(2), [3] = R(3), [4] = R(4),
        };
        rooms[2].RoomType = Room.ShopRoomType;          // a shop to the east
        rooms[3].RoomType = 3;                           // a lair to the northeast
        rooms[4].U = "1/9";                              // stairs to the west, in a lair: the stairs show
        rooms[4].RoomType = 3;
        rooms[1].E = "1/2"; rooms[2].W = "1/1";
        rooms[1].NE = "1/3"; rooms[3].SW = "1/1";
        rooms[1].W = "1/4"; rooms[4].E = "1/1";
        rooms[2].E = "2/7";                              // to another map: a stub

        var map = Draw(rooms, 1).Skip(1).ToList();
        Assert.Equal("        L", map[0]);
        Assert.Equal("       /", map[1]);
        Assert.Equal("      /", map[2]);
        Assert.Equal("  +--X--S-", map[3]);
    }

    [Fact]
    public void A_room_that_only_regenerates_monsters_is_a_plain_room_not_a_lair()
    {
        var rooms = new Dictionary<int, Room> { [1] = R(1), [2] = R(2) };
        rooms[2].MaxRegen = 3;                           // Stormcrown's Rocky Path: regen, room type 0
        rooms[1].E = "1/2"; rooms[2].W = "1/1";
        var map = Draw(rooms, 1).Skip(1).ToList();
        Assert.Equal("X--*", map[0].Trim());
    }

    [Fact]
    public void A_room_that_does_not_fit_the_grid_gets_a_stub()
    {
        // 1 east to 2, 2 north to 3, 3 west to 4 -- and 1 north also leads to 5, so 4 (which would land on 5's spot) doesn't fit.
        var rooms = new Dictionary<int, Room> { [1] = R(1), [2] = R(2), [3] = R(3), [4] = R(4), [5] = R(5) };
        rooms[1].E = "1/2"; rooms[2].N = "1/3"; rooms[3].W = "1/4"; rooms[1].N = "1/5";
        var map = Draw(rooms, 1).Skip(1).ToList();
        // 5 above you, 3 above 2; 3's west exit is a one-character stub, not a link to 5.
        Assert.Equal(new[] { "  * -*", "  |  |", "  |  |", "  X--*" }, map.Take(4).ToArray());
    }
}
