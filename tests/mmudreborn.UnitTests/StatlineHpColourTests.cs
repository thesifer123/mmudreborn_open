using System.Threading.Tasks;
using mmudreborn.Data.Models;
using mmudreborn.Game;
using mmudreborn.Server;
using mmudreborn.UnitTests.Fakes;
using Xunit;

namespace mmudreborn.UnitTests;

// A custom statline's %h changes colour like the standard prompt's HP once the template has a %d before it, as stock:
// banded, then back to the default text colour. Without a %d, or after a %fN/%bN, it is plain.
public class StatlineHpColourTests
{
    [Fact]
    public void After_a_d_the_hp_is_banded_and_goes_red_at_a_quarter()
    {
        var p = new Player { CurrentHP = 20, MaxHP = 100 };
        Assert.Contains(MudAnsi.BrightRed + "20" + MudAnsi.White, Statline.Substitute(p, "%d[HP=%h/%H]:"));
        p.CurrentHP = -13;
        Assert.Contains(MudAnsi.BrightRed + "-13", Statline.Substitute(p, "%d%h"));
        p.CurrentHP = 40;
        Assert.Contains(MudAnsi.BrightWhite + "40" + MudAnsi.White, Statline.Substitute(p, "%d%h"));
    }

    [Fact]
    public void Without_a_d_or_after_a_colour_the_hp_is_plain()
    {
        var p = new Player { CurrentHP = 20, MaxHP = 100 };
        Assert.Equal("[HP=20/100]:", Statline.Substitute(p, "[HP=%h/%H]:"));
        Assert.Equal(MudAnsi.White + "\x1b[31m20", Statline.Substitute(p, "%d%f1%h"));
    }
}
