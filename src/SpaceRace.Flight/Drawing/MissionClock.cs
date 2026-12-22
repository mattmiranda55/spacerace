namespace SpaceRace.Flight
{
    /// <summary>
    /// The same as <see cref="FlightClock"/> for both halves of a mission. The booster is drawn from the very step it's
    /// let go in, exactly where it was as part of the rocket.
    /// </summary>
    public sealed class MissionClock
    {
        public readonly Mission Mission;
        private Placement _upperBefore, _upperAfter, _boosterBefore, _boosterAfter;
        private bool _hasBooster;
        private double _left;

        public MissionClock(Mission mission)
        {
            Mission = mission;
            _upperBefore = _upperAfter = Placement.Of(mission.Upper);
            Blend();
        }

        public Placement Upper { get; private set; }
        /// <summary>Means nothing until there is a booster.</summary>
        public Placement Booster { get; private set; }
        /// <summary>The half the player is with.</summary>
        public Placement Now => Mission.Flown == MissionHalf.Upper ? Upper : Booster;

        public void Advance(double seconds)
        {
            _left += seconds;
            while (_left >= Flight.StepLength)
            {
                _left -= Flight.StepLength;
                Mission.Step();
                _upperBefore = _upperAfter;
                _upperAfter = PlacementOf(Mission.Upper);
                if (Mission.Booster == null) continue;
                // Both are measured from the same spot on the rocket, so before they parted they were in the same place.
                _boosterBefore = _hasBooster ? _boosterAfter : _upperBefore;
                _boosterAfter = PlacementOf(Mission.Booster);
                _hasBooster = true;
            }
            Blend();
        }

        private void Blend()
        {
            if (Mission.Booster != null && !_hasBooster)
            {
                // Let go between steps, so it hasn't moved on its own yet.
                (_boosterBefore, _boosterAfter) = (_upperBefore, _upperAfter);
                _hasBooster = true;
            }
            double part = _left / Flight.StepLength;
            Upper = Placement.Blend(_upperBefore, _upperAfter, part);
            Booster = Placement.Blend(_boosterBefore, _boosterAfter, part);
        }

        /// <summary>A crashed half stops flying, so the ground has to carry it along with it while the other flies on.</summary>
        private Placement PlacementOf(Flight flight)
        {
            Placement still = Placement.Of(flight);
            double since = Mission.Time - still.Time;
            Vec3d spin = flight.Body.Spin;
            if (since <= 0 || spin.LengthSquared == 0) return still;
            Quatd turned = Quatd.FromAxisAngle(spin.Normalized, spin.Length * since);
            return new Placement(Mission.Time, turned.Rotate(still.Base), turned * still.Attitude);
        }
    }
}
