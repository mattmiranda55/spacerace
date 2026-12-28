using System;
using System.Linq;
using Xunit;
using static SpaceRace.Flight.Tests.Help;

namespace SpaceRace.Flight.Tests;

public class PlumeTests
{
    private static readonly EngineSpec Ground = new() { Thrust = 8_800_000, RatedAt = RatedAt.SeaLevel, IspSeaLevel = 285, IspVacuum = 311, MinThrottle = 0.2, Engines = 16 };
    private static readonly EngineSpec Space = new() { Thrust = 300_000, RatedAt = RatedAt.Vacuum, IspSeaLevel = 192, IspVacuum = 320, MinThrottle = 0.4 };

    [Fact]
    public void AGroundEngineNearlyMatchesTheAirOnTheGround()
    {
        Plume plume = Plume.Of(Ground, 1, 1);
        Assert.InRange(plume.Spread, 0.85, 1.1);
        // Pictures of real clusters show the first bright shock about two bells down.
        Assert.InRange(plume.First, 1.5, 2.5);
        Assert.InRange(plume.Apart, 2.5, 4);
        Assert.InRange(plume.Clear, 0.6, 1);
    }

    [Fact]
    public void ThinnerAirStretchesTheDiamondsAndTheyFade()
    {
        Plume[] up = new[] { 1, 0.5, 0.2, 0.05, 0.01 }.Select(air => Plume.Of(Ground, 1, air)).ToArray();
        for (int i = 1; i < up.Length; i++)
        {
            Assert.True(up[i].Apart > up[i - 1].Apart);
            Assert.True(up[i].Spread > up[i - 1].Spread);
        }
        Assert.Equal(0, up[^1].Clear, 9);
        Assert.True(up[3].Clear < 0.2);
    }

    [Fact]
    public void ThrottlingDownPullsTheDiamondsCloser() =>
        Assert.True(Plume.Of(Ground, 0.4, 1).Apart < Plume.Of(Ground, 1, 1).Apart * 0.85);

    [Fact]
    public void TheFirstDiamondFollowsTheRootOfThePressures()
    {
        double full = Plume.Of(Ground, 1, 1).First;
        Assert.Equal(full / 2, Plume.Of(Ground, 0.25, 1).First, 9);
        Assert.Equal(full * 2, Plume.Of(Ground, 1, 0.25).First, 9);
        // An engine that has just been lit has its first one at the bell.
        Assert.Equal(0, Plume.Of(Ground, 0, 1).First, 9);
    }

    [Fact]
    public void ABellForSpaceIsSqueezedOnTheGround() =>
        Assert.True(Plume.Of(Space, 1, 1).Spread < 0.75);

    [Fact]
    public void SpaceGivesNumbersThatCanBeDrawn()
    {
        foreach (EngineSpec engine in new[] { Ground, Space })
        {
            Plume plume = Plume.Of(engine, 1, 0);
            Assert.InRange(plume.Spread, 1, 10);
            Assert.True(double.IsFinite(plume.Apart) && plume.Clear == 0);
        }
    }

    [Fact]
    public void EveryEngineInTheGameHasAPlume()
    {
        foreach (PartSpec part in Stock.Parts.Where(part => part.Engine != null))
            for (double air = 0; air <= 1; air += 0.05)
            {
                Plume plume = Plume.Of(part.Engine!, part.Engine!.MinThrottle, air);
                Assert.True(double.IsFinite(plume.Apart) && plume.Apart > 0.5 && plume.Spread > 0.2, $"{part.Id} at {air}");
            }
    }
}
