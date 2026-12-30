using System;

namespace SpaceRace.Flight
{
    /// <summary>
    /// Flies a capsule by hand once it's free of its rocket. In space the stick swings its nose and the throttle works its engines. On its
    /// heat shield the stick points its lift instead, and with the assist it heads home whenever the stick is let go and opens its parachutes in time.
    /// Next to a station it stays pointed at the port, and the same keys move it: ahead along its nose, sideways, up and down.
    /// </summary>
    public sealed class CapsuleHandPilot : HandControls
    {
        /// <summary>The keys move it instead of turning it from this close to a station, in meters.</summary>
        public const double MovesWithin = 1_000;
        /// <summary>How fast the assist lets it come at the port at most, in m/s: this at the port, and as much more as it takes to get there in this many seconds.</summary>
        private const double SlowestIn = 0.12, GetsThereIn = 20, Fastest = 8;

        private readonly CapsulePilot _home;
        private readonly Dock? _dock;
        private readonly Thrusting _jets = new Thrusting();

        public CapsuleHandPilot(CapsulePilot home, Dock? dock = null) { _home = home; _dock = dock; }

        public bool Assist = true;
        /// <summary>The way that's up for whoever steers, along the rocket's own axes. It's across the nose.</summary>
        public Vec3d Upward = Dock.SeatUp;
        /// <summary>The keys move it.</summary>
        public static bool Moves(Flight flight, Dock? dock) => dock is { Free: true } && dock.Distance < MovesWithin && !flight.State.BellyFirst && !flight.UnderParachutes && flight.Jets != null;

        public override void Fly(Flight flight)
        {
            FlightState s = flight.State;
            if (s.Phase != FlightPhase.Flying) return;
            s.SideCounts = false;
            if ((s.BellyFirst || flight.UnderParachutes) && flight.HasShield)
            {
                LetGoOfNose();
                flight.CutOff();
                _home.FlyByHand(flight, Stick(flight), Assist);
                return;
            }
            if (Moves(flight, _dock))
            {
                LetGoOfNose();
                flight.CutOff();
                Move(flight, _dock!);
                return;
            }
            s.SideTarget = Vec3d.Zero;
            SwingNose(flight);
            if (flight.Engine != null) MoveThrottle(flight);
        }

        private Vec3d _stays;

        /// <summary>Along a way that nobody steers it, it stops and then stays right there.</summary>
        private static (double speed, double stays) Hold(double asked, double at, double stays, double moves)
        {
            const double creeps = 0.03;
            if (Math.Abs(asked) > creeps) return (asked, at);
            // Taken over from someone else, or bumped away, it stays where it is by then.
            return Math.Abs(moves) > creeps || Math.Abs(stays - at) > 1 ? (0, at) : (Math.Clamp((stays - at) / 5, -creeps, creeps), stays);
        }

        private void Move(Flight flight, Dock dock)
        {
            Vec3d up = Upward.Without(Vec3d.UnitY).Normalized, wanted = (Vec3d.Cross(Vec3d.UnitY, up) * Right + up * Math.Clamp(Climb, -1, 1) + Vec3d.UnitY * Forward).ClampedTo(1);
            Thrusting.Face(flight, dock);
            if (!Assist)
            {
                flight.State.JetsAsked = wanted;
                return;
            }
            // Held down all the way in, it still docks gently.
            double fastest = Math.Min(SlowestIn + Math.Max(dock.Distance - Dock.SticksOut, 0) / GetsThereIn, Fastest);
            Vec3d speed = dock.Station.Attitude.InverseRotate(flight.State.Attitude.Rotate(wanted * fastest));
            var (x, atX) = Hold(speed.X, dock.Place.X, _stays.X, dock.Glide.X);
            var (y, atY) = Hold(speed.Y, dock.Place.Y, _stays.Y, dock.Glide.Y);
            var (z, atZ) = Hold(speed.Z, dock.Place.Z, _stays.Z, dock.Glide.Z);
            _stays = new Vec3d(atX, atY, atZ);
            _jets.Glide(flight, dock, new Vec3d(x, y, z));
        }
    }
}
