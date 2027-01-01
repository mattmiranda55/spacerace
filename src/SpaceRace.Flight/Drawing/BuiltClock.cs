using System.Collections.Generic;

namespace SpaceRace.Flight
{
    /// <summary>The same as <see cref="FlightClock"/> for a rocket from the VAB and its pieces. A piece is drawn from the very step it's let go in.</summary>
    public sealed class BuiltClock
    {
        public readonly BuiltLaunch Launch;
        /// <summary>The rocket first, then its pieces.</summary>
        private readonly List<(Placement before, Placement after)> _steps = new List<(Placement, Placement)>();
        private CatchTower.Pose _armsBefore, _armsAfter;
        private (Placement before, Placement after)? _station;
        private double _left;

        public BuiltClock(BuiltLaunch launch)
        {
            Launch = launch;
            Placement now = Placement.Of(launch.Rocket);
            _steps.Add((now, now));
            _armsBefore = _armsAfter = launch.Tower.Now;
            if (launch.Station != null) _station = (Placement.Of(launch.Station), Placement.Of(launch.Station));
        }

        public Placement Of(int rocket)
        {
            // One that was let go between steps hasn't moved on its own yet.
            var (before, after) = _steps[rocket < _steps.Count ? rocket : 0];
            return Placement.Blend(before, after, Part);
        }

        /// <summary>How far it is from the last step but one to the last, from 0 to 1.</summary>
        public double Part => _left / Flight.StepLength;

        /// <summary>Means nothing without a station.</summary>
        public Placement Station => _station is var (before, after) ? Placement.Blend(before, after, Part) : default;

        /// <summary>The tower's arms.</summary>
        public CatchTower.Pose Arms => CatchTower.Pose.Blend(_armsBefore, _armsAfter, Part);

        public void Advance(double seconds)
        {
            _left += seconds;
            while (_left >= Flight.StepLength)
            {
                _left -= Flight.StepLength;
                Placement whole = _steps[0].after;
                Launch.Step();
                (_armsBefore, _armsAfter) = (_armsAfter, Launch.Tower.Now);
                _steps[0] = (whole, Placement.Carried(Launch.Rocket, Launch.Time));
                if (Launch.Station != null)
                {
                    // One that starts with what the rocket has just let go of was a part of it until then.
                    Pose first = Launch.Sits.Inverse;
                    _station = (_station?.after ?? new Placement(whole.Time, whole.PointAt(first.At), whole.Attitude * first.Turn), Placement.Of(Launch.Station));
                }
                for (int i = 0; i < Launch.Pieces.Count; i++)
                {
                    Placement after = Placement.Carried(Launch.Pieces[i], Launch.Time);
                    // Every piece keeps the rocket's own axes, so before they parted they were in the same place.
                    if (i + 1 < _steps.Count) _steps[i + 1] = (_steps[i + 1].after, after);
                    else _steps.Add((whole, after));
                }
            }
        }
    }
}
