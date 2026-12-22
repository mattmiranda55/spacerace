using Xunit;
using static SpaceRace.Flight.Tests.Help;

namespace SpaceRace.Flight.Tests;

/// <summary>Orbits against worked examples from the textbooks. Kilometers here, as printed there.</summary>
public class OrbitTests
{
    [Fact]
    public void ElementsMatchCurtisExample43()
    {
        Orbit o = Orbit.FromState(new Vec3d(-6045, -3490, 2500), new Vec3d(-3.457, 6.618, 2.533), 398600);
        Near(58310, o.AngularMomentum, 10);
        Near(0.1712, o.Eccentricity, 0.0001);
        Near(153.2, o.Inclination / Deg, 0.1);
        Near(255.3, o.AscendingNode / Deg, 0.1);
        Near(20.07, o.ArgumentOfPeriapsis / Deg, 0.01);
        Near(28.45, o.TrueAnomaly / Deg, 0.01);
    }

    [Fact]
    public void ElementsMatchValladoExample25()
    {
        Orbit o = Orbit.FromState(new Vec3d(6524.834, 6862.875, 6448.296), new Vec3d(4.901327, 5.533756, -1.976341), 398600.4418);
        Near(36127.343, o.SemiMajorAxis, 0.05);
        Near(0.832853, o.Eccentricity, 1e-6);
        Near(87.870, o.Inclination / Deg, 0.001);
        Near(227.898, o.AscendingNode / Deg, 0.001);
        Near(53.38, o.ArgumentOfPeriapsis / Deg, 0.01);
        Near(92.335, o.TrueAnomaly / Deg, 0.001);
    }

    [Fact]
    public void CoastingMatchesValladoExample24()
    {
        var (r, v) = Kepler.Propagate(new Vec3d(1131.340, -2282.343, 6672.423), new Vec3d(-5.64305, 4.30333, 2.42879), 398600.4418, 40 * 60);
        Near(new Vec3d(-4219.7527, 4363.0292, -3958.7666), r, 0.001);
        Near(new Vec3d(3.689866, -1.916735, -6.112511), v, 1e-6);
    }

    [Theory]
    [InlineData(0, 1.0)]
    [InlineData(300, 1.2)]
    [InlineData(-700, 1.39)]
    [InlineData(200, 1.8)]
    public void CoastingThereAndBackReturnsToTheStart(double radial, double speed)
    {
        double mu = CelestialBody.Earth.Mu;
        Vec3d r0 = new(737_100, 0, 0);
        Vec3d v0 = new(radial, speed * Math.Sqrt(mu / 737_100), 200);
        var (r, v) = Kepler.Propagate(r0, v0, mu, 5000);
        var (back, vBack) = Kepler.Propagate(r, v, mu, -5000);
        Near(r0, back, 1e-4);
        Near(v0, vBack, 1e-7);
        Near(v0.LengthSquared / 2 - mu / r0.Length, v.LengthSquared / 2 - mu / r.Length, 1e-5);
        Near(Vec3d.Cross(r0, v0), Vec3d.Cross(r, v), 1);
    }

    [Fact]
    public void ElementsAndStateConvertBothWays()
    {
        Vec3d r0 = new(500_000, 600_000, -200_000), v0 = new(-1500, 900, 1200);
        var (r, v) = Orbit.FromState(r0, v0, CelestialBody.Earth.Mu).ToState();
        Near(r0, r, 1e-6);
        Near(v0, v, 1e-8);
    }

    [Theory]
    [InlineData(-600, 1600)]  // closed
    [InlineData(700, 1500)]   // closed, still climbing
    [InlineData(-2600, 1800)] // escape speed, but diving first
    public void TimeToFallBelowAgreesWithCoasting(double radial, double sideways)
    {
        double mu = CelestialBody.Earth.Mu, start = 900_000, floor = 707_100;
        Vec3d r0 = new(start, 0, 0), v0 = new(radial, sideways, 0);
        double time = Orbit.FromState(r0, v0, mu).TimeToFallBelow(floor);
        Assert.True(double.IsFinite(time) && time > 0);
        Near(floor, Kepler.Propagate(r0, v0, mu, time).position.Length, 0.01);
    }

    [Fact]
    public void EarthAtOneTenthSizeHasTheExpectedOrbit()
    {
        // By hand: sqrt(9.80665 * 637100^2 / 737100) and 2 pi r / v.
        Near(2323.9, CelestialBody.Earth.CircularSpeed(100_000), 0.1);
        Near(33.2, 2 * Math.PI * 737_100 / 2323.9 / 60, 0.05);
    }
}
