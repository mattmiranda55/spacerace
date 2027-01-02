using System.Collections.Generic;
using System.Linq;

namespace SpaceRace.Flight
{
    /// <summary>
    /// A rocket from the VAB with everything it lets go of, all flying at once. The player flies one of them and can swap.
    /// The rocket goes on to orbit without them, and a booster that can land comes home.
    /// </summary>
    public sealed class BuiltLaunch : IMothership
    {
        private const double LowOrbit = 100_000;
        /// <summary>A station's parts open once the stage that brought them is this far away, in meters.</summary>
        private const double OpensFrom = 60;

        public readonly BuiltFlight Rocket;
        private readonly List<IPilot?> _pilots = new List<IPilot?> { null };
        /// <summary>Where each piece comes down. Null if it can't land.</summary>
        private readonly List<GroundSite?> _spots = new List<GroundSite?>();
        private readonly GroundSite _landing;
        private int _forTower;
        private int _landings;
        /// <summary>Where the ship comes down. Null until it's on its way.</summary>
        private GroundSite? _homeSpot;
        /// <summary>Under this height the ship needs the tower for itself, in meters. It's taken lower if someone is watching what's there.</summary>
        private const double MakesRoomBelow = 60_000, MakesRoomAnyway = 15_000;

        public double Time { get; private set; }
        public IReadOnlyList<BuiltFlight> Pieces => Rocket.Pieces;

        /// <summary>Where the rocket stood.</summary>
        public readonly LaunchPad Pad;

        /// <summary>Catches the first piece that has pins and no legs, and then the ship if it's the same.</summary>
        public readonly CatchTower Tower;

        /// <summary>Null for a rocket without one.</summary>
        public readonly CargoBay? Cargo;
        /// <summary>Between the cabin and the cargo bay. Null without a bay.</summary>
        public readonly Airlock? Airlock;
        /// <summary>The jet packs that hang in the bay.</summary>
        public readonly JetPack[] Packs = { JetPack.Big(), JetPack.Big() };
        public JetPack SuitJets { get; } = JetPack.OnTheSuit();
        public Spacewalker? Outside { get; set; }
        public bool Away { get; set; }
        Flight IMothership.Ship => Rocket;

        /// <param name="landing">Where the first booster comes back to.</param>
        /// <param name="station">The one that's up there when it leaves, if there is one.</param>
        /// <param name="altitude">How high the autopilot goes. Left out, that depends on what it carries and on the station.</param>
        public BuiltLaunch(BuiltRocket rocket, CelestialBody body, GroundSite landing, bool assist = true, bool landingAssist = true, Station? station = null, double? altitude = null)
        {
            Pad = LaunchPad.For(rocket);
            Rocket = new BuiltFlight(rocket, body, Pad.Site);
            Cargo = CargoBay.Of(Rocket);
            Airlock = Cargo == null ? null : new Airlock();
            _landing = landing;
            _payload = PartVisitor.Of(Rocket);
            Station = station;
            Dock = Dock.With(station, _payload);
            OrbitAltitude = altitude ?? (_payload == null ? LowOrbit : station?.CatchUpHeight ?? Station.Height);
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
        public GroundSite? SpotOf(int craft) => craft == 0 ? _homeSpot : craft <= _spots.Count ? _spots[craft - 1] : null;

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
            SwitchToArm(false);
            Planned();
            Flown = craft;
            if (craft == 0) Meeting = null;
            _pilots[craft] = null;
            Hands = NewHands();
            return true;
        }

        // --- Station parts ---

        private readonly PartVisitor? _payload;
        /// <summary>The arm can be asked for help from this near to the port, in meters.</summary>
        private const double ArmFrom = 40;
        /// <summary>Keeps the rocket where it is while the player is with the arm.</summary>
        private BuiltHandPilot? _waits;
        /// <summary>The stage that brought them, by its number. 0 until it's let go.</summary>
        private int _carrier;
        /// <summary>The rocket's own axes in the station's, once what it carried is a part of that.</summary>
        internal Pose Sits { get; private set; }

