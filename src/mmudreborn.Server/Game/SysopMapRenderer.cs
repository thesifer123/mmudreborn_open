using mmudreborn.Data.Models;

namespace mmudreborn.Server;

/// <summary>
/// SYSOP MAP drawn the way stock MajorMUD's is: rooms three columns and three rows apart, joined by
/// "--" and "|" (and "/" "\" for the diagonals, which stock left out), "X" where you stand, "S" a shop, "L" a lair,
/// a one-character stub where an exit leads off the drawing (past its edge, to another map, or to a room that doesn't
/// fit the grid). Reborn's own drew a "#" per room within five steps with no links, so you couldn't see the paths.
/// This adds "+" for a room with an up or down exit, the room's number and name above, and a legend below.
/// </summary>
public static class SysopMapRenderer
{
    public const int RadiusX = 8, RadiusY = 3;
    private const int LairRoomType = 3;

    private const string Link = "\x1b[0;32m", RoomC = "\x1b[0;37m", You = "\x1b[1;37m", ShopC = "\x1b[1;36m",
        LairC = "\x1b[0;33m", StairC = "\x1b[1;35m", Grey = "\x1b[0;37m", Reset = "\x1b[0m";

    private static readonly (string Dir, int Dx, int Dy)[] Planar =
    [
        ("north", 0, 1), ("south", 0, -1), ("east", 1, 0), ("west", -1, 0),
        ("northeast", 1, 1), ("northwest", -1, 1), ("southeast", 1, -1), ("southwest", -1, -1),
    ];

    /// <summary>The map around <paramref name="start"/>, one string per line (header, drawing, legend), in colour.</summary>
    public static List<string> Render(Room start, Func<(int Map, int Room), Room?> getRoom, int rx = RadiusX, int ry = RadiusY)
    {
        var at = new Dictionary<(int Map, int Room), (int X, int Y)>();
        var taken = new Dictionary<(int X, int Y), Room>();
        var startKey = (start.MapNumber, start.RoomNumber);
        at[startKey] = (0, 0);
        taken[(0, 0)] = start;
        var queue = new Queue<Room>();
        queue.Enqueue(start);

        while (queue.Count > 0)
        {
            var room = queue.Dequeue();
            var (x, y) = at[(room.MapNumber, room.RoomNumber)];
            foreach (var (dir, dx, dy) in Planar)
            {
                if (!room.GetExits().TryGetValue(dir, out var exit) || exit.Map != start.MapNumber) continue;
                var key = (exit.Map, exit.Room);
                var pos = (X: x + dx, Y: y + dy);
                if (at.ContainsKey(key) || Math.Abs(pos.X) > rx || Math.Abs(pos.Y) > ry || taken.ContainsKey(pos)) continue;
                var next = getRoom(key);
                if (next == null) continue;
                at[key] = pos;
                taken[pos] = next;
                queue.Enqueue(next);
            }
        }

        // Canvas: room (x, y) sits at column (x + rx) * 3 + 1, row (ry - y) * 3 + 1, leaving a margin for the stubs.
        int width = rx * 6 + 3, height = ry * 6 + 3;
        var ch = new char[height, width];
        var col = new string[height, width];
        for (int r = 0; r < height; r++)
            for (int c = 0; c < width; c++) { ch[r, c] = ' '; col[r, c] = ""; }

        void Put(int r, int c, char g, string colour)
        {
            if (r < 0 || r >= height || c < 0 || c >= width) return;
            char old = ch[r, c];
            if (old == ' ' || old == g) { ch[r, c] = g; col[r, c] = colour; }
            else if ((old == '/' && g == '\\') || (old == '\\' && g == '/')) { ch[r, c] = 'x'; col[r, c] = colour; }
        }

        foreach (var (pos, room) in taken)
        {
            int r0 = (ry - pos.Y) * 3 + 1, c0 = (pos.X + rx) * 3 + 1;
            var exits = room.GetExits();
            foreach (var (dir, dx, dy) in Planar)
            {
                if (!exits.TryGetValue(dir, out var exit)) continue;
                var npos = (pos.X + dx, pos.Y + dy);
                bool joined = taken.TryGetValue(npos, out var other)
                              && other.MapNumber == exit.Map && other.RoomNumber == exit.Room;
                char g = dx == 0 ? '|' : dy == 0 ? '-' : (dx == dy ? '/' : '\\');
                int steps = joined ? 2 : 1;   // a joined pair gets the full link; an exit going elsewhere, a stub
                for (int s = 1; s <= steps; s++)
                    Put(r0 - dy * s, c0 + dx * s, g, Link);
            }
        }

        foreach (var (pos, room) in taken)
        {
            int r0 = (ry - pos.Y) * 3 + 1, c0 = (pos.X + rx) * 3 + 1;
            var exits = room.GetExits();
            bool stairs = exits.ContainsKey("up") || exits.ContainsKey("down");
            // A lair is room type 3, as MME marks it. MaxRegen > 0 (any room that can regenerate monsters) put an
            // "L" on nearly every outdoor room and hid the stairs (2026-12-14). Stairs come before the lair mark;
            // a lair with stairs is a "+" in the lair colour.
            bool lair = room.RoomType == LairRoomType;
            (char g, string c) = pos == (0, 0) ? ('X', You)
                : room.IsShopRoom ? ('S', ShopC)
                : stairs ? ('+', lair ? LairC : StairC)
                : lair ? ('L', LairC)
                : ('*', RoomC);
            ch[r0, c0] = g;
            col[r0, c0] = c;
        }

        // Crop to what was drawn, keeping a two-space indent.
        int top = height, bottom = -1, left = width, right = -1;
        for (int r = 0; r < height; r++)
            for (int c = 0; c < width; c++)
                if (ch[r, c] != ' ')
                {
                    top = Math.Min(top, r); bottom = Math.Max(bottom, r);
                    left = Math.Min(left, c); right = Math.Max(right, c);
                }

        var lines = new List<string> { $"{Grey}[SYSOP MAP] {start.MapNumber}/{start.RoomNumber} {start.Name}{Reset}" };
        for (int r = top; r <= bottom; r++)
        {
            var sb = new System.Text.StringBuilder("  ");
            string current = "";
            int last = right;
            while (last >= left && ch[r, last] == ' ') last--;
            for (int c = left; c <= last; c++)
            {
                if (ch[r, c] != ' ' && col[r, c] != current) { sb.Append(col[r, c]); current = col[r, c]; }
                sb.Append(ch[r, c]);
            }
            if (current.Length > 0) sb.Append(Reset);
            lines.Add(sb.ToString());
        }
        lines.Add($"{You}X{Grey} you  {RoomC}*{Grey} room  {ShopC}S{Grey} shop  {LairC}L{Grey} lair  {StairC}+{Grey} up/down ({LairC}+{Grey} in a lair)  {Link}-- | / \\{Grey} exits, a stub leads off the map{Reset}");
        return lines;
    }
}
