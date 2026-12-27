using Xunit;

namespace SpaceRace.Flight.Tests;

/// <summary>A person on foot, among simple shapes.</summary>
public class WalkingTests
{
    /// <summary>Boxes and slopes. A sweep moves a little at a time, never more than the distance to the nearest one.</summary>
    private sealed class Shapes : ISolids
    {
        private readonly List<Func<Vec3d, double>> _shapes = new();
        public double East = double.PositiveInfinity;

        public Shapes Box(Vec3d low, Vec3d high)
        {
            _shapes.Add(p =>
            {
                Vec3d d = new(Math.Max(low.X - p.X, p.X - high.X), Math.Max(low.Y - p.Y, p.Y - high.Y), Math.Max(low.Z - p.Z, p.Z - high.Z));
                return new Vec3d(Math.Max(d.X, 0), Math.Max(d.Y, 0), Math.Max(d.Z, 0)).Length + Math.Min(Math.Max(d.X, Math.Max(d.Y, d.Z)), 0);
            });
            return this;
        }

        /// <summary>Ground that goes up toward the north from a line.</summary>
        public Shapes Slope(double degrees, double from)
        {
            double a = degrees * Constants.Degree;
            _shapes.Add(p => p.Y * Math.Cos(a) - (p.Z - from) * Math.Sin(a));
            return this;
        }

        private double At(Vec3d p) => _shapes.Min(shape => shape(p));

        private (double away, Vec3d normal) Person(Vec3d feet)
        {
            double least = double.PositiveInfinity;
            Vec3d where = feet;
            for (int i = 0; i <= 16; i++)
            {
                Vec3d p = feet + Vec3d.UnitY * (Walker.Radius + (Walker.Tall - 2 * Walker.Radius) * i / 16);
                if (At(p) - Walker.Radius is var away && away < least) (least, where) = (away, p);
            }
            const double e = 1e-5;
            return (least, new Vec3d(At(where + Vec3d.UnitX * e) - At(where - Vec3d.UnitX * e), At(where + Vec3d.UnitY * e) - At(where - Vec3d.UnitY * e), At(where + Vec3d.UnitZ * e) - At(where - Vec3d.UnitZ * e)).Normalized);
        }

        public Touch? Sweep(Vec3d feet, Vec3d direction, double distance)
        {
            for (double far = 0; far <= distance;)
            {
                var (away, normal) = Person(feet + direction * far);
                if (away < 1e-4 && Vec3d.Dot(normal, direction) < -1e-3) return new Touch(far, normal);
                far += Math.Max(away, 1e-3);
            }
            return null;
        }

        public Touch? Under(Vec3d point, double reach)
        {
            for (double far = 0; far <= reach;)
            {
                Vec3d p = point - Vec3d.UnitY * far;
                double away = At(p);
                if (away < 1e-4)
                {
                    const double e = 1e-5;
                    return new Touch(far, new Vec3d(At(p + Vec3d.UnitX * e) - At(p - Vec3d.UnitX * e), At(p + Vec3d.UnitY * e) - At(p - Vec3d.UnitY * e), At(p + Vec3d.UnitZ * e) - At(p - Vec3d.UnitZ * e)).Normalized, Footing.Metal);
                }
                far += Math.Max(away, 1e-4);
            }
            return null;
        }

        public Vec3d WayOut(Vec3d feet) { var (away, normal) = Person(feet); return away < 0 ? normal * -away : Vec3d.Zero; }
        public bool Allows(Vec3d feet) => feet.X < East;
    }

    private static Shapes Flat() => new Shapes().Box(new(-500, -5, -500), new(500, 0, 500));

    /// <summary>Someone who has stood long enough to be on the ground, looking north.</summary>
    private static Walker On(ISolids solids, Vec3d? feet = null)
    {
        var walker = new Walker(solids, feet ?? new Vec3d(0, 0.05, 0), 0);
        Go(walker, 0.5, 0, 0);
        Assert.True(walker.OnGround);
        return walker;
    }

    private static void Go(Walker walker, double seconds, double right, double forward, bool run = false)
    {
        for (int i = 0; i < seconds * 60; i++) walker.Advance(1 / 60.0, right, forward, run, false);
    }

    [Theory]
    [InlineData(0, 1, false, Walker.WalkSpeed)]
    [InlineData(1, 0, false, Walker.SideSpeed)]
    [InlineData(0, -1, false, Walker.BackSpeed)]
    [InlineData(0, 1, true, Walker.RunSpeed)]
    [InlineData(-1, 1, true, Walker.RunAsideSpeed)]
    [InlineData(0, -1, true, Walker.BackSpeed)]
    public void Goes_as_fast_as_its_animation(double right, double forward, bool run, double speed)
    {
        Walker walker = On(Flat());
        Go(walker, 1, right, forward, run);
        Vec3d from = walker.Feet;
        Go(walker, 1, right, forward, run);
        Assert.Equal(speed, (walker.Feet - from).Length, 2);
        Go(walker, 1, 0, 0);
        Assert.Equal(0, walker.Velocity.Length, 6);
    }

