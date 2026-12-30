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
            if (mission.Dock != null) _stationBefore = _stationAfter = PlacementOf(mission.Dock.Station);
            Blend();
        }

        private Placement _stationBefore, _stationAfter;
        /// <summary>The station's port, and how the station is held. Means nothing without a crew.</summary>
        public Placement Station { get; private set; }
        private static Placement PlacementOf(Station station) => new Placement(station.Time, station.PointAt(Vec3d.Zero), station.Attitude);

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
                if (Mission.Dock != null)
                {
                    _stationBefore = _stationAfter;
                    _stationAfter = PlacementOf(Mission.Dock.Station);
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
            if (Mission.Dock != null) Station = Placement.Blend(_stationBefore, _stationAfter, part);
            Trunk = Placement.Blend(_trunkBefore, _trunkAfter, part);
        }

        private Placement PlacementOf(Flight flight) => Placement.Carried(flight, Mission.Time);
    }
}
