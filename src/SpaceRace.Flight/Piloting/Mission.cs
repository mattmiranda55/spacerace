using System;

namespace SpaceRace.Flight
{
    /// <summary>The two craft a launch turns into: what goes to orbit, and the booster that comes back.</summary>
    public enum MissionHalf { Upper, Booster }

    /// <summary>
    /// A whole launch. The player flies one half and the autopilot flies the other, and they can swap at any moment.
    /// Before the booster is let go there's only the upper half, and that's the whole rocket.
    /// </summary>
    public sealed class Mission
    {
        /// <summary>Share of the booster's propellant that gets it home with some to spare.</summary>
        public const double ReserveToLand = 0.15;
        /// <summary>For a booster that isn't coming back. Running dry stops the engine before the air is thin enough.</summary>
        public const double ReserveToDrop = 0.02;

        private readonly GroundSite _landing;
        private OrbitPilot? _orbitPilot;
        private BoosterPilot? _boosterPilot;
        private bool _autopilot;

        /// <param name="landing">Where the booster comes back to.</param>
        public Mission(Rocket rocket, CelestialBody body, GroundSite pad, GroundSite landing, double orbitAltitude = 100_000, bool ascentAssist = true, bool landingAssist = true)
        {
            OrbitAltitude = orbitAltitude;
            BoosterReserve = rocket.Legs(0) == null ? ReserveToDrop : ReserveToLand;
            _landing = landing;
            AscentAssist = ascentAssist;
            LandingAssist = landingAssist;
            Upper = new Flight(rocket, body, pad);
            TakeControls();
        }

        /// <summary>Height of the orbit to reach, in meters.</summary>
        public double OrbitAltitude { get; }
        /// <summary>Share of the first stage's propellant to leave in it.</summary>
        public double BoosterReserve { get; }

        /// <summary>The whole rocket, then what's left of it. In the end, the satellite.</summary>
        public Flight Upper { get; }
        /// <summary>Null until it's let go.</summary>
        public Flight? Booster { get; private set; }
        /// <summary>The half the player is with.</summary>
        public MissionHalf Flown { get; private set; } = MissionHalf.Upper;
        /// <summary>The player's controls for that half. New ones after every swap.</summary>
        public HandControls Hands { get; private set; } = null!;

        public Flight Current => Of(Flown)!;
        public Flight? Of(MissionHalf half) => half == MissionHalf.Upper ? Upper : Booster;
        /// <summary>A crashed half stops, so this is the later of the two.</summary>
        public double Time => Math.Max(Upper.State.Time, Booster?.State.Time ?? 0);

        /// <summary>The satellite is on its own and staying up.</summary>
        public bool SatelliteInOrbit => Upper.State.Stage == Upper.Rocket.Stages.Count - 1 && Ascent.InOrbit(Upper);
        /// <summary>Neither half has anything left to do.</summary>
        public bool Over => (Upper.State.Phase == FlightPhase.Crashed || Upper.State.Stage == Upper.Rocket.Stages.Count - 1)
            && Booster?.State.Phase != FlightPhase.Flying;
        public bool BoosterLanded => Booster?.State.Phase == FlightPhase.Grounded;

        /// <summary>The autopilot flies the player's half too. It's still theirs to take back.</summary>
        public bool Autopilot
        {
            get => _autopilot;
            set
            {
                if (_autopilot == value) return;
                _autopilot = value;
                TakeControls();
            }
        }

        public bool AscentAssist { get; private set; }
        public bool LandingAssist { get; private set; }

        /// <summary>The assist for the half being flown. Each half remembers its own.</summary>
        public bool Assist
        {
            get => Flown == MissionHalf.Upper ? AscentAssist : LandingAssist;
            set
            {
                if (Flown == MissionHalf.Upper) AscentAssist = value;
                else LandingAssist = value;
                if (Hands is LaunchHandPilot launch) launch.AscentAssist = AscentAssist;
                if (Hands is BoosterHandPilot landing) landing.LandingAssist = LandingAssist;
            }
        }

        /// <summary>Goes to the other half. The autopilot takes over the one that's left.</summary>
        public bool SwitchTo(MissionHalf half)
        {
            if (half == Flown || Of(half) == null) return false;
            Flown = half;
            TakeControls();
            return true;
        }

        /// <summary>Lets the next stage of the upper half go: the booster first, and the satellite last.</summary>
        public bool Separate()
        {
            Flight? dropped = Upper.Separate();
            Booster ??= dropped;
            return dropped != null || Upper.Parting;
        }

        /// <summary>One flight step for both halves, so they stay at the same moment.</summary>
        public void Step()
        {
            Upper.Step(PilotOf(MissionHalf.Upper));
            Booster ??= Upper.Dropped;
            Booster?.Step(PilotOf(MissionHalf.Booster));
        }

        private IPilot PilotOf(MissionHalf half)
        {
            if (half == Flown && !Autopilot) return Hands;
            // Made when it takes over, so it starts by looking at where things are.
            if (half == MissionHalf.Upper) return _orbitPilot ??= new OrbitPilot(OrbitAltitude, BoosterReserve);
            return _boosterPilot ??= new BoosterPilot(_landing);
        }

        private void TakeControls()
        {
            Hands = Flown == MissionHalf.Upper
                ? new LaunchHandPilot(OrbitAltitude, BoosterReserve) { AscentAssist = AscentAssist }
                : (HandControls)new BoosterHandPilot(_landing) { LandingAssist = LandingAssist };
            if (Autopilot) return;
            if (Flown == MissionHalf.Upper) _orbitPilot = null;
            else _boosterPilot = null;
        }
    }
}
