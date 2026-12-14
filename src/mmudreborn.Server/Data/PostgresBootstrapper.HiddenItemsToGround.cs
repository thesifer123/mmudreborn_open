using Npgsql;

namespace mmudreborn.Data;

// A room record's hidden-item list holds two kinds of thing. Most are room scenery (hills, walls, path: ItemType 3,
// not gettable), which belong there. The rest are real, gettable items: on a realm copied from a running game they are
// the loot players dropped or stashed that the nightly cleanup hid. The list is read as fixed room data: SEARCH listed
// those items, but GET only takes hidden items from the ground table, so they could be seen and never picked up (2,081
// items in 665 rooms on one realm). Every gettable entry moves into RoomGroundItems as a hidden item: SEARCH then rolls
// perception for each and reveals what it finds, GET takes the revealed ones, and a taken item is gone for good.
// Scenery stays in the room list.
//
// Runs at every start. Once a room's list holds scenery only there is nothing left to move, so later starts change
// nothing; a fresh realm import brings the items across once. If the realm is re-imported while moved copies still
// lie in a room, only the copies beyond those already hidden there are added, so a re-import does not double them.
public sealed partial class PostgresBootstrapper
{
    private const string HiddenItemsToGroundClassifySql = @"
        WITH src AS (
            SELECT r.""Map Number"" AS m, r.""Room Number"" AS rm, t.ord, btrim(t.tok) AS tok
            FROM game_data.""Rooms"" r
            CROSS JOIN LATERAL unnest(string_to_array(r.""HiddenItems"", ',')) WITH ORDINALITY AS t(tok, ord)
            WHERE r.""HiddenItems"" ~ '[1-9]'
        ),
        classified AS (
            SELECT s.m, s.rm, s.ord, s.tok,
                   CASE WHEN s.tok ~ '^[0-9]+$' THEN s.tok::int ELSE 0 END AS id,
                   COALESCE(s.tok ~ '^[0-9]+$' AND s.tok::int > 0 AND i.""Gettable"" <> 0 AND i.""ItemType"" <> 3, false) AS movable
            FROM src s
            LEFT JOIN game_data.""Items"" i ON s.tok ~ '^[0-9]+$' AND i.""Number"" = s.tok::int
        )";

    private const string HiddenItemsToGroundMoveSql = HiddenItemsToGroundClassifySql + @",
        numbered AS (
            SELECT m, rm, ord, id, row_number() OVER (PARTITION BY m, rm, id ORDER BY ord) AS k
            FROM classified WHERE movable
        ),
        have AS (
            SELECT MapNumber, RoomNumber, ItemId, count(*) AS c
            FROM RoomGroundItems WHERE IsHidden <> 0 GROUP BY MapNumber, RoomNumber, ItemId
        ),
        tomove AS (
            SELECT n.m, n.rm, n.ord, n.id
            FROM numbered n
            LEFT JOIN have h ON h.MapNumber = n.m AND h.RoomNumber = n.rm AND h.ItemId = n.id
            WHERE n.k > COALESCE(h.c, 0)
        ),
        base AS (
            SELECT MapNumber, RoomNumber, max(Sequence) AS s FROM RoomGroundItems GROUP BY MapNumber, RoomNumber
        )
        INSERT INTO RoomGroundItems (MapNumber, RoomNumber, Sequence, ItemId, IsHidden)
        SELECT t.m, t.rm, COALESCE(b.s, -1) + row_number() OVER (PARTITION BY t.m, t.rm ORDER BY t.ord), t.id, 1
        FROM tomove t
        LEFT JOIN base b ON b.MapNumber = t.m AND b.RoomNumber = t.rm";

    private const string HiddenItemsToGroundStripSql = HiddenItemsToGroundClassifySql + @",
        kept AS (
            SELECT m, rm,
                   COALESCE(string_agg(tok, ',' ORDER BY ord) FILTER (WHERE NOT movable AND id > 0), '') AS list
            FROM classified
            GROUP BY m, rm
            HAVING bool_or(movable)
        )
        UPDATE game_data.""Rooms"" r
        SET ""HiddenItems"" = k.list
        FROM kept k
        WHERE r.""Map Number"" = k.m AND r.""Room Number"" = k.rm";

    private static void MoveGettableHiddenItemsToGround(NpgsqlConnection conn)
    {
        using var tx = conn.BeginTransaction();
        int moved, rooms;
        using (var cmd = new NpgsqlCommand(HiddenItemsToGroundMoveSql, conn, tx))
            moved = cmd.ExecuteNonQuery();
        using (var cmd = new NpgsqlCommand(HiddenItemsToGroundStripSql, conn, tx))
            rooms = cmd.ExecuteNonQuery();
        tx.Commit();
        if (rooms > 0)
            Console.WriteLine($"Moved {moved} gettable hidden items from {rooms} room records to the ground as hidden items");
    }
}
