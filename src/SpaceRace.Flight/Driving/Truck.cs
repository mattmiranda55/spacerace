using System;
using System.Collections.Generic;
using System.Linq;

namespace SpaceRace.Flight
{
    /// <summary>
    /// A kei truck with four driven wheels. Its place is on the ground under the front axle: X is its right, Y up and Z ahead.
    /// Everything pushes on it as one stiff body: springs, tyres, the air, and whatever it bumps into.
    /// </summary>
    public sealed class Truck
    {
        public const double WheelRadius = 0.285, Wheelbase = 2, Track = 1.25;
        /// <summary>With the driver in it, in kg.</summary>
        public const double Mass = 830;
        /// <summary>How far the front wheels turn, in radians.</summary>
        public const double MostSteer = 36 * Constants.Degree;

        private const double LongestStep = 1 / 120.0, LongestFrame = 0.1;
        private const double Brakes = 8.2, HandBrake = 6, AirDrag = 0.62;
        /// <summary>A tyre pushes sideways this many times its load for each radian it's turned away from where it goes.</summary>
        private const double CornerStiffness = 11;
        /// <summary>How quickly it steers and lets go, in radians per second. At speed it turns no more than the tyres can hold, in m/s².</summary>
        private const double Steers = 1.6, Straightens = 2.6, HoldsAside = 6.8;
        private const double Bounces = 0.12, Scrapes = 0.35;
        /// <summary>Slower than this with nobody on the pedals it stays put, in m/s.</summary>
        private const double Creep = 0.12;

        public static readonly Vec3d Middle = new Vec3d(0, 0.52, -0.95);
        /// <summary>The body as a box, and as balls that find out where it's hit.</summary>
        private static readonly Vec3d BoxMiddle = new Vec3d(0, 1.09, -1.1), BoxHalf = new Vec3d(0.8, 0.79, 1.88);
        private static readonly (Vec3d at, double radius)[] Balls = MakeBalls().ToArray();
        /// <summary>How hard it is to turn around each of its own directions, in kg m².</summary>
        private static readonly Vec3d Inertia = new Vec3d(900, 940, 260);

        private readonly IRoad _road;
        public readonly Wheel[] Wheels;
        public readonly Gearbox Gearbox = new Gearbox();
        private Vec3d _middle, _spin;
        private double _still;

        public Vec3d Velocity { get; private set; }
        public Quatd Turn { get; private set; }
        /// <summary>How far the front wheels are turned to the right, in radians.</summary>
        public double Steer { get; private set; }
        /// <summary>How hard it hit something in the last <see cref="Advance"/>, in m/s. 0 if it didn't.</summary>
        public double Bumped { get; private set; }
        public bool Braking { get; private set; }

        /// <param name="place">Under the front axle.</param>
        /// <param name="heading">In radians from north toward east.</param>
        public Truck(IRoad road, Vec3d place, double heading)
        {
            _road = road;
            double each = Mass * Constants.StandardGravity / 2, front = (Middle.Z + Wheelbase) / Wheelbase;
            Wheels = new[] { (-1, 0), (1, 0), (-1, 1), (1, 1) }.Select(w => new Wheel(new Vec3d(w.Item1 * Track / 2, WheelRadius, -w.Item2 * Wheelbase), w.Item2 == 0, each * (w.Item2 == 0 ? front : 1 - front))).ToArray();
            Put(place, heading);
        }

        public Vec3d Place => _middle - Turn.Rotate(Middle);
        public Vec3d Ahead => Turn.Rotate(Vec3d.UnitZ);
        public Vec3d Right => Turn.Rotate(Vec3d.UnitX);
        public Vec3d Up => Turn.Rotate(Vec3d.UnitY);
        /// <summary>How fast it goes ahead, in m/s.</summary>
        public double Speed => Vec3d.Dot(Velocity, Ahead);
        public double Heading => Math.Atan2(Ahead.X, Ahead.Z);
        /// <summary>Whether it stands still and will stay that way.</summary>
        public bool Parked => _still > 0.3;
        public bool Tipped => Up.Y < 0.5;

        /// <summary>Stands it somewhere, upright and still.</summary>
        public void Put(Vec3d place, double heading)
        {
            Turn = Quatd.FromAxisAngle(Vec3d.UnitY, heading);
            _middle = place + Turn.Rotate(Middle);
            Velocity = _spin = Vec3d.Zero;
            Steer = _still = 0;
        }

        /// <summary>Back on its wheels, where it is.</summary>
        public void SetUpright() => Put(Place + Vec3d.UnitY * 1.2, Heading);

