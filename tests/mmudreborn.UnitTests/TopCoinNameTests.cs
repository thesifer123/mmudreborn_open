using System;
using mmudreborn.Game;
using mmudreborn.Server;
using mmudreborn.UnitTests.Fakes;
using Xunit;

namespace mmudreborn.UnitTests;

// The top coin's name (stock USRCURNM). It is a static, so these run alone.
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class TopCoinNameCollection { public const string Name = "TopCoinName"; }

[Collection(TopCoinNameCollection.Name)]
public sealed class TopCoinNameTests : IDisposable
{
    public void Dispose() => CurrencyHelper.SetTopCoinName(null);

    [Fact]
    public void Top_coin_takes_the_name_and_still_answers_to_runic()
    {
        CurrencyHelper.SetTopCoinName(null);
        Assert.True(CurrencyHelper.TopCoinIsStock);
        Assert.Equal("runic coin", CurrencyHelper.TopCoin(1));
        Assert.Equal("runic coins", CurrencyHelper.TopCoin(5));
        Assert.Equal("5 runic", $"5 {CurrencyHelper.TopCoinBare(5)}");

        CurrencyHelper.SetTopCoinName("dragon crowns");
        Assert.Equal("dragon crown", CurrencyHelper.TopCoin(1));
        Assert.Equal("dragon crowns", CurrencyHelper.TopCoin(5));
        Assert.Equal("dragon crowns", CurrencyHelper.TopCoinBare(5));

        foreach (var w in new[] { "r", "runic", "runics", "d", "dr", "dragon", "dragons", "dragon crown", "Dragon Crowns" })
            Assert.True(CurrencyHelper.IsTopCoinWord(w), w);
        foreach (var w in new[] { "gold", "crowns", "dragon gold", "runicx", "" })
            Assert.False(CurrencyHelper.IsTopCoinWord(w), w);

        CurrencyHelper.SetTopCoinName("  ");
        Assert.Equal("runic coin", CurrencyHelper.TopCoin(1));
        Assert.True(CurrencyHelper.TopCoinIsStock);
    }

    [Fact]
    public void The_name_is_stored_and_comes_back_with_the_world()
    {
        var repo = new InMemoryPlayerRepository();
        var world = new GameWorld(new InMemoryGameDatabase(), repo);
        Assert.True(CurrencyHelper.TopCoinIsStock);

        world.SetTopCoinName("dragon crowns");
        CurrencyHelper.SetTopCoinName(null);
        _ = new GameWorld(new InMemoryGameDatabase(), repo);
        Assert.Equal("dragon crowns", CurrencyHelper.TopCoinMany);

        world.SetTopCoinName(null);
        _ = new GameWorld(new InMemoryGameDatabase(), repo);
        Assert.True(CurrencyHelper.TopCoinIsStock);
    }
}
