using Xunit;
using static SpaceRace.Flight.Tests.Help;

namespace SpaceRace.Flight.Tests;

/// <summary>The numbers half of the jitter problem. The drawing half is the jitter test in game/.</summary>
public class CameraTests
{
    [Theory]
    [InlineData(637_100)]
    [InlineData(737_100)]
    [InlineData(38_440_000)]
    public void APartNearTheCameraIsPlacedWithinAHundredthOfAMillimeter(double distance)
    {
        Vec3d camera = new Vec3d(0.6, -0.5, 0.62).Normalized * distance;
        Vec3d offset = new(12.345678, -4.567891, 8.912345);
        var (x, y, z) = CameraRelative.From(camera + offset, camera);
        Near(offset, new Vec3d(x, y, z), 1e-5);
    }

    [Fact]
    public void CastingFirstWouldShake()
    {
        // The mistake this guards against: at Moon distance a 32-bit position is meters off.
        Vec3d camera = new(38_440_000, 0, 0), part = camera + new Vec3d(12.345678, 0, 0);
        double wrong = (float)part.X - (float)camera.X;
        Assert.True(Math.Abs(wrong - 12.345678) > 0.1);
    }
}