    [Fact]
    public void Walks_where_it_looks()
    {
        Walker walker = On(Flat());
        walker.Turn = Math.PI / 2;
        Go(walker, 2, 0, 1);
        Assert.True(walker.Feet.X > 2);
        Assert.Equal(0, walker.Feet.Z, 6);
    }

    [Theory]
    [InlineData(1 / 30.0)]
    [InlineData(1 / 60.0)]
    [InlineData(1 / 144.0)]
    public void Jumps_as_high_at_any_frame_rate(double frame)
    {
        Walker walker = On(Flat());
        double highest = 0, landed = 0, start = walker.Feet.Y;
        for (double t = 0; t < 1; t += frame)
        {
            walker.Advance(frame, 0, 0, false, t == 0);
            highest = Math.Max(highest, walker.Feet.Y - start);
            landed = Math.Max(landed, walker.Landed);
        }
        Assert.InRange(highest, 0.44, 0.47);
        Assert.InRange(landed, 2.7, 3.2);
        Assert.True(walker.OnGround);
        Assert.Equal(start, walker.Feet.Y, 3);
    }

    [Fact]
    public void Walls_stop_it_and_it_slides_along_them()
    {
        Walker walker = On(Flat().Box(new(-50, 0, 3), new(50, 4, 4)));
        Go(walker, 3, 0, 1, run: true);
        Assert.InRange(walker.Feet.Z, 3 - Walker.Radius - 0.05, 3 - Walker.Radius);
        Go(walker, 2, 1, 1);
        Assert.InRange(walker.Feet.Z, 3 - Walker.Radius - 0.05, 3 - Walker.Radius);
        Assert.True(walker.Feet.X > 1.5);
    }

    /// <summary>The steep ones are the raised pad's.</summary>
    [Theory]
    [InlineData(false, 0.18, 0.28)]
    [InlineData(true, 0.18, 0.28)]
    [InlineData(false, 0.326, 0.264)]
    [InlineData(true, 0.326, 0.264)]
    public void Climbs_stairs_and_comes_down_again_without_leaving_the_ground(bool run, double rise, double tread)
    {
        Shapes stairs = Flat();
        for (int i = 0; i < 10; i++) stairs.Box(new(-2, 0, 2 + i * tread), new(2, rise * (i + 1), 8));
        Walker walker = On(stairs);
        walker.Advance(0, 0, 0, false, false);
        for (int i = 0; i < 60 * 6 && walker.Feet.Z < 6.5; i++) walker.Advance(1 / 60.0, 0, 1, run, false);
        Assert.InRange(walker.Feet.Y, rise * 10 - 0.01, rise * 10 + 0.03);
        walker.Turn = Math.PI;
        int off = 0;
        for (int i = 0; i < 60 * 6 && walker.Feet.Z > 0; i++)
        {
            walker.Advance(1 / 60.0, 0, 1, run, false);
            if (!walker.OnGround) off++;
        }
        Assert.InRange(walker.Feet.Y, 0, 0.03);
        Assert.Equal(0, off);
    }

    [Fact]
    public void A_step_is_smooth_for_the_eyes()
    {
        Walker walker = On(Flat().Box(new(-5, 0, 1), new(5, 0.3, 20)));
        double last = walker.Feet.Y + walker.Smoothing, most = 0;
        for (int i = 0; i < 120; i++)
        {
            walker.Advance(1 / 60.0, 0, 1, false, false);
            double eyes = walker.Feet.Y + walker.Smoothing;
            most = Math.Max(most, eyes - last);
            last = eyes;
        }
        Assert.InRange(walker.Feet.Y, 0.29, 0.33);
        Assert.InRange(most, 0.001, 0.07);
        Assert.Equal(0, walker.Smoothing, 2);
    }

    [Fact]
    public void A_waist_high_block_is_no_step()
    {
        Walker walker = On(Flat().Box(new(-5, 0, 2), new(5, 0.8, 20)));
        Go(walker, 3, 0, 1);
        Assert.InRange(walker.Feet.Y, 0, 0.02);
        Assert.True(walker.Feet.Z < 2);
    }

    [Fact]
    public void Walks_up_a_dune_at_full_speed_but_not_up_a_cliff()
    {
        Walker dune = On(Flat().Slope(25, 2));
        Go(dune, 5, 0, 1);
        Assert.True(dune.Feet.Y > 1.5);
        Assert.True(dune.OnGround);
        Walker cliff = On(Flat().Slope(60, 2));
        Go(cliff, 5, 0, 1, run: true);
        Assert.InRange(cliff.Feet.Y, 0, 0.3);
    }

    [Fact]
    public void Runs_uphill_without_slowing_down()
    {
        Walker walker = On(Flat().Slope(20, 2));
        Go(walker, 2, 0, 1, run: true);
        Vec3d from = walker.Feet;
        Go(walker, 1, 0, 1, run: true);
        Assert.InRange((walker.Feet - from).Length, Walker.RunSpeed * 0.98, Walker.RunSpeed * 1.02);
    }

