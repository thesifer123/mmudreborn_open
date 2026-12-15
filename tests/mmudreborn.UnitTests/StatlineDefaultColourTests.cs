using System.Threading.Tasks;
using mmudreborn.Data.Models;
using mmudreborn.Game;
using mmudreborn.Server;
using mmudreborn.UnitTests.Fakes;
using Xunit;

namespace mmudreborn.UnitTests;

// A custom statline starts from the default text colour, as stock's every prompt does, so it never inherits the
// previous line's colour.
public class StatlineDefaultColourTests
{
    [Fact]
    public void A_custom_statline_starts_from_default_colours()
    {
        var p = new Player { CurrentHP = 60, MaxHP = 100, StatlineMode = Statline.ModeCustom, CustomStatline = "[HP=%h]:" };
        Assert.StartsWith(MudAnsi.LinePreamble + MudAnsi.White + "[HP=60]", Statline.Render(p, "STANDARD"));
    }
}