        /// <param name="pedal">1 to go ahead, -1 to brake and then go backward.</param>
        /// <param name="steer">From -1 for left to 1 for right.</param>
        public void Advance(double seconds, double pedal, double steer, bool handBrake)
        {
            Bumped = 0;
            seconds = Math.Min(seconds, LongestFrame);
            int steps = (int)Math.Ceiling(seconds / LongestStep - 1e-9);
            for (int i = 0; i < steps; i++) Step(seconds / steps, pedal, steer, handBrake);
        }

        private void Step(double seconds, double pedal, double steer, bool handBrake)
        {
            TurnWheel(seconds, steer);
            double speed = Speed;
            bool against = pedal * speed < 0 && Math.Abs(speed) > 0.6, idle = pedal == 0 && Math.Abs(speed) < 0.6;
            if (!against && pedal != 0) Gearbox.Reverse(pedal < 0);
            double push = Gearbox.Push(seconds, against || handBrake ? 0 : Math.Abs(pedal), speed);
            double brake = against ? Brakes * Math.Abs(pedal) : idle ? HandBrake : 0;
            Braking = against || handBrake;

            foreach (Wheel wheel in Wheels) wheel.Feel(_road, Place, Turn, seconds);
            Vec3d force = Vec3d.UnitY * (-Constants.StandardGravity * Mass) - Velocity * (AirDrag * Velocity.Length), torque = Vec3d.Zero;
            int touching = Wheels.Count(wheel => wheel.Touches);
            foreach (Wheel wheel in Wheels) Roll(wheel, push / Math.Max(touching, 1), brake, handBrake && !wheel.Steers, seconds, ref force, ref torque);

            if (Rests(seconds, pedal, touching)) return;
            Velocity += force / Mass * seconds;
            Vec3d own = Turn.InverseRotate(torque);
            _spin += Turn.Rotate(new Vec3d(own.X / Inertia.X, own.Y / Inertia.Y, own.Z / Inertia.Z)) * seconds;
            _spin = (_spin * Math.Exp(-0.25 * seconds)).ClampedTo(8);
            Collide();
            Vec3d from = _middle;
            _middle += Velocity * seconds;
            if (!_road.Allows(Place + Ahead * (BoxMiddle.Z + BoxHalf.Z)) || !_road.Allows(Place + Ahead * (BoxMiddle.Z - BoxHalf.Z)))
            {
                // The sea stops it the way deep water does.
                _middle = new Vec3d(from.X, _middle.Y, from.Z);
                Velocity = new Vec3d(-0.15 * Velocity.X, Velocity.Y, -0.15 * Velocity.Z);
            }
            double angle = _spin.Length * seconds;
            if (angle > 1e-12) Turn = (Quatd.FromAxisAngle(_spin, angle) * Turn).Normalized;
        }

        /// <summary>Standing still on its wheels it's left alone, or it would slowly creep down every slope.</summary>
        private bool Rests(double seconds, double pedal, int touching)
        {
            bool still = pedal == 0 && touching >= 3 && Velocity.Length < Creep && _spin.Length < Creep;
            _still = still ? _still + seconds : 0;
            if (!Parked) return false;
            Velocity = _spin = Vec3d.Zero;
            return true;
        }

        private void TurnWheel(double seconds, double steer)
        {
            double speed = Speed, most = Math.Min(MostSteer, Math.Atan(Wheelbase * HoldsAside / Math.Max(speed * speed, 0.1)) + 1.2 * Constants.Degree);
            double goal = steer * most, rate = (Math.Abs(goal) < Math.Abs(Steer) || goal * Steer < 0 ? Straightens : Steers) * seconds;
            // At speed the hands move less.
            rate /= 1 + Math.Abs(speed) / 14;
            Steer += Math.Clamp(goal - Steer, -rate, rate);
        }

        private static double Grip(Footing footing) => footing switch { Footing.Sand => 0.62, Footing.Metal => 0.75, _ => 0.95 };
        private static double Sinks(Footing footing) => footing == Footing.Sand ? 0.045 : 0.014;

