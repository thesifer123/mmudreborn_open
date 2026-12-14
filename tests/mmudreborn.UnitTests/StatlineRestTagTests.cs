using System.Threading.Tasks;
using mmudreborn.Data.Models;
using mmudreborn.Game;
using mmudreborn.Server;
using mmudreborn.UnitTests.Fakes;
using Xunit;

namespace mmudreborn.UnitTests;

// A custom statline's %r shows the meditate state as well as resting.
public class StatlineRestTagTests
{
    [Fact]
    public void The_statline_rest_tag_shows_meditating()
    {
        var p = new Player { IsMeditating = true };
        Assert.Contains("(Meditating)", Statline.Substitute(p, "[HP=%h]%r:"));
        p.IsMeditating = false;
        p.IsResting = true;
        Assert.Contains("(Resting)", Statline.Substitute(p, "%r"));
    }
}
