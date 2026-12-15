using mmudreborn.Server;
using Xunit;

namespace mmudreborn.UnitTests;

// The daily cleanup's CleanupTime is the server's local clock time (it used to be read as UTC).
public sealed class DailyCleanupLocalTimeTests
{
    [Fact]
    public void Cleanup_time_is_the_servers_local_clock()
    {
        var central = TimeZoneInfo.CreateCustomTimeZone("test-6", TimeSpan.FromHours(-6), "test-6", "test-6");
        var four = new TimeOnly(4, 0);

        // 03:00 local: today's 04:00 local, 10:00 UTC (it used to fire at 04:00 UTC = 22:00 local the evening before).
        Assert.Equal(new DateTime(2026, 12, 9, 10, 0, 0, DateTimeKind.Utc),
            GameWorld.CalculateNextCleanupUtc(four, new DateTime(2026, 12, 9, 9, 0, 0, DateTimeKind.Utc), central));
        // 05:00 local: tomorrow's.
        Assert.Equal(new DateTime(2026, 12, 10, 10, 0, 0, DateTimeKind.Utc),
            GameWorld.CalculateNextCleanupUtc(four, new DateTime(2026, 12, 9, 11, 0, 0, DateTimeKind.Utc), central));
    }

    [Fact]
    public void A_cleanup_time_inside_the_spring_forward_gap_runs_when_the_clock_resumes()
    {
        var chicago = TimeZoneInfo.FindSystemTimeZoneById("America/Chicago");
        // 2026-03-08 01:00 CST; 02:30 does not exist that night, so it runs at 03:00 CDT = 08:00 UTC.
        Assert.Equal(new DateTime(2026, 3, 8, 8, 0, 0, DateTimeKind.Utc),
            GameWorld.CalculateNextCleanupUtc(new TimeOnly(2, 30), new DateTime(2026, 3, 8, 7, 0, 0, DateTimeKind.Utc), chicago));
    }
}
