using SpaceRace.Flight;
using Xunit;

namespace SpaceRace.Flight.Tests;

internal static class Help
{
    public const double Deg = Math.PI / 180;

    public static readonly Catalog Stock = Catalog.FromJson(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "parts.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "designs.json")));

    /// <summary>A world without air or spin, for checks where only one thing should be happening.</summary>
    public static readonly CelestialBody Bare = new("Bare", 637_100, Constants.StandardGravity, 1e18, new Atmosphere(0, 0, 5_600, 0));

    public static void Near(double expected, double actual, double within) =>
        Assert.True(Math.Abs(expected - actual) <= within, FormattableString.Invariant($"expected {expected} +/- {within}, got {actual}"));

    public static void Near(Vec3d expected, Vec3d actual, double within) =>
        Assert.True((expected - actual).Length <= within, $"expected {expected} +/- {within}, got {actual}");

    /// <summary>A rocket already in flight, standing still at a height with its nose up.</summary>
    public static Flight Hovering(string design, CelestialBody body, double altitude)
    {
        Rocket rocket = Stock.Build(design);
        Vec3d position = new(body.Radius + altitude, 0, 0);
        return new Flight(rocket, body, new FlightState
        {
            Phase = FlightPhase.Flying,
            Propellant = rocket.FullTanks(),
            Fairing = rocket.HasFairing,
            Position = position,
            Velocity = body.GroundVelocity(position),
            Attitude = Quatd.Between(Vec3d.UnitY, Vec3d.UnitX),
        });
    }
}