        /// <summary>How high the autopilot takes it, in meters.</summary>
        public double OrbitAltitude { get; }
        /// <summary>The station up there. The first part that's let go in orbit starts one.</summary>
        public Station? Station { get; private set; }
        /// <summary>How the parts it carries are doing with a station. Null without both, and once they're part of it.</summary>
        public Dock? Dock { get; private set; }
        /// <summary>What it carried is a part of the station now.</summary>
        public bool Joined { get; private set; }
        /// <summary>The station or its robot arm has hold of it.</summary>
        public bool Attached => Dock != null && (!Dock.Free || Dock.Carried);
        /// <summary>Flies it to the station and docks. Null while nothing does.</summary>
        public StationPilot? Meeting { get; private set; }
        /// <summary>It can go to the station from here.</summary>
        public bool CanMeet => Dock is { Free: true, Broken: false, Carried: false } && Home == null && Rocket.Guided && Rocket.Jets != null && !Rocket.Parting && !_payload!.Alone && Rocket.State.Phase == FlightPhase.Flying && Ascent.InOrbit(Rocket);
        /// <summary>The keys move the rocket sideways instead of turning it.</summary>
        public bool Moves => Flown == 0 && _climb == null && Home == null && Meeting == null && BuiltHandPilot.Moves(Rocket, Dock);
        /// <summary>It's at the station or close to it, so that's what everything goes by.</summary>
        public bool Beside => Flown == 0 && Dock != null && Dock.Distance < Nudging.MovesWithin;

        /// <summary>The robot arm that can help with what it carries, or that the player is with. Null if there's none, or nothing is near enough.</summary>
        public RobotArm? Arm => Station?.Arms.FirstOrDefault(arm => arm.Ready && (AtArm || Flown == 0 && Dock is { IsDocked: false, Broken: false } && Dock.Distance < ArmFrom && arm.InReach(_payload!)));
        /// <summary>The player has the arm instead of the rocket, which waits where it is.</summary>
        public bool AtArm { get; private set; }

        public void SwitchToArm(bool on)
        {
            if (on == AtArm || on && Arm == null) return;
            Meeting = null;
            AtArm = on;
            _waits = on && Dock != null ? new BuiltHandPilot { Assist = true, Dock = Dock } : null;
            if (!on)
            {
                foreach (RobotArm arm in Station!.Arms) arm.Move(Vec3d.Zero);
                Hands = NewHands();
            }
        }

        public void Meet(bool on)
        {
            if (on == (Meeting != null) || on && !CanMeet) return;
            _climb = null;
            Meeting = on ? new StationPilot(Dock!) : null;
            if (Flown == 0) Hands = NewHands();
        }

        /// <summary>Turns the parts it carries a quarter round for the port.</summary>
        public void TurnPart()
        {
            if (Dock is { Free: true }) _payload!.Turn();
        }

        /// <summary>The next stage can go. While the station is still pulling it in, it has to wait.</summary>
        public bool CanStage => Dock == null || Dock.Free && !Dock.Carried || Dock.IsDocked;
        public void NextStage()
        {
            if (!CanStage) return;
            Meeting = null;
            Rocket.NextStage();
        }

        /// <summary>Once what it carried is let go, it's part of the station it was docked to. Let go in orbit without a station, it starts one.</summary>
        private void Join()
        {
            if (_payload == null || Joined || !_payload.Alone) return;
            if (Dock is { IsDocked: true })
            {
                Sits = Dock.Sits;
                Station!.Carry(null);
                Station.Add(_payload.Parts(Sits));
                FlightState s = Rocket.State;
                Vec3d place = Sits.Point(Rocket.Mass.Balance);
                // The ring pushed on it as it let go.
                Station.Knock(place, (s.Velocity - Station.VelocityAt(place)) * Rocket.Mass.Mass);
            }
            else if (Station == null && Rocket.State.Phase == FlightPhase.Flying && Ascent.InOrbit(Rocket))
            {
                Sits = _payload.First.Inverse;
                Station = Station.From(Rocket, _payload.First, _payload.Parts(Sits));
            }
            else return;
            Dock = null;
            Joined = true;
            _carrier = Pieces.Count;
        }

