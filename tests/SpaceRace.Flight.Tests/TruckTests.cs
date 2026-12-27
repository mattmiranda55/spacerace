using Xunit;

namespace SpaceRace.Flight.Tests;

/// <summary>The kei truck, on simple ground.</summary>
public class TruckTests
{
    private const double Frame = 1 / 60.0;

    /// <summary>Ground whose height is a function of the place, and boxes on it.</summary>
    private sealed class Ground(Func<double, double, double> height, Footing footing = Footing.Stone, params (Vec3d low, Vec3d high)[] walls) : IRoad
    {
        public double East = double.PositiveInfinity;

        private double Away(Vec3d p)
        {
            double least = (p.Y - height(p.X, p.Z)) * NormalAt(p).Y;
            foreach (var (low, high) in walls)
            {
                Vec3d d = new(Math.Max(low.X - p.X, p.X - high.X), Math.Max(low.Y - p.Y, p.Y - high.Y), Math.Max(low.Z - p.Z, p.Z - high.Z));
                least = Math.Min(least, new Vec3d(Math.Max(d.X, 0), Math.Max(d.Y, 0), Math.Max(d.Z, 0)).Length + Math.Min(Math.Max(d.X, Math.Max(d.Y, d.Z)), 0));
            }
            return least;
        }

        private Vec3d NormalAt(Vec3d p)
        {
            const double e = 1e-4;
            return new Vec3d((height(p.X - e, p.Z) - height(p.X + e, p.Z)) / (2 * e), 1, (height(p.X, p.Z - e) - height(p.X, p.Z + e)) / (2 * e)).Normalized;
        }

        private Vec3d Out(Vec3d p)
        {
            const double e = 1e-5;
            return new Vec3d(Away(p + Vec3d.UnitX * e) - Away(p - Vec3d.UnitX * e), Away(p + Vec3d.UnitY * e) - Away(p - Vec3d.UnitY * e), Away(p + Vec3d.UnitZ * e) - Away(p - Vec3d.UnitZ * e)).Normalized;
        }

        public Touch? Along(Vec3d from, Vec3d way, double reach)
        {
            for (double far = 0; far <= reach;)
            {
                double away = Away(from + way * far);
                if (away < 1e-4) return new Touch(far, Out(from + way * far), footing);
                far += Math.Max(away * 0.9, 1e-4);
            }
            return null;
        }

        public bool Clear(Vec3d middle, Vec3d half, Quatd turn) => Away(middle) > half.Length;
        public Vec3d WayOut(Vec3d middle, double radius) => Away(middle) is var away && away < radius ? Out(middle) * (radius - away) : Vec3d.Zero;
        public bool Allows(Vec3d place) => place.X < East;
    }

    private static Ground Flat(Footing footing = Footing.Stone) => new((_, _) => 0, footing);

    private static Truck Settled(IRoad road, double up = 0.05, double heading = 0)
    {
        var truck = new Truck(road, new Vec3d(0, up, 0), heading);
        Drive(truck, 2);
        return truck;
    }

    private static void Drive(Truck truck, double seconds, double pedal = 0, double steer = 0, bool handBrake = false, Action? each = null)
    {
        for (double t = 0; t < seconds; t += Frame)
        {
            truck.Advance(Frame, pedal, steer, handBrake);
            each?.Invoke();
        }
    }

    [Fact]
    public void Stands_still_and_level_on_flat_ground()
    {
        Truck truck = Settled(Flat());
        Assert.True(truck.Parked);
        Assert.InRange(truck.Place.Y, -0.01, 0.01);
        Assert.InRange(truck.Up.Y, 0.9999, 1);
        Vec3d before = truck.Place;
        Drive(truck, 10);
        Assert.Equal(before, truck.Place);
    }

    [Fact]
    public void Goes_as_fast_as_a_kei_truck()
    {
        Truck truck = Settled(Flat());
        double to50 = 0;
        Drive(truck, 60, 1, each: () => { if (truck.Speed < 50 / 3.6) to50 += Frame; });
        Assert.InRange(to50, 3.5, 7);
        Assert.InRange(truck.Speed * 3.6, 95, 130);
        Assert.Equal(4, truck.Gearbox.Gear);
        Assert.InRange(truck.Place.X, -0.5, 0.5);
    }