        private void Roll(Wheel wheel, double push, double brake, bool locked, double seconds, ref Vec3d force, ref Vec3d torque)
        {
            Vec3d up = Up, ahead = wheel.Steers ? Quatd.FromAxisAngle(up, SteerOf(wheel)).Rotate(Ahead) : Ahead;
            double rolls = Vec3d.Dot(Velocity, ahead);
            if (!wheel.Touches)
            {
                wheel.Turned += locked ? 0 : rolls / WheelRadius * seconds;
                wheel.Slides = 0;
                return;
            }
            Vec3d normal = wheel.Normal, arm = wheel.Ground - _middle, going = Velocity + Vec3d.Cross(_spin, arm);
            ahead = ahead.Without(normal).Normalized;
            Vec3d side = Vec3d.Cross(normal, ahead);
            rolls = Vec3d.Dot(going, ahead);
            double slips = Vec3d.Dot(going, side), carried = Mass / 4, hold = Grip(wheel.Footing) * wheel.Load;
            // Stiff enough to stand still, but never so stiff that a step overshoots.
            double stiff = 0.4 * carried / seconds;
            double aside = -slips * Math.Min(stiff, CornerStiffness * wheel.Load / Math.Max(Math.Abs(rolls), 0.1));
            double stops = locked ? hold : brake * carried + Sinks(wheel.Footing) * wheel.Load;
            double along = push - Math.Clamp(rolls * stiff, -stops, stops);

            double wanted = Math.Sqrt(aside * aside + along * along);
            wheel.Slides = hold > 0 ? Math.Max(wanted / hold - 1, 0) : 0;
            if (wanted > 1e-9)
            {
                // Holds up to its grip, and a little less once it slides.
                double holds = hold * (wheel.Slides > 0 ? Math.Max(1 - 0.15 * wheel.Slides, 0.8) : 1), part = Math.Min(holds / wanted, 1);
                aside *= part;
                along *= part;
            }
            double spins = Math.Abs(push) > hold ? Math.Sign(push) * (Math.Abs(push) / Math.Max(hold, 1) - 1) * 4 : 0;
            wheel.Turned += locked ? 0 : (rolls + spins) / WheelRadius * seconds;

            Vec3d all = up * wheel.Load + ahead * along + side * aside;
            force += all;
            torque += Vec3d.Cross(arm, all);
        }

        /// <summary>The wheel on the inside of a turn goes round a smaller circle.</summary>
        public double SteerOf(Wheel wheel)
        {
            if (!wheel.Steers || Math.Abs(Steer) < 1e-4) return 0;
            return Math.Atan(Wheelbase / (Wheelbase / Math.Tan(Steer) - wheel.At.X));
        }

        private void Collide()
        {
            if (_road.Clear(Place + Turn.Rotate(BoxMiddle), BoxHalf, Turn)) return;
            Vec3d place = Place, farthest = Vec3d.Zero;
            foreach (var (at, radius) in Balls)
            {
                Vec3d ball = place + Turn.Rotate(at), way = _road.WayOut(ball, radius);
                double deep = way.Length;
                if (deep < 1e-5) continue;
                Vec3d normal = way / deep, arm = ball - normal * radius - _middle;
                if (deep > farthest.Length) farthest = way;
                Vec3d going = Velocity + Vec3d.Cross(_spin, arm);
                double into = -Vec3d.Dot(going, normal);
                if (into <= 0) continue;
                Bumped = Math.Max(Bumped, into);
                double hit = (1 + Bounces) * into / Give(arm, normal);
                Knock(arm, normal * hit);
                Vec3d scrape = going.Without(normal);
                double slides = scrape.Length;
                if (slides < 1e-3) continue;
                Vec3d along = scrape / slides;
                Knock(arm, along * -Math.Min(Scrapes * hit, slides / Give(arm, along)));
            }
            _middle += farthest * 0.7;
        }

        /// <summary>How fast a spot on the body gets for each Ns.</summary>
        private double Give(Vec3d arm, Vec3d way) => 1 / Mass + Vec3d.Dot(way, Vec3d.Cross(Spun(Vec3d.Cross(arm, way)), arm));

        private void Knock(Vec3d arm, Vec3d push)
        {
            Velocity += push / Mass;
            _spin += Spun(Vec3d.Cross(arm, push));
        }

        private Vec3d Spun(Vec3d torque)
        {
            Vec3d own = Turn.InverseRotate(torque);
            return Turn.Rotate(new Vec3d(own.X / Inertia.X, own.Y / Inertia.Y, own.Z / Inertia.Z));
        }

        /// <summary>Around the bumper, the cab, the bed's edge and the guard behind the cab.</summary>
        private static IEnumerable<(Vec3d, double)> MakeBalls()
        {
            foreach (double x in new[] { -0.55, -0.18, 0.18, 0.55 })
            {
                yield return (new Vec3d(x, 0.5, 0.5), 0.2);
                yield return (new Vec3d(x, 0.95, 0.42), 0.2);
                yield return (new Vec3d(x, 0.72, -2.7), 0.2);
                yield return (new Vec3d(x, 1.62, -0.42), 0.2);
            }
            foreach (double x in new[] { -0.55, 0.55 })
            {
                foreach (double z in new[] { -0.55, -1.0, -1.35, -1.75, -2.15, -2.45 }) yield return (new Vec3d(x, 0.82, z), 0.2);
                foreach (double z in new[] { 0.1, -0.2 }) yield return (new Vec3d(x, 1.25, z), 0.2);
                yield return (new Vec3d(x, 0.6, -0.45), 0.2);
                yield return (new Vec3d(x, 0.55, -1.0), 0.15);
            }
        }
    }
}
