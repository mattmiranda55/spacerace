using System;

namespace SpaceRace.Flight
{
    /// <summary>The two craft a launch turns into: what goes to orbit, and the booster that comes back.</summary>
    public enum MissionHalf { Upper, Booster }

    /// <summary>
    /// A whole launch. The player flies one half and the autopilot flies the other, and they can swap at any moment.
    /// Before the booster is let go there's only the upper half, and that's the whole rocket.
    /// </summary>
    public sealed class Mission : IMothership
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
        /// <param name="station">The one that's up there when it leaves, if there is one.</param>
        public Mission(Rocket rocket, CelestialBody body, GroundSite pad, GroundSite landing, double orbitAltitude = 100_000, bool ascentAssist = true, bool landingAssist = true, Station? station = null)
        {
            OrbitAltitude = station == null ? orbitAltitude : Math.Min(orbitAltitude, station.CatchUpHeight);
            Station = station;
            BoosterReserve = rocket.Legs(0) == null ? ReserveToDrop : ReserveToLand;
            _landing = landing;
            AscentAssist = ascentAssist;
            LandingAssist = landingAssist;
            Upper = new Flight(rocket, body, pad);
            Nose = rocket.Crewed ? new NoseHatch() : null;
            if (Nose != null && rocket.Jets != null) Dock = Dock.With(station, new CapsuleVisitor(Upper, Nose));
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
        public bool SatelliteInOrbit => PayloadFree && Ascent.InOrbit(Upper);
        private bool PayloadFree => Upper.State.Stage >= Upper.Rocket.PayloadStage;
        /// <summary>Neither half has anything left to do.</summary>
        public bool Over => (Upper.State.Phase == FlightPhase.Crashed || PayloadFree)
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

        /// <summary>The capsule's way out. Null without one.</summary>
        public NoseHatch? Nose { get; }
        public JetPack SuitJets { get; } = JetPack.OnTheSuit();
        public Spacewalker? Outside { get; set; }
        public bool Away { get; set; }
        Flight IMothership.Ship => Upper;
        public Station? Station { get; }
        /// <summary>How the capsule is doing with it. Null without a crew, or a free port.</summary>
        public Dock? Dock { get; }
        /// <summary>Takes the capsule to the station and docks, or backs it off. Null while nothing does.</summary>
        public StationPilot? Meeting { get; private set; }
        private bool Attached => Dock is { Free: false };
        /// <summary>It can go to the station from here.</summary>
        public bool CanMeet => CanComeHome && Home == null && !Exposed && Dock is { Free: true, Broken: false } && !Upper.State.BellyFirst && Ascent.InOrbit(Upper);
        /// <summary>The keys move the capsule sideways instead of turning it.</summary>
        public bool Moves => CanComeHome && Home == null && Meeting == null && CapsuleHandPilot.Moves(Upper, Dock);
        /// <summary>It's at the station or close to it, so that's what everything goes by.</summary>
        public bool Beside => CanComeHome && Home == null && Dock != null && Dock.Distance < Nudging.MovesWithin && !Upper.State.BellyFirst && !Upper.UnderParachutes;
        /// <summary>It has been to the station, so what comes next is going home.</summary>
        public bool Visited { get; private set; }
        /// <summary>Something steers the capsule by itself.</summary>
        public bool CapsuleAlone => Home != null || Meeting != null;
        /// <summary>How far to go from the station before turning round for the way home, and how far it backs off by itself, in meters.</summary>
        private const double ClearFrom = 120, BacksOff = 8;
        /// <summary>The cap comes off the docking ring from this close, in meters.</summary>
        private const double OpensWithin = 1_500;
        private bool _homeNext;

        public void Meet(bool on)
        {
            if (on == (Meeting != null) || on && !CanMeet) return;
            Meeting = on ? new StationPilot(Dock!) : null;
            _homeNext = false;
            Autopilot = false;
            TakeControls();
        }

        /// <summary>Lets go of the station. The capsule backs off a little by itself.</summary>
        public bool Undock()
        {
            if (Dock == null || !Dock.LetGo()) return false;
            Meeting = new StationPilot(Dock, BacksOff);
            return true;
        }

        /// <summary>Which of the two it's time for, and the cap over the docking ring.</summary>
        private void SeeToStation()
        {
            if (Dock == null || Nose == null)
            {
                Station?.StepAlone(Flight.StepLength);
                return;
            }
            Dock.Advance(Flight.StepLength);
            Visited |= Dock.IsDocked;
            Nose.Docks = CanComeHome && Home == null && !_homeNext && !Upper.State.BellyFirst && !Upper.UnderParachutes && Dock.Distance < OpensWithin;
            if (Meeting != null && (!CanComeHome || Meeting.Now == StationPilot.Leg.Done || Dock.Step == DockStep.Docked))
            {
                Meeting = null;
                if (Flown == MissionHalf.Upper) TakeControls();
            }
            if (!_homeNext || Meeting != null) return;
            _homeNext = false;
            ComeHome(true);
        }

        /// <summary>The capsule goes round the planet and nothing pushes on it.</summary>
        public bool Coasts => CanComeHome && !Upper.State.EngineOn && !Upper.Parting && !Upper.State.BellyFirst && !Upper.UnderParachutes && Upper.Altitude > Upper.Body.Air.Top;
        /// <summary>Someone can go out and stay out for a while, or float over to the station.</summary>
        public bool CanOpenNose => Coasts && !CapsuleAlone && Ascent.InOrbit(Upper) && (Dock == null || (Dock.IsDocked ? Dock.WayIn != null && Dock.WayIn.Part.Livable : Dock.Free && Dock.Distance > Nudging.MovesWithin));
        /// <summary>The hatch is open or there's no air in the cabin, so the capsule has to stay where it is.</summary>
        public bool Exposed => Nose is { Seals: false } || Away;

        /// <summary>The capsule's trunk, once it's been let go.</summary>
        public Flight? Trunk { get; private set; }
        /// <summary>There's only a capsule left, so it can go home.</summary>
        public bool CanComeHome => CapsuleFree && Upper.State.Phase == FlightPhase.Flying;
        private bool CapsuleFree => Upper.Rocket.Crewed && PayloadFree;
        /// <summary>The capsule is back, and whole.</summary>
        public bool CapsuleHome => CapsuleFree && Upper.State.Phase == FlightPhase.Grounded;
        /// <summary>Brings the capsule home by itself. Null while the player flies it, or before that.</summary>
        public CapsulePilot? Home { get; private set; }

        public void ComeHome(bool on)
        {
            if (on == (Home != null) || on && (!CanComeHome || Exposed || Attached && !Dock!.LetGo())) return;
            if (on && Dock != null && Dock.Distance < ClearFrom && !Upper.State.BellyFirst && !Upper.UnderParachutes)
            {
                // It needs room to turn round.
                Meeting = new StationPilot(Dock, ClearFrom);
                _homeNext = true;
                return;
            }
            Meeting = null;
            Home = on ? new CapsulePilot(GroundSite.Splashdown) : null;
            Autopilot = false;
            TakeControls();
        }

        /// <summary>Turns the capsule's heat shield to the wind, or back.</summary>
        public void TurnShield()
        {
            if (!CanComeHome || CapsuleAlone || Attached || !Upper.HasShield || Upper.UnderParachutes || Exposed) return;
            Upper.State.BellyFirst = !Upper.State.BellyFirst;
            Upper.State.SideTarget = Vec3d.Zero;
            TakeControls();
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
                if (Hands is CapsuleHandPilot capsule) capsule.Assist = AscentAssist;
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
            if (Exposed || Attached || Meeting != null) return false;
            Flight? dropped = Upper.Separate();
            Booster ??= dropped;
            NoteTrunk();
            return dropped != null || Upper.Parting;
        }

        private void NoteTrunk()
        {
            if (Trunk != null || !Upper.Rocket.Crewed || Upper.State.Stage <= Upper.Rocket.PayloadStage) return;
            Trunk = Upper.Dropped;
            if (Flown == MissionHalf.Upper) TakeControls();
        }

        /// <summary>One flight step for both halves, so they stay at the same moment.</summary>
        public void Step()
        {
            Upper.Step(PilotOf(MissionHalf.Upper));
            SeeToStation();
            Nose?.Step(Flight.StepLength);
            if (!Away && Outside?.Pack != SuitJets) SuitJets.Refill(Flight.StepLength);
            Station?.FillPacks(Flight.StepLength, Outside?.Pack);
            Outside?.Step(Upper, Flight.StepLength);
            Booster ??= Upper.Dropped;
            NoteTrunk();
            Trunk?.Step();
            // Free of the rocket, a capsule has controls of its own.
            if (CanComeHome && Flown == MissionHalf.Upper && !(Hands is CapsuleHandPilot)) TakeControls();
            Booster?.Step(PilotOf(MissionHalf.Booster));
        }

        private IPilot? PilotOf(MissionHalf half)
        {
            // Nothing may light its engines in the sea.
            if (half == MissionHalf.Upper && (CapsuleHome || CapsuleFree && (Exposed || Attached))) return null;
            if (half == MissionHalf.Upper && CanComeHome)
            {
                // Left falling on its shield, it goes on home.
                if (half != Flown && (Upper.State.BellyFirst || Upper.UnderParachutes)) Home ??= new CapsulePilot(GroundSite.Splashdown);
                if (Home != null) return Home;
                if (Meeting != null) return Meeting;
                if (half == Flown) return Hands;
            }
            if (half == Flown && !Autopilot) return Hands;
            // Made when it takes over, so it starts by looking at where things are.
            if (half == MissionHalf.Upper) return _orbitPilot ??= new OrbitPilot(OrbitAltitude, BoosterReserve);
            return _boosterPilot ??= new BoosterPilot(_landing);
        }

        private void TakeControls()
        {
            Hands = Flown == MissionHalf.Upper && CapsuleFree ? new CapsuleHandPilot(new CapsulePilot(GroundSite.Splashdown), Dock) { Assist = AscentAssist }
                : Flown == MissionHalf.Upper
                ? (HandControls)new LaunchHandPilot(OrbitAltitude, BoosterReserve) { AscentAssist = AscentAssist }
                : new BoosterHandPilot(_landing) { LandingAssist = LandingAssist };
            if (Autopilot) return;
            if (Flown == MissionHalf.Upper) _orbitPilot = null;
            else _boosterPilot = null;
        }
    }
}