        /// <summary>One step for the station, and for what's part of it.</summary>
        private void SeeToStation()
        {
            if (Dock != null) Dock.Advance(Flight.StepLength);
            else Station?.StepAlone(Flight.StepLength);
            if (Joined)
            {
                Dock.Hold(Rocket, Station!, Sits);
                if ((Of(_carrier).State.Position - Station!.Position).Length > Station.Reach + OpensFrom) Station.Open();
            }
            if (Meeting == null || Meeting.Now != StationPilot.Leg.Done && !Attached && Rocket.State.Phase == FlightPhase.Flying) return;
            Meeting = null;
            if (Flown == 0) Hands = NewHands();
        }

        private ClimbPilot? _climb;
        private double _reserve;
        /// <summary>The autopilot is taking the rocket up, stages and all.</summary>
        public bool Autopilot => _climb != null;

        /// <summary>Hands the rocket to the autopilot until it's in orbit.</summary>
        /// <param name="reserve">Share of its propellant that a stage keeps for landing.</param>
        public void FlyUp(double reserve)
        {
            if (Home != null) return;
            Meeting = null;
            _climb = new ClimbPilot(OrbitAltitude, _reserve = reserve);
        }

        public void TakeOver()
        {
            if (_climb == null) return;
            _climb = null;
            if (Flown == 0) Hands = NewHands();
        }

        /// <summary>The rocket is down to a ship with wings, so it can come back.</summary>
        public bool CanComeHome => Rocket.HasWings && Rocket.State.Phase == FlightPhase.Flying && !Rocket.Parting;
        /// <summary>Brings the ship home by itself. Null while the player flies it, or before that.</summary>
        public HomePilot? Home { get; private set; }

        /// <summary>What brings the ship down now, by itself or with the player's help. Null before it turns its belly to the wind.</summary>
        public HomePilot? ComesDown => Home ?? (Flown == 0 && Rocket.State.Phase == FlightPhase.Flying ? (Hands as BuiltHandPilot)?.Home : null);

        /// <summary>Hands the ship to the autopilot to bring it home, or takes it back.</summary>
        public void ComeHome(bool on)
        {
            if (on == (Home != null) || on && !CanComeHome) return;
            _climb = null;
            Home = on ? new HomePilot(HomeSpot()) : null;
            if (Flown == 0) Hands = NewHands();
        }

        /// <summary>Turns the ship's belly to the wind, or back.</summary>
        public void TurnBelly()
        {
            if (!CanComeHome || Home != null) return;
            FlightState state = Rocket.State;
            state.BellyFirst = !state.BellyFirst;
            // Upright, spread wings would catch as much air as its engines push.
            state.WingsIn = !state.BellyFirst;
            state.SideTarget = Vec3d.Zero;
            HomeSpot();
            Hands = NewHands();
        }

        public void Step()
        {
            Join();
            StepOne(0);
            SeeToStation();
            Cargo?.Step(Home == null);
            Airlock?.Step(Flight.StepLength);
            foreach (JetPack pack in Packs)
                if (Outside?.Pack != pack) pack.Refill(Flight.StepLength);
            if (!Away && Outside?.Pack != SuitJets) SuitJets.Refill(Flight.StepLength);
            Outside?.Step(Rocket, Flight.StepLength);
            // Pieces it let go of just now are still where they were before this step, so they need it too.
            Planned();
            for (int craft = 1; craft <= Pieces.Count; craft++)
            {
                StepOne(craft);
                Of(craft).FeelExhaust(Rocket);
            }
            MakeRoom();
            Tower.Step(ShipsTurn ? Rocket : _forTower > 0 ? Of(_forTower) : null);
            Time += Flight.StepLength;
        }

