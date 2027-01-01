namespace SpaceRace.Flight
{
    /// <summary>
    /// Where a rocket is drawn. Placed by its base, because the center of mass moves along the rocket as it
    /// burns propellant and drops stages.
    /// </summary>
    public readonly struct Placement
    {
        public readonly double Time;
        public readonly Vec3d Base;
        public readonly Quatd Attitude;

        public Placement(double time, Vec3d @base, Quatd attitude) { Time = time; Base = @base; Attitude = attitude; }

        public static Placement Of(Flight flight) => new Placement(flight.State.Time, flight.PointAt(0), flight.State.Attitude);

        /// <summary>A station's first part, and how the station is held.</summary>
        public static Placement Of(Station station) => new Placement(station.Time, station.PointAt(Vec3d.Zero), station.Attitude);

        /// <summary>A crashed rocket stops flying, so the ground has to carry it along while the others fly on.</summary>
        public static Placement Carried(Flight flight, double time)
        {
            Placement still = Of(flight);
            double since = time - still.Time;
            Vec3d spin = flight.Body.Spin;
            if (since <= 0 || spin.LengthSquared == 0) return still;
            Quatd turned = Quatd.FromAxisAngle(spin.Normalized, spin.Length * since);
            return new Placement(time, turned.Rotate(still.Base), turned * still.Attitude);
        }

        public static Placement Blend(Placement a, Placement b, double part) => new Placement(
            a.Time + (b.Time - a.Time) * part,
            a.Base + (b.Base - a.Base) * part,
            Quatd.Blend(a.Attitude, b.Attitude, part));

        /// <summary>A point on the rocket, in the world. Heights count from the base.</summary>
        public Vec3d PointAt(Vec3d body) => Base + Attitude.Rotate(body);
    }
}
