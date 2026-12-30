using System;

namespace SpaceRace.Flight
{
    /// <summary>
    /// Fires a craft's small jets in short bursts until it has the speed it's meant to have. It leaves them off while the speed is close enough, like real ones, which are
    /// only ever fully on or off.
    /// </summary>
    internal sealed class Thrusting
    {
        /// <summary>A burst starts when it's off by more than this, in m/s, and stops once it's as close as one step can get it.</summary>
        private const double Starts = 0.008;
        private int _x, _y, _z;

        /// <param name="off">The speed that's still missing, in world axes.</param>
        /// <param name="starts">Leaves it alone below this, in m/s.</param>
        public void Fire(Flight flight, Vec3d off, double starts = Starts)
        {
            if (!(flight.Jets is JetSpec jets)) return;
            double step = jets.Push / flight.Mass.Mass * Flight.StepLength;
            Vec3d own = flight.State.Attitude.InverseRotate(off);
            flight.State.JetsAsked = new Vec3d(One(ref _x, own.X), One(ref _y, own.Y), One(ref _z, own.Z));

            double One(ref int on, double missing)
            {
                int way = Math.Sign(missing);
                if (on != 0 && (way != on || Math.Abs(missing) < step / 2)) on = 0;
                if (on == 0 && Math.Abs(missing) > Math.Max(starts, step / 2)) on = way;
                // The last step of a burst can be shorter.
                return on * Math.Min(Math.Abs(missing) / step, 1);
            }
        }

        /// <summary>Holds the capsule straight for the port, and moves it past the station at some speed, along the station's axes.</summary>
        public void Glide(Flight flight, Dock dock, Vec3d speed)
        {
            Face(flight, dock);
            Fire(flight, dock.Station.Attitude.Rotate(speed - dock.Glide));
        }

        public static void Face(Flight flight, Dock dock)
        {
            FlightState s = flight.State;
            (s.NoseTarget, s.SideTarget) = dock.Straight;
            s.SideCounts = true;
        }

        /// <summary>The fastest it can go toward something and still stop there in time, with some to spare.</summary>
        public static double StopsWithin(Flight flight, double meters) =>
            flight.Jets is JetSpec jets ? Math.Sqrt(2 * 0.4 * jets.Push / flight.Mass.Mass * Math.Max(meters, 0)) : 0;
    }
}
