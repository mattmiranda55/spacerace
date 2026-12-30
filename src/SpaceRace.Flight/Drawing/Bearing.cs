using System;

namespace SpaceRace.Flight
{
    /// <summary>What a craft's nose is held on.</summary>
    public enum Pointing { Free, Prograde, Retrograde, Horizon, Target }

    /// <summary>Which way a craft points, the way whoever sits in it sees that. All in radians.</summary>
    public readonly struct Bearing
    {
        /// <summary>This close to a direction counts as pointing there.</summary>
        private const double Close = 4 * Constants.Degree;

        /// <summary>The nose above the horizon, from north toward east, and how far it's rolled to the right.</summary>
        public readonly double Pitch, Heading, Roll;
        /// <summary>How fast it turns: X nose up, Y nose to the right, Z rolling right.</summary>
        public readonly Vec3d Turns;
        /// <summary>How far it still has to turn, the same way round. Null when nothing holds it.</summary>
        public readonly Vec3d? Off;
        /// <summary>Where it's going, one long: X to the right, Y up and Z past the nose. Zero when it stands still.</summary>
        public readonly Vec3d Way;

        /// <param name="head">The way the pilot's head points, in the craft's own axes.</param>
        public Bearing(Flight flight, Vec3d head)
        {
            FlightState s = flight.State;
            Vec3d nose = Vec3d.UnitY, top = head.Without(nose).Normalized, right = Vec3d.Cross(nose, top);
            Vec3d Seen(Vec3d world) { Vec3d own = s.Attitude.InverseRotate(world); return new Vec3d(Vec3d.Dot(own, right), Vec3d.Dot(own, top), own.Y); }

            Vec3d up = Seen(CelestialBody.Up(s.Position)), level = flight.Nose.Without(CelestialBody.Up(s.Position));
            Pitch = Math.Asin(Math.Clamp(up.Z, -1, 1));
            // Straight up there's no heading and no roll.
            bool leans = level.Length > 1e-4;
            Roll = leans ? Math.Atan2(-up.X, up.Y) : 0;
            double heading = leans ? Math.Atan2(Vec3d.Dot(level, CelestialBody.East(s.Position)), Vec3d.Dot(level, CelestialBody.North(s.Position))) : 0;
            Heading = heading < 0 ? heading + 2 * Math.PI : heading;
            Turns = new Vec3d(Vec3d.Dot(s.TurnRate, right), -Vec3d.Dot(s.TurnRate, top), s.TurnRate.Y);
            Way = Seen(Goes(flight)).Normalized;

            Off = null;
            if (s.NoseTarget.LengthSquared == 0) return;
            Vec3d target = Seen(s.NoseTarget.Normalized), side = s.Attitude.InverseRotate(s.SideTarget).Without(nose);
            if (side.X < 0 && !s.BellyFirst) side = -side;
            Off = new Vec3d(Math.Asin(Math.Clamp(target.Y, -1, 1)), Math.Atan2(target.X, target.Z), side.LengthSquared == 0 ? 0 : Math.Atan2(-side.Z, side.X));
        }

        /// <summary>How fast it goes and where: through the air down there, and round the planet up in space.</summary>
        public static Vec3d Goes(Flight flight) => flight.State.Phase != FlightPhase.Flying ? Vec3d.Zero : flight.Altitude > flight.Body.Air.Top ? flight.State.Velocity : flight.SurfaceVelocity;

        public static Pointing At(Flight flight)
        {
            FlightState s = flight.State;
            Vec3d way = Goes(flight);
            if (s.Phase != FlightPhase.Flying || s.NoseTarget.LengthSquared == 0) return Pointing.Free;
            double off = way.LengthSquared == 0 ? Math.PI / 2 : Vec3d.Angle(s.NoseTarget, way);
            if (off < Close) return Pointing.Prograde;
            if (off > Math.PI - Close) return Pointing.Retrograde;
            return Math.Abs(Vec3d.Angle(s.NoseTarget, CelestialBody.Up(s.Position)) - Math.PI / 2) < Close ? Pointing.Horizon : Pointing.Target;
        }
    }
}
