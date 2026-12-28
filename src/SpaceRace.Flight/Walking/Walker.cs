using System;

namespace SpaceRace.Flight
{
    /// <summary>A person on foot: walking, running and jumping over the ground, up steps and along walls.</summary>
    public sealed class Walker
    {
        public const double Tall = 1.8, Radius = 0.28;
        /// <summary>The animations in art/astronaut/moves.py go this fast, in m/s.</summary>
        public const double WalkSpeed = 1.7, SideSpeed = 1.5, BackSpeed = 1.4, RunSpeed = 4.8, RunAsideSpeed = 4.4;
        /// <summary>Gets nearly half a meter off the ground.</summary>
        public const double JumpSpeed = 3;
        /// <summary>The highest step to walk up or down without jumping.</summary>
        public const double Step = 0.38;
        /// <summary>The steepest ground to stand on, as the upward part of its normal. 48 degrees.</summary>
        public const double Steepest = 0.67;

        private const double SpeedsUp = 9, SlowsDown = 12, InTheAir = 2.5;
        private const double StepBefore = 0.17, Skin = 0.01, LongestStep = 1 / 60.0, LongestFrame = 0.1;
        /// <summary>How quickly the eyes catch up with a step, per second.</summary>
        private const double Settles = 13;

        private static readonly Vec3d Up = Vec3d.UnitY;
        private readonly ISolids _solids;

        public Vec3d Feet { get; private set; }
        public Vec3d Velocity { get; private set; }
        public bool OnGround { get; private set; }
        public Footing Footing { get; private set; }
        /// <summary>Which way they look, in radians from north toward east.</summary>
        public double Turn;
        /// <summary>How fast they hit the ground in the last <see cref="Advance"/>, in m/s. 0 if they didn't.</summary>
        public double Landed { get; private set; }
        public bool Jumped { get; private set; }
        /// <summary>How far above their real place they're drawn, so a step up is smooth.</summary>
        public double Smoothing { get; private set; }

        public Walker(ISolids solids, Vec3d feet, double turn)
        {
            _solids = solids; Feet = feet; Turn = turn;
        }

        public Vec3d Forward => new Vec3d(Math.Sin(Turn), 0, Math.Cos(Turn));
        public Vec3d Right => new Vec3d(Math.Cos(Turn), 0, -Math.Sin(Turn));
        /// <summary>How fast they go to their right and ahead.</summary>
        public (double right, double forward) Going => (Vec3d.Dot(Velocity, Right), Vec3d.Dot(Velocity, Forward));

        /// <summary>Takes them along with the floor they stand on.</summary>
        public void Carry(Vec3d by) => Feet += by;

        /// <param name="right">From -1 to 1.</param>
        /// <param name="forward">From -1 to 1.</param>
        public void Advance(double seconds, double right, double forward, bool run, bool jump)
        {
            Landed = 0;
            Jumped = false;
            seconds = Math.Min(seconds, LongestFrame);
            int steps = (int)Math.Ceiling(seconds / LongestStep - 1e-9);
            for (int i = 0; i < steps; i++) Move(seconds / steps, Wanted(right, forward, run), jump && i == 0);
        }

        private Vec3d Wanted(double right, double forward, bool run)
        {
            var way = new Vec3d(right, 0, forward);
            if (way.LengthSquared < 1e-6) return Vec3d.Zero;
            way = way.ClampedTo(1);
            double aside = Math.Min(Math.Abs(Math.Atan2(way.X, Math.Abs(way.Z))) / (Math.PI / 2), 1);
            double speed = run && way.Z > 0.01 ? RunSpeed + (RunAsideSpeed - RunSpeed) * Math.Min(aside * 2, 1)
                : (way.Z < 0 ? BackSpeed : WalkSpeed) * (1 - aside) + SideSpeed * aside;
            return (Right * way.X + Forward * way.Z) * speed;
        }

        private void Move(double seconds, Vec3d wanted, bool jump)
        {
            double before = Feet.Y;
            bool wasOnGround = OnGround;
            Feet += _solids.WayOut(Feet);

            var level = new Vec3d(Velocity.X, 0, Velocity.Z);
            double changes = !OnGround ? InTheAir : wanted.LengthSquared > level.LengthSquared * 0.9 ? SpeedsUp : SlowsDown;
            level += (wanted - level).ClampedTo(changes * seconds);
            double climb = OnGround ? 0 : Velocity.Y;
            if (jump && OnGround)
            {
                climb = JumpSpeed;
                OnGround = false;
                Jumped = true;
            }

            Vec3d from = Feet;
            Slide(level * seconds, ref level);
            if (!_solids.Allows(Feet))
            {
                Feet = from;
                level = Vec3d.Zero;
            }

            if (OnGround) StayDown();
            else climb = Fall(climb, seconds, ref level);
            Velocity = new Vec3d(level.X, OnGround ? 0 : climb, level.Z);
            if (OnGround && wasOnGround) Smoothing -= Feet.Y - before;
            Smoothing *= Math.Exp(-Settles * seconds);
        }