        private void StepOne(int craft)
        {
            BuiltFlight flight = Of(craft);
            if (craft == _forTower && craft > 0) flight.State.SideTarget = CelestialBody.East(flight.State.Position);
            if (craft == 0 && (Joined || Attached))
            {
                flight.Step();
                return;
            }
            if (craft == 0 && AtArm)
            {
                flight.Step(_waits);
                return;
            }
            if (craft == 0 && Meeting != null)
            {
                flight.Step(Meeting);
                return;
            }
            if (craft == 0 && Home != null)
            {
                flight.Step(Home);
                return;
            }
            if (craft == 0 && _climb != null)
            {
                flight.Step(_climb);
                if (_climb.Done) TakeOver();
                return;
            }
            if (craft == Flown)
            {
                flight.Step(Hands);
                return;
            }
            // Made when it takes over, so it starts by looking at where things are. A stage on its way out of the booster lights first.
            if (_pilots[craft] == null && flight.Guided && !flight.Parting)
            {
                if (craft == 0)
                {
                    // Left falling belly first, it goes on home.
                    if (flight.State.BellyFirst || flight.State.WingsIn && flight.Altitude < flight.Body.Air.Top) ComeHome(true);
                    if (Home != null)
                    {
                        flight.Step(Home);
                        return;
                    }
                    _pilots[craft] = new ClimbPilot(OrbitAltitude, _reserve);
                }
                else if (SpotOf(craft) is GroundSite spot)
                {
                    var home = new BoosterPilot(spot);
                    // Its open panels make the air turn it engines first, which is the way it has to go.
                    _pilots[craft] = flight.ForTower ? home : (IPilot)new Careful(home);
                }
                else if (craft == _carrier) _pilots[craft] = new LeavePilot(Station!);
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
                else _spots.Add(lands ? NextLandingPad() : (GroundSite?)null);
                _pilots.Add(null);
            }
        }

        private GroundSite NextLandingPad() => new GroundSite(_landing.Latitude + GroundSite.LandingPadsApart * _landings++ / Rocket.Body.Radius, _landing.Longitude);

        /// <summary>Picks where the ship comes down, once. With pins and no legs the tower catches it, and anything else goes to a landing pad.</summary>
        private GroundSite HomeSpot()
        {
            if (_homeSpot is GroundSite picked) return picked;
            Rocket.ForTower = Rocket.CanBeCaught;
            GroundSite spot = Rocket.ForTower ? LaunchPad.Raised.Site : NextLandingPad();
            _homeSpot = spot;
            return spot;
        }

        /// <summary>The ship is low enough for the tower to look out for, and no booster is on its way there.</summary>
        private bool ShipsTurn => Rocket.ForTower && (ReferenceEquals(Tower.Holds, Rocket) || Rocket.Altitude < MakesRoomBelow && Tower.Holds == null && !BoosterComes);
        private bool BoosterComes => _forTower > 0 && Of(_forTower).State.Phase == FlightPhase.Flying;

        /// <summary>A booster that the tower caught is taken to a landing pad before the ship gets there.</summary>
        private void MakeRoom()
        {
            if (!Rocket.ForTower || Rocket.State.Phase != FlightPhase.Flying || !(Tower.Holds is BuiltFlight booster) || ReferenceEquals(booster, Rocket)) return;
            if (Rocket.Altitude > (Flown == _forTower ? MakesRoomAnyway : MakesRoomBelow)) return;
            Tower.Release();
            booster.MoveTo(NextLandingPad());
        }

        private HandControls NewHands() => Flown > 0 && SpotOf(Flown) is GroundSite spot
            ? new BoosterHandPilot(spot) { LandingAssist = LandingAssist }
            : (HandControls)new BuiltHandPilot { Assist = RocketAssist, Dock = Flown == 0 ? Dock : null, Home = Flown == 0 && _homeSpot is GroundSite home ? new HomePilot(home) : null };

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