    [Fact]
    public void Slides_off_what_is_too_steep()
    {
        var walker = new Walker(Flat().Slope(65, 2), new Vec3d(0, 5, 4), 0);
        Go(walker, 4, 0, 0);
        Assert.True(walker.OnGround);
        Assert.InRange(walker.Feet.Y, 0, 0.3);
    }

    [Fact]
    public void Falls_off_an_edge_and_a_low_roof_stops_a_jump()
    {
        Walker walker = On(Flat().Box(new(-5, 0, -5), new(5, 3, 2)), new Vec3d(0, 3.05, 0));
        double landed = 0;
        for (int i = 0; i < 180; i++) { walker.Advance(1 / 60.0, 0, 1, false, false); landed = Math.Max(landed, walker.Landed); }
        Assert.InRange(walker.Feet.Y, 0, 0.03);
        Assert.InRange(landed, 7, 8);

        Walker under = On(Flat().Box(new(-5, 2, -5), new(5, 3, 5)));
        double highest = 0;
        for (int i = 0; i < 60; i++) { under.Advance(1 / 60.0, 0, 0, false, i == 0); highest = Math.Max(highest, under.Feet.Y); }
        Assert.InRange(highest, 0.1, 0.2);
    }

    [Fact]
    public void Turns_back_at_the_sea()
    {
        Walker walker = On(new Shapes { East = 5 }.Box(new(-500, -5, -500), new(500, 0, 500)));
        walker.Turn = Math.PI / 2;
        Go(walker, 5, 0, 1, run: true);
        Assert.InRange(walker.Feet.X, 4.8, 5);
    }

    [Fact]
    public void Knows_what_it_stands_on() => Assert.Equal(Footing.Stone, On(Flat()).Footing);

    private static double Total(Stride stride) => Enumerable.Range(0, Stride.Moves).Sum(i => stride.Weight((FootMove)i));

    [Theory]
    [InlineData(0, 1, false, FootMove.Walk)]
    [InlineData(-1, 0, false, FootMove.WalkLeft)]
    [InlineData(1, 0, false, FootMove.WalkRight)]
    [InlineData(0, -1, false, FootMove.WalkBack)]
    [InlineData(0, 1, true, FootMove.Run)]
    [InlineData(1, 1, true, FootMove.RunRight)]
    [InlineData(-1, 1, true, FootMove.RunLeft)]
    public void Each_way_has_its_own_animation(double right, double forward, bool run, FootMove move)
    {
        Walker walker = On(Flat());
        var stride = new Stride(0);
        for (int i = 0; i < 90; i++)
        {
            walker.Advance(1 / 60.0, right, forward, run, false);
            stride.Advance(1 / 60.0, walker);
            Assert.Equal(1, Total(stride), 6);
        }
        Assert.InRange(stride.Weight(move), 0.97, 1.001);
    }

    [Fact]
    public void Steps_land_as_often_as_the_feet_do()
    {
        Walker walker = On(Flat());
        var stride = new Stride(0);
        Go(walker, 1, 0, 1, run: true);
        int steps = 0;
        for (int i = 0; i < 60 * 7; i++)
        {
            walker.Advance(1 / 60.0, 0, 1, true, false);
            stride.Advance(1 / 60.0, walker);
            if (stride.Stepped) steps++;
        }
        // Two steps every 0.7 s.
        Assert.InRange(steps, 19, 21);
    }

    [Fact]
    public void Jumping_goes_into_the_air_and_back_to_standing()
    {
        Walker walker = On(Flat());
        var stride = new Stride(0);
        double air = 0, land = 0;
        for (int i = 0; i < 120; i++)
        {
            walker.Advance(1 / 60.0, 0, 0, false, i == 0);
            stride.Advance(1 / 60.0, walker);
            air = Math.Max(air, stride.Weight(FootMove.Jump) + stride.Weight(FootMove.Fall));
            land = Math.Max(land, stride.Weight(FootMove.Land));
            Assert.Equal(1, Total(stride), 6);
        }
        Assert.Equal(1, air, 6);
        Assert.InRange(land, 0.4, 1);
        Assert.Equal(1, stride.Weight(FootMove.Idle), 6);
    }

    [Fact]
    public void The_feet_follow_only_a_long_look_to_the_side()
    {
        Walker walker = On(Flat());
        var stride = new Stride(0);
        void Wait() { for (int i = 0; i < 120; i++) { walker.Advance(1 / 60.0, 0, 0, false, false); stride.Advance(1 / 60.0, walker); } }
        walker.Turn = 0.7;
        Wait();
        Assert.Equal(0, stride.Facing, 6);
        walker.Turn = 1.4;
        Wait();
        Assert.InRange(stride.Facing, 1.35, 1.41);
        Assert.Equal(1, stride.Weight(FootMove.Idle), 6);
    }
}
