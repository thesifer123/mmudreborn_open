using System.Threading.Tasks;
using mmudreborn.Data.Models;
using mmudreborn.Game;
using mmudreborn.Server;
using mmudreborn.UnitTests.Fakes;
using Xunit;

namespace mmudreborn.UnitTests;

// A custom statline's %h changes colour like the standard prompt's HP at half and below.
public class StatlineHpColourTests
{
    [Fact]
    public void A_custom_statline_hp_goes_red_at_a_quarter_and_stays_plain_above_half()
    {
        var p = new Player { CurrentHP = 20, MaxHP = 100 };
        Assert.Contains(MudAnsi.BrightRed + "20", Statline.Substitute(p, "[HP=%h/%H]:"));
        p.CurrentHP = -13;
        Assert.Contains(MudAnsi.BrightRed + "-13", Statline.Substitute(p, "%h"));
        p.CurrentHP = 60;
        Assert.Equal("[HP=60/100]:", Statline.Substitute(p, "[HP=%h/%H]:"));
    }
}
