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
        private Placement _trunkBefore, _trunkAfter;
        private bool _hasBooster, _hasTrunk;
        private double _left;

        public MissionClock(Mission mission)
        {
            Mission = mission;
            _upperBefore = _upperAfter = Placement.Of(mission.Upper);
            if (mission.Station != null) _stationBefore = _stationAfter = Placement.Of(mission.Station);
            Blend();
        }

        private Placement _stationBefore, _stationAfter;
        /// <summary>Means nothing without a station.</summary>
        public Placement Station { get; private set; }

        public Placement Upper { get; private set; }
        /// <summary>Means nothing until there is a booster.</summary>
        public Placement Booster { get; private set; }
        /// <summary>The same for the capsule's trunk.</summary>
        public Placement Trunk { get; private set; }
        /// <summary>The half the player is with.</summary>
        public Placement Now => Mission.Flown == MissionHalf.Upper ? Upper : Booster;

        /// <summary>How far the picture is from the last step but one to the last, from 0 to 1.</summary>
        public double Part => _left / Flight.StepLength;

        public void Advance(double seconds)
        {
            _left += seconds;
            while (_left >= Flight.StepLength)
            {
                _left -= Flight.StepLength;
                Mission.Step();
                _upperBefore = _upperAfter;
                _upperAfter = PlacementOf(Mission.Upper);
                if (Mission.Station != null)
                {
                    _stationBefore = _stationAfter;
                    _stationAfter = Placement.Of(Mission.Station);
                }
                if (Mission.Trunk != null)
                {
                    _trunkBefore = _hasTrunk ? _trunkAfter : _upperBefore;
                    _trunkAfter = PlacementOf(Mission.Trunk);
                    _hasTrunk = true;
                }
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
            if (Mission.Trunk != null && !_hasTrunk)
            {
                (_trunkBefore, _trunkAfter) = (_upperBefore, _upperAfter);
                _hasTrunk = true;
            }
            double part = _left / Flight.StepLength;
            Upper = Placement.Blend(_upperBefore, _upperAfter, part);
            Booster = Placement.Blend(_boosterBefore, _boosterAfter, part);
            if (Mission.Station != null) Station = Placement.Blend(_stationBefore, _stationAfter, part);
            Trunk = Placement.Blend(_trunkBefore, _trunkAfter, part);
        }

        private Placement PlacementOf(Flight flight) => Placement.Carried(flight, Mission.Time);
    }
}
