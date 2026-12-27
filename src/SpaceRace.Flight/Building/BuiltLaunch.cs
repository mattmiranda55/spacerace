using System.Collections.Generic;

namespace SpaceRace.Flight
{
    /// <summary>
    /// A rocket from the VAB with everything it lets go of, all flying at once. The player flies one of them and can swap.
    /// The rocket goes on to orbit without them, and a booster that can land comes home.
    /// </summary>
    public sealed class BuiltLaunch
    {
        /// <summary>Boosters that come home together land this many meters apart.</summary>
        private const double SpotsApart = 60;
        private const double OrbitAltitude = 100_000;

        public readonly BuiltFlight Rocket;
        private readonly List<IPilot?> _pilots = new List<IPilot?> { null };
        /// <summary>Where each piece comes down. Null if it can't land.</summary>
        private readonly List<GroundSite?> _spots = new List<GroundSite?>();
        private readonly GroundSite _landing;
        private int _forTower;
        private int _landings;

        public double Time { get; private set; }
        public IReadOnlyList<BuiltFlight> Pieces => Rocket.Pieces;

        /// <summary>Where the rocket stood.</summary>
        public readonly LaunchPad Pad;

        /// <summary>Catches the first piece that has pins and no legs.</summary>
        public readonly CatchTower Tower;

        /// <param name="landing">Where the first booster comes back to.</param>
        public BuiltLaunch(BuiltRocket rocket, CelestialBody body, GroundSite landing, bool assist = true, bool landingAssist = true)
        {
            Pad = LaunchPad.For(rocket);
            Rocket = new BuiltFlight(rocket, body, Pad.Site);
            _landing = landing;
            Tower = new CatchTower(body);
            RocketAssist = assist;
            LandingAssist = landingAssist;
            Hands = NewHands();
        }

        /// <summary>The one the player is with: 0 is the rocket, and its pieces count from 1 in the order they went.</summary>
        public int Flown { get; private set; }
        public BuiltFlight Current => Of(Flown);
        /// <summary>The player's controls for that one. New ones after every swap.</summary>
        public HandControls Hands { get; private set; }

        public BuiltFlight Of(int craft) => craft == 0 ? Rocket : Pieces[craft - 1];

        /// <summary>Where one of them is meant to land, if it can.</summary>
        public GroundSite? SpotOf(int craft) => craft > 0 && craft <= _spots.Count ? _spots[craft - 1] : null;

        public bool RocketAssist { get; private set; }
        public bool LandingAssist { get; private set; }

        /// <summary>For the one being flown. Going up and landing each remember their own.</summary>
        public bool Assist
        {
            get => Hands is BoosterHandPilot ? LandingAssist : RocketAssist;
            set
            {
                if (Hands is BoosterHandPilot landing) landing.LandingAssist = LandingAssist = value;
                else ((BuiltHandPilot)Hands).Assist = RocketAssist = value;
            }
        }

        /// <summary>The next one the player can fly, or the same if there's no other.</summary>
        public int Next
        {
            get
            {
                int count = Pieces.Count + 1;
                for (int on = 1; on < count; on++)
                {
                    int craft = (Flown + on) % count;
                    if (craft == 0 || Of(craft).Guided && Of(craft).State.Phase == FlightPhase.Flying) return craft;
                }
                return Flown;
            }
        }

        public bool SwitchTo(int craft)
        {
            if (craft == Flown) return false;
            Planned();
            Flown = craft;
            _pilots[craft] = null;
            Hands = NewHands();
            return true;
        }

        public void Step()
        {
            StepOne(0);
            // Pieces it let go of just now are still where they were before this step, so they need it too.
            Planned();
            for (int craft = 1; craft <= Pieces.Count; craft++)
            {
                StepOne(craft);
                Of(craft).FeelExhaust(Rocket);
            }
            Tower.Step(_forTower > 0 ? Of(_forTower) : null);
            Time += Flight.StepLength;
        }

        private void StepOne(int craft)
        {
            BuiltFlight flight = Of(craft);
            if (craft == _forTower && craft > 0) flight.State.SideTarget = CelestialBody.East(flight.State.Position);
            if (craft == Flown)
            {
                flight.Step(Hands);
                return;
            }
            // Made when it takes over, so it starts by looking at where things are. A stage on its way out of the booster lights first.
            if (_pilots[craft] == null && flight.Guided && !flight.Parting)
            {
                if (craft == 0) _pilots[craft] = new Careful(OrbitPilot.ForBuilt(OrbitAltitude));
                else if (SpotOf(craft) is GroundSite spot)
                {
                    var home = new BoosterPilot(spot);
                    // Its open panels make the air turn it engines first, which is the way it has to go.
                    _pilots[craft] = flight.ForTower ? home : (IPilot)new Careful(home);
                }
            }
            flight.Step(_pilots[craft]);
        }

        /// <summary>Gives everything that was let go a place to land, if it can.</summary>
        private void Planned()
        {
            while (_spots.Count < Pieces.Count)
            {
                BuiltFlight piece = Pieces[_spots.Count];
                bool lands = piece.CanLand;
                if (_forTower == 0 && piece.CanBeCaught)
                {
                    piece.ForTower = true;
                    _spots.Add(LaunchPad.Raised.Site);
                    _forTower = _spots.Count;
                }
                else _spots.Add(lands ? new GroundSite(_landing.Latitude + SpotsApart * _landings++ / Rocket.Body.Radius, _landing.Longitude) : (GroundSite?)null);
                _pilots.Add(null);
            }
        }

        private HandControls NewHands() => SpotOf(Flown) is GroundSite spot
            ? new BoosterHandPilot(spot) { LandingAssist = LandingAssist }
            : (HandControls)new BuiltHandPilot { Assist = RocketAssist };

        /// <summary>An autopilot made for the stock rockets, kept from pointing the nose further than this one can come back from.</summary>
        private sealed class Careful : IPilot
        {
            private readonly IPilot _pilot;
            public Careful(IPilot pilot) { _pilot = pilot; }

            public void Fly(Flight flight)
            {
                _pilot.Fly(flight);
                if (flight.State.NoseTarget.LengthSquared > 0) flight.State.NoseTarget = ((BuiltFlight)flight).WithinReach(flight.State.NoseTarget);
            }
        }
    }
}
