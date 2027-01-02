using System;

namespace SpaceRace.Flight
{
    /// <summary>Flying by hand next to a station. It stays pointed at the port, and the keys move it: ahead along its nose, sideways, up and down.</summary>
    internal sealed class Nudging
    {
        /// <summary>The keys move it instead of turning it from this close to a station, in meters.</summary>
        public const double MovesWithin = 1_000;
        /// <summary>How fast the assist lets it come at the port at most, in m/s: this at the port, and as much more as it takes to get there in this many seconds.</summary>
        private const double SlowestIn = 0.12, GetsThereIn = 20, Fastest = 8;

        private readonly Thrusting _jets = new Thrusting();
        private Vec3d _stays;
        private (int port, double at) _last = (-1, 0);

        public static bool Within(Dock? dock) => dock is { Free: true, Carried: false } && dock.Distance < MovesWithin;

        /// <summary>Along a way that nobody steers it, it stops and then stays right there.</summary>
        private static (double speed, double stays) Hold(double asked, double at, double stays, double moves)
        {
            const double creeps = 0.03;
            if (Math.Abs(asked) > creeps) return (asked, at);
            // Taken over from someone else, or bumped away, it stays where it is by then.
            return Math.Abs(moves) > creeps || Math.Abs(stays - at) > 1 ? (0, at) : (Math.Clamp((stays - at) / 5, -creeps, creeps), stays);
        }

        /// <param name="keys">Right, up and ahead, each from -1 to 1.</param>
        /// <param name="upward">The way that's up for whoever steers, along the craft's own axes.</param>
        public void Move(Flight flight, Dock dock, Vec3d keys, Vec3d upward, bool assist)
        {
            Vec3d up = upward.Without(Vec3d.UnitY).Normalized, wanted = (Vec3d.Cross(Vec3d.UnitY, up) * keys.X + up * Math.Clamp(keys.Y, -1, 1) + Vec3d.UnitY * keys.Z).ClampedTo(1);
            Thrusting.Face(flight, dock);
            if (!assist)
            {
                flight.State.JetsAsked = wanted;
                return;
            }
            // Just taken over, or going for another port, it stays where it is.
            double now = flight.State.Time;
            if (_last.port != dock.Number || now - _last.at > 1.5 * Flight.StepLength) _stays = dock.Place;
            _last = (dock.Number, now);
            // Held down all the way in, it still docks gently.
            double fastest = Math.Min(SlowestIn + Math.Max(dock.Distance - Dock.SticksOut, 0) / GetsThereIn, Fastest);
            Vec3d speed = dock.Held.InverseRotate(flight.State.Attitude.Rotate(wanted * fastest));
            var (x, atX) = Hold(speed.X, dock.Place.X, _stays.X, dock.Glide.X);
            var (y, atY) = Hold(speed.Y, dock.Place.Y, _stays.Y, dock.Glide.Y);
            var (z, atZ) = Hold(speed.Z, dock.Place.Z, _stays.Z, dock.Glide.Z);
            _stays = new Vec3d(atX, atY, atZ);
            _jets.Glide(flight, dock, new Vec3d(x, y, z));
        }
    }
}