    [Fact]
    public void Brakes_and_then_backs_up()
    {
        Truck truck = Settled(Flat());
        Drive(truck, 6, 1);
        double fast = truck.Speed, from = truck.Place.Z, nose = 1;
        double stopped = 0;
        Drive(truck, 12, -1, each: () => { nose = Math.Min(nose, truck.Up.Y); if (stopped == 0 && truck.Speed < 0.1) stopped = truck.Place.Z - from; });
        // At 0.8 g, and a little more.
        Assert.InRange(stopped, fast * fast / (2 * 9.5), fast * fast / (2 * 6.5));
        Assert.InRange(truck.Speed, -14, -5);
        Assert.Equal(-1, truck.Gearbox.Gear);
        Assert.True(nose > 0.99);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void Turns_the_way_it_steers(int side)
    {
        Truck truck = Settled(Flat());
        double most = 0;
        Drive(truck, 12, 0.25, side, each: () => most = Math.Max(most, side * truck.Place.X));
        // A kei truck turns in a circle about 7.5 m across, measured at the wheels.
        Assert.InRange(most, 5, 14);
        Assert.False(truck.Tipped);
    }

    [Theory]
    [InlineData(Footing.Stone)]
    [InlineData(Footing.Sand)]
    public void Stays_on_its_wheels_in_a_hard_turn(Footing footing)
    {
        Truck truck = Settled(Flat(footing));
        Drive(truck, 15, 1);
        double lean = 1;
        Drive(truck, 6, 1, 1, each: () => lean = Math.Min(lean, truck.Up.Y));
        Drive(truck, 6, 0.5, -1, each: () => lean = Math.Min(lean, truck.Up.Y));
        Assert.InRange(lean, 0.96, 1);
    }

    [Fact]
    public void Sand_is_slower_and_slides_sooner()
    {
        Truck stone = Settled(Flat()), sand = Settled(Flat(Footing.Sand));
        foreach (Truck truck in new[] { stone, sand }) Drive(truck, 25, 1);
        Assert.True(sand.Speed < stone.Speed - 2);
        foreach (Truck truck in new[] { stone, sand }) Drive(truck, 0.7, 0, 0, true);
        Assert.True(sand.Speed > 5);
    }

    [Fact]
    public void Hand_brake_swings_the_back_round()
    {
        Truck truck = Settled(Flat());
        Drive(truck, 6, 1);
        Drive(truck, 0.4, 0, 1);
        double before = truck.Heading;
        Drive(truck, 1.2, 0, 1, true);
        Assert.True(Math.Abs(Math.IEEERemainder(truck.Heading - before, 2 * Math.PI)) > 40 * Constants.Degree);
    }

    [Fact]
    public void Parks_on_a_slope_and_climbs_it()
    {
        var truck = new Truck(new Ground((_, z) => z * Math.Tan(14 * Constants.Degree)), new Vec3d(0, 0.1, 0), 0);
        Drive(truck, 3, handBrake: true);
        Assert.True(truck.Parked);
        Vec3d before = truck.Place;
        Drive(truck, 5);
        Assert.Equal(before, truck.Place);
        Drive(truck, 6, 1);
        Assert.True(truck.Place.Z > 15);
        Assert.InRange(truck.Up.Y, 0.95, 0.985);
    }

    [Fact]
    public void Drives_up_a_curb_without_a_jolt()
    {
        Truck truck = Settled(new Ground((_, _) => 0, Footing.Stone, (new Vec3d(-20, -1, 6), new Vec3d(20, 0.15, 60))));
        double fastest = 0;
        Drive(truck, 7, 0.5, each: () => fastest = Math.Max(fastest, truck.Velocity.Y));
        Assert.InRange(truck.Place.Y, 0.12, 0.18);
        Assert.True(truck.Place.Z > 10);
        Assert.True(fastest < 2);
        Assert.Equal(0, truck.Bumped);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(0.6)]
    public void Walls_stop_it(double heading)
    {
        var road = new Ground((_, _) => 0, Footing.Stone, (new Vec3d(-200, -1, 60), new Vec3d(200, 8, 70)));
        Truck truck = Settled(road, heading: heading);
        double hardest = 0, up = 1;
        Drive(truck, 14, 1, each: () => { hardest = Math.Max(hardest, truck.Bumped); up = Math.Min(up, truck.Up.Y); Assert.True(truck.Place.Z < 60); });
        Assert.True(hardest > 5);
        Assert.True(up > 0.8);
    }

    [Fact]
    public void Lands_a_jump_on_its_wheels()
    {
        // A ramp 1.2 m high with nothing behind it.
        var road = new Ground((_, z) => z > 50 && z < 58 ? (z - 50) * 0.15 : 0);
        Truck truck = Settled(road);
        double highest = 0;
        Drive(truck, 12, 1, each: () => highest = Math.Max(highest, truck.Place.Y));
        Assert.True(highest > 1.3);
        Assert.True(truck.Up.Y > 0.99);
        Assert.True(truck.Speed > 10);
    }

    [Fact]
    public void Gets_back_on_its_wheels()
    {
        Truck truck = Settled(Flat());
        // Down a slope as steep as a roof, sideways.
        var steep = new Truck(new Ground((x, _) => x < 0 ? 0 : -1.6 * Math.Min(x, 12)), new Vec3d(-3, 0.05, 0), Math.PI / 2);
        Drive(steep, 3, 1, 1);
        Drive(steep, 5, 1, 1);
        steep.SetUpright();
        Drive(steep, 3);
        Assert.False(steep.Tipped);
        truck.SetUpright();
        Drive(truck, 2);
        Assert.InRange(truck.Place.Y, -0.02, 0.02);
    }

    [Fact]
    public void Sea_stops_it()
    {
        Truck truck = Settled(new Ground((_, _) => 0) { East = 30 }, heading: Math.PI / 2);
        Drive(truck, 12, 1);
        Assert.InRange(truck.Place.X, 20, 30);
    }

    [Theory]
    [InlineData(1 / 30.0)]
    [InlineData(1 / 144.0)]
    public void Drives_the_same_at_any_frame_rate(double frame)
    {
        Truck smooth = Settled(Flat()), other = Settled(Flat());
        Drive(smooth, 8, 1, 0.3);
        for (double t = 0; t < 8 - 1e-9; t += frame) other.Advance(frame, 1, 0.3, false);
        Assert.InRange((other.Place - smooth.Place).Length, 0, 4);
        Assert.InRange(other.Speed, smooth.Speed - 0.4, smooth.Speed + 0.4);
    }
}