        /// <summary>Goes over level ground or up a slope, along walls, and up steps. A wall takes away the speed toward it.</summary>
        private void Slide(Vec3d move, ref Vec3d speed)
        {
            for (int i = 0; i < 4 && move.LengthSquared > 1e-12; i++)
            {
                double far = move.Length;
                Vec3d way = move / far;
                if (!(_solids.Sweep(Feet, way, far + Skin) is Touch touch))
                {
                    Feet += move;
                    return;
                }
                double free = Math.Clamp(touch.Distance - Skin, 0, far);
                Feet += way * free;
                move -= way * free;
                if (OnGround && touch.Normal.Y >= Steepest)
                {
                    Vec3d along = move.Without(touch.Normal);
                    move = along.LengthSquared > 1e-12 ? along * (move.Length / along.Length) : Vec3d.Zero;
                    continue;
                }
                if (OnGround && StepUp(move)) return;
                Vec3d wall = touch.Normal.Without(Up);
                if (wall.LengthSquared < 1e-9) return;
                wall = wall.Normalized;
                move = move.Without(wall);
                if (Vec3d.Dot(speed, wall) < 0) speed = speed.Without(wall);
            }
        }

        /// <summary>Climbs something low enough, if there's room to stand on it.</summary>
        private bool StepUp(Vec3d move)
        {
            Vec3d level = move.Without(Up);
            if (level.LengthSquared < 1e-12) return false;
            Vec3d way = level.Normalized;
            double up = Room(Feet, Up, Step);
            Vec3d raised = Feet + Up * up;
            // The whole foot has to fit on top, or every wall would be a step.
            double ahead = Room(raised, way, Radius + 0.1);
            if (ahead < level.Length + 0.02) return false;
            if (!(_solids.Under(raised + way * Math.Min(ahead + Radius, Radius + 0.1), up + Skin) is Touch top) || top.Normal.Y < Steepest) return false;
            raised += way * Math.Min(level.Length, ahead);
            Feet = raised - Up * Room(raised, -Up, up);
            return true;
        }

        private double Room(Vec3d feet, Vec3d way, double most) =>
            _solids.Sweep(feet, way, most + Skin) is Touch touch ? Math.Clamp(touch.Distance - Skin, 0, most) : most;

        private bool Holds(Touch touch, Vec3d feet, out Footing footing)
        {
            footing = touch.Footing;
            if (touch.Normal.Y >= Steepest) return true;
            // On the edge of a step the capsule touches with its side, but there's ground under the middle. On steep stairs that's the step before.
            if (!(_solids.Under(feet + Up * Step, Step * 2 + StepBefore) is Touch under) || under.Normal.Y < Steepest) return false;
            footing = under.Footing;
            return true;
        }

        /// <summary>Follows the ground down, unless it's too far below.</summary>
        private void StayDown()
        {
            if (_solids.Sweep(Feet, -Up, Step + Skin) is Touch touch && Holds(touch, Feet - Up * touch.Distance, out Footing footing))
            {
                Feet -= Up * (touch.Distance - Skin);
                Footing = footing;
            }
            else OnGround = false;
        }

        private double Fall(double climb, double seconds, ref Vec3d level)
        {
            double after = climb - Constants.StandardGravity * seconds, move = (climb + after) / 2 * seconds;
            Vec3d way = move > 0 ? Up : -Up;
            if (!(_solids.Sweep(Feet, way, Math.Abs(move) + Skin) is Touch touch))
            {
                Feet += Up * move;
                return after;
            }
            Feet += way * Math.Max(touch.Distance - Skin, 0);
            if (move > 0) return 0;
            if (Holds(touch, Feet, out Footing footing))
            {
                OnGround = true;
                Footing = footing;
                Landed = -after;
                return 0;
            }
            // Too steep to stand on, so they slide down it.
            Vec3d slide = new Vec3d(level.X, after, level.Z).Without(touch.Normal);
            level = new Vec3d(slide.X, 0, slide.Z);
            Vec3d rest = slide * seconds;
            double far = rest.Length;
            if (far > 1e-9) Feet += rest * (Room(Feet, rest / far, far) / far);
            return Math.Min(slide.Y, 0);
        }
    }
}
