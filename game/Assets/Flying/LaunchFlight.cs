using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using SpaceRace.Menus;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SpaceRace.Flying
{
    /// <summary>A whole launch: the satellite goes to orbit and the booster comes back to the pad. The player flies one and can swap. On a contract, every rocket is paid for.</summary>
    public sealed class LaunchFlight : HandFlight
    {
        public const string Scene = "Launch";

        /// <summary>Seconds the camera takes to look at the middle of what's left when part of the rocket goes.</summary>
        private const double FocusLag = 0.5;
        private const double PracticeOrbit = 100_000;
        /// <summary>Going faster stops this long before the next burn, in seconds.</summary>
        private const double SlowBeforeBurn = 10;

        /// <summary>Seconds a question about leaving a flight stays up.</summary>
        private const double AskFor = 4;

        /// <summary>The stock launcher to practice with.</summary>
        public static string Design = RocketPlan.Stock;
        /// <summary>The player has just taken their seat in the capsule, so the flight starts there.</summary>
        public static bool Aboard;

        private Contract? _contract;
        private Rocket _rocket = null!;
        private RocketModel _upper = null!, _booster = null!;
        private RocketModel? _trunk;
        protected override int MostRockets => 3;
        /// <summary>Only for a rocket with a crew.</summary>
        public Cockpit? Cockpit { get; private set; }
        private LaunchPanel _panel = null!;
        private MissionClock _clock = null!;
        private bool _fast;
        private Timeline _timeline = null!;
        private IReadOnlyList<Milestone> _plan = Array.Empty<Milestone>();
        private Task<IReadOnlyList<Milestone>>? _planning;
        private readonly CancellationTokenSource _stopPlanning = new CancellationTokenSource();

        protected override string Title => _contract?.Name ?? "Practice launch";
        private Act _askedAbout;
        private double _askedUntil;

        public Mission? Mission { get; private set; }
        protected override HandControls Pilot => Mission!.Hands;
        /// <summary>The player works the station's robot arm from its big window.</summary>
        private ArmControls? _arm;
        /// <summary>The arm, for someone outside who's near enough to get on it, or on it.</summary>
        private ArmRide? Riding => Outside && Cockpit!.Afloat! is { Rooms: StationRooms { Ride: ArmRide ride } } me && ride.InReach(me) ? ride : null;
        private bool ArmWorks => _arm is { Waits: true } || Riding is { Waits: true };
        protected override double Pace => !_fast ? 1 : ArmWorks ? ArmControls.Pace : Waiting ? WaitingPace : FastPace;
        /// <summary>How much faster it goes with nothing to do but wait in orbit for the moment to come home, and when it slows down again, in seconds before the burn.</summary>
        private const double WaitingPace = 50, SlowBeforeHome = 95;
        private bool Waiting => Mission!.Booster?.State.Phase != FlightPhase.Flying && (Mission.Meeting is { Quiet: true } || WaitsForHome);
        private bool WaitsForHome => Mission!.Home is { Now: WayHome.Step.Wait, BurnsAt: double at } && Mission.Upper.State.Time < at - SlowBeforeHome;

        private void Start()
        {
            _contract = CareerGame.Flying;
            _rocket = _contract == null ? CareerGame.Parts.Build(Design) : CareerGame.Build(CareerGame.Career!.Plan, _contract);
            _upper = new RocketModel(_rocket, Paints);
            _booster = new RocketModel(_rocket.Alone(0), Paints);
            if (_rocket.Crewed)
            {
                _trunk = new RocketModel(_rocket.Alone(_rocket.PayloadStage), Paints);
                Cockpit = new Cockpit(_upper, _upper.Capsule!, Paints) { Inside = Aboard };
                Countdown = new Countdown(Math.Max(CrewTower.Small().CountFrom, SteeringCheck.Starts));
            }
            Aboard = false;
            _panel = new LaunchPanel(GroundSite.LandingPad, _contract);
            double orbit = _contract?.Orbit ?? PracticeOrbit;
            LoadingScreen.WaitFor(() => _planning == null);
            _planning = Task.Run(() => Timeline.PlanFor(_rocket, orbit, _stopPlanning.Token));
            Begin(Math.Max(45, _upper.Height * 1.75));
        }

        private void OnDestroy()
        {
            _stopPlanning.Cancel();
            Cockpit?.Dispose();
        }

        protected override FlightView NewView()
        {
            _panel.Restart();
            LeaveArm();
            Cockpit?.SitDown(slowly: false);
            _saidUntil = 0;
            _timeline = new Timeline(_plan);
            bool goingUp = Mission == null ? Settings.Assist.On : Mission.AscentAssist, landing = Mission == null ? Settings.Assist.On : Mission.LandingAssist;
            string? problem = null;
            Station? station = _rocket.Jets == null ? null : SavedStation.ForLaunch(GroundSite.Homebase, out problem);
            Mission = new Mission(_rocket, CelestialBody.Earth, GroundSite.Homebase, GroundSite.LandingPad, _contract?.Orbit ?? PracticeOrbit, goingUp, landing, station);
            if (problem != null) Say(problem);
            Cockpit?.Screens.Follow(Mission.Upper);
            return new MissionView(_clock = new MissionClock(Mission), _upper, _booster, _trunk, Scenery);
        }

        /// <summary>On a contract that's another rocket to pay for, unless this one is still on the pad.</summary>
        public override void StartOver()
        {
            if (_contract != null && !OnThePad)
            {
                if (!Sure(Act.TryAgain)) return;
                if (Paid)
                {
                    GoHome();
                    return;
                }
            }
            StartAgain();
        }

        protected override void StartAgain()
        {
            if (_contract != null && !OnThePad) CareerGame.Launch(_contract, CareerGame.Career!.Plan);
            _askedUntil = 0;
            base.StartAgain();
        }

        private bool OnThePad => Mission!.Upper.State.Phase == FlightPhase.Grounded && !Mission.Upper.State.EngineOn;
        private static bool Paid => CareerGame.Career!.Last!.Paid > 0;

        protected override void GoElsewhere(Keyboard keys)
        {
            if (_contract == null) base.GoElsewhere(keys);
            else if (keys.Pressed(Act.Leave) && (OnThePad || Sure(Act.Leave))) GoHome();
        }

        protected override string Home => _contract == null ? base.Home : CareerGame.BaseScene;

        protected override void PackUp()
        {
            if (_contract == null) return;
            if (OnThePad) CareerGame.CallOff();
            else CareerGame.Leave();
        }

        protected override double? SecondsIn => Mission!.Time - Timeline.Start(Mission.Upper);
        protected override bool CanStartAgain => _contract == null || OnThePad || !Paid;
        protected override string StartAgainNote => _contract == null || OnThePad ? "" : $"New rocket, {Instruments.Dollars(CareerGame.Career!.Last!.Cost)}";
        protected override string LeaveNote => _contract == null || Mission!.Over ? "" : OnThePad ? "Full refund" : "Loses this rocket";

        /// <summary>Asks before giving up something that's still flying. The same key again means yes.</summary>
        private bool Sure(Act act)
        {
            if (Mission!.Over || _askedAbout == act && Time.timeAsDouble < _askedUntil) return true;
            _askedAbout = act;
            _askedUntil = Time.timeAsDouble + AskFor;
            WriteTextNow();
            return false;
        }

        private string Question => Time.timeAsDouble >= _askedUntil ? "" : _askedAbout == Act.TryAgain && !Paid
            ? $"Press {Controls.Name(_askedAbout)} again to give this rocket up and buy another for {Instruments.Dollars(CareerGame.Career!.Last!.Cost)}."
            : $"Press {Controls.Name(_askedAbout)} again to go back to base. Whatever is still flying is lost.";

        protected override void Measure(string path) => gameObject.AddComponent<LaunchMeasure>().Begin(this, path);

        /// <summary>The crew only sees the capsule's own flight from their seats.</summary>
        private bool Seated => Cockpit != null && Cockpit.Inside && Mission!.Flown == MissionHalf.Upper;

        protected override void Look(Mouse mouse)
        {
            if (Seated) Cockpit!.Look(MouseLook.Read(mouse));
            else base.Look(mouse);
        }

        /// <summary>Out of the seat, so the keys that fly the capsule move them instead.</summary>
        private bool Floating => Seated && Cockpit!.Afloat != null;
        /// <summary>Outside, on jets of their own or by hand, or in a jet pack already.</summary>
        private bool Outside => Floating && (Cockpit!.Flies || Cockpit.Out);
        private bool InStation => Floating && Cockpit!.Afloat!.Rooms is StationRooms { InStation: true };
        /// <summary>The station's airlock that they're in, or null.</summary>
        private StationAirlock? InAirlock => Floating ? (Cockpit!.Afloat!.Rooms as StationRooms)?.Airlock : null;
        /// <summary>There's air where they are, so a suit can come off.</summary>
        private bool HasAir => InAirlock?.Breathes ?? Mission!.Nose!.Breathes;
        private bool CanChange => Cockpit!.Afloat! is { AtLockers: true } me && (!me.Suited || HasAir);

        /// <summary>What there is to do for someone out of their seat, where they are.</summary>
        private (Act, string)[] HereKey => Cockpit!.Afloat! is var me && (me.Gliding || me.Out) ? Nothing : me.PackNear >= 0 ? me.Pack >= 0 ? HangKey : GetInKey : CanChange ? me.Suited ? UnsuitKey : SuitKey : me.Rooms.ControlsNear(me.At) != null ? ArmKey
            : InAirlock is StationAirlock room ? room.Empties ? AirInKey : AirOutKey : Cockpit.AtSeat && !me.Suited ? SitKey : Nothing;
        protected override bool AtTheStick => !Floating;

        private static readonly (Act act, string does)[] Nothing = { }, ArmKey = { (Act.Engines, "Robot arm") }, LeaveKey = { (Act.Swap, "Let go") }, FloatKeys = { (Act.Up, "Up"), (Act.Down, "Down") }, SitKey = { (Act.Engines, "Sit down") }, SuitKey = { (Act.Engines, "Spacewalk suit") }, UnsuitKey = { (Act.Engines, "Launch suit") },
            AirOutKey = { (Act.Engines, "Let the air out") }, AirInKey = { (Act.Engines, "Let the air in") }, GetInKey = { (Act.Engines, "Jet pack") }, HangKey = { (Act.Engines, "Hang it back") },
            OpenHatchKey = { (Act.Cargo, "Open the hatch") }, ShutHatchKey = { (Act.Cargo, "Shut the hatch") }, OpenKey = { (Act.Cargo, "Open the nose") }, ShutKey = { (Act.Cargo, "Shut the nose") }, PackKey = { (Act.Assist, "Assist") }, ViewKey = { (Act.View, "Inside or outside") };
        /// <summary>Seconds that a reason for not doing something stays up.</summary>
        private const float SayFor = 5;
        private string _said = "";
        private float _saidUntil;

        private void Say(string what)
        {
            _said = what;
            _saidUntil = Time.unscaledTime + SayFor;
            WriteTextNow();
        }

        /// <summary>Gets the player out of their seat and back, moves them in between, and opens the nose for them.</summary>
        private void FloatAround(Keyboard keys)
        {
            if (Cockpit == null || !(Mission!.Nose is NoseHatch nose)) return;
            CapsuleModel capsule = _upper.Capsule!;
            // Someone has to sit down before the engines or the air push on the capsule.
            if (!Mission.Coasts)
            {
                LeaveArm();
                Cockpit.SitDown(slowly: false);
            }
            else if (_arm != null) { }
            else if (Seated && keys.Pressed(Act.Engines) && !(Mission.Moves && !Floating))
            {
                _saidUntil = 0;
                if (Cockpit.Afloat == null) Cockpit.GetUp((_, root) => Mission.Dock is Dock dock ? new StationRooms(capsule, root, nose, Scenery, dock) : new CapsuleRooms(capsule, root, nose), Mission);
                else if (Cockpit.Afloat.Gliding || Cockpit.Out) { }
                else if (Cockpit.Afloat.PackNear >= 0) Cockpit.Afloat.UsePack(((StationRooms)Cockpit.Afloat.Rooms).Packs);
                else if (InAirlock is StationAirlock room && !CanChange)
                {
                    if (Cockpit.Afloat.Suited) room.Empties = !room.Empties;
                    else Say("Put on the spacewalk suit first.");
                }
                else if (Cockpit.Flies) { }
                else if (Cockpit.Afloat.Rooms.ControlsNear(Cockpit.Afloat.At) is Rooms.Console console) TakeArm(console);
                else if (Cockpit.Afloat.Suited && !HasAir) Say("Shut the nose and wait for the air first.");
                else if (Cockpit.Afloat.AtLockers) Overlay.Blink(() => Cockpit.ChangeSuit(new[] { capsule.Skin }));
                else if (Cockpit.AtSeat && Cockpit.Afloat.Suited) Say("Change suits first.");
                else if (Cockpit.AtSeat) Cockpit.SitDown(slowly: true);
            }
            if (Floating && !Outside && !InStation && keys.Pressed(Act.Cargo))
            {
                _saidUntil = 0;
                if (nose.Opens) nose.Opens = false;
                else if (!Cockpit.Afloat!.Suited && !Docked) Say("Put on the spacewalk suit first.");
                else if (Mission.CanOpenNose) nose.Opens = true;
            }
            capsule.OpenNose((float)nose.Cap, (float)nose.Hatch);
            if (!Floating && Mission.Outside != null) Mission.Outside.Wanted = Vec3d.Zero;
            if (Floating) Cockpit.Afloat!.Move(_clock.Part, nose.IsOpen && nose.Opens, new Vector3((float)keys.Between(Act.Left, Act.Right), (float)keys.Between(Act.Down, Act.Up), (float)keys.Between(Act.Back, Act.Forward)), Time.deltaTime);
        }

        private void TakeArm(Rooms.Console console)
        {
            var rooms = (StationRooms)Cockpit!.Afloat!.Rooms;
            Cockpit.Afloat.TakeControls(console);
            // The capsule comes in by itself, so there's nothing to catch.
            rooms.Works = _arm = new ArmControls(Mission!.Station!, rooms.Arm!, () => null);
        }

        private void LeaveArm()
        {
            if (_arm == null) return;
            _arm.Arm.Move(Vec3d.Zero);
            _arm = null;
            if (!(Cockpit?.Afloat is { Rooms: StationRooms rooms } me)) return;
            rooms.Works = null;
            me.TakeControls(null);
        }

        /// <summary>The keys go to the robot arm.</summary>
        private void WorkArm(Keyboard keys)
        {
            if (keys.Pressed(Act.Swap))
            {
                LeaveArm();
                return;
            }
            if (Cockpit!.Afloat!.Gliding) return;
            var rooms = (StationRooms)Cockpit.Afloat.Rooms;
            _arm!.Press(keys, View.Chase.Attitude, rooms.AlongStation(Cockpit.Afloat.Console!.Up));
            if (_arm.CameToRest()) SavedStation.Save(Mission!.Station!);
        }

        private static string Air(bool goes, AirRoom air) => $"{(goes ? "Letting the air out" : "Letting the air in")}: {air.Pressure / 1000:F0} kPa";

        /// <summary>For someone out of their seat.</summary>
        private void WriteFloating()
        {
            Afloat me = Cockpit!.Afloat!;
            NoseHatch nose = Mission!.Nose!;
            if (_arm != null)
            {
                Overlay.Keys(_arm.Keys.Concat(Controls.Caps(new (string, string)[] { }, LeaveKey)).ToArray());
                Overlay.Message(_arm.Message);
                return;
            }
            if (Outside)
            {
                Overlay.Left.Hide();
                if (Riding is ArmRide ride && (me.Ride != null || ride.Waits))
                {
                    Overlay.Walker.Hide();
                    Overlay.Docking.Hide();
                    Overlay.Right.Hide();
                    Overlay.Ride.Show(ride.Speed, ride.Away, "ROBOT ARM", ride.Waits ? "AUTO" : "");
                    Overlay.Keys(ride.Keys(me).Concat(Controls.Caps(new (string, string)[] { }, ViewKey)).ToArray());
                    Overlay.Message(ride.Message);
                    return;
                }
                Overlay.Ride.Hide();
                Overlay.Walker.Show(me.Walker, me.Velocity.magnitude, me.Walker?.Pack ?? Mission.SuitJets, me.Pack >= 0 ? "JET PACK" : "SUIT JETS", me.ToDoor);
                Overlay.Keys(Controls.Caps(new[] { (Controls.Lean, "Move") }, FloatKeys, HereKey, me.Flies ? PackKey : Nothing, ViewKey).Concat(Riding?.Keys(me) ?? new (string, string)[] { }).ToArray());
            }
            else
            {
                Overlay.Keys(Controls.Caps(new[] { (Controls.Lean, "Move") }, FloatKeys, HereKey, InStation ? Nothing : nose.Opens ? Docked ? ShutHatchKey : ShutKey : !Mission.CanOpenNose ? Nothing : Docked ? OpenHatchKey : me.Suited ? OpenKey : Nothing, ViewKey));
            }
            string air = nose.Hatch > 0 || nose.Air.Pressure > AirRoom.Full - 1 || nose.Opens && nose.Air.Pressure < 500 ? "" : Air(nose.Opens, nose.Air);
            if (InAirlock is { Flows: not 0 } room) air = Air(room.Flows < 0, room.Air);
            Overlay.Message(Riding is { Message: not "" } arm ? arm.Message : Time.unscaledTime < _saidUntil ? _said : air);
        }

        /// <summary>Which eyes to see through. After this the camera follows whatever it's on.</summary>
        private void Sit(Keyboard keys)
        {
            if (Cockpit == null) return;
            // After a blast there's nothing left to sit in.
            if (Mission!.Flown == MissionHalf.Booster || Flight.State.Exploded) Cockpit.Inside = false;
            else if (Cockpit.Flies || Cockpit.Out)
            {
                Cockpit.Inside = true;
                if (keys.Pressed(Act.View)) Cockpit.FromBehind = !Cockpit.FromBehind;
            }
            else if (keys.Pressed(Act.View) && _arm == null) Cockpit.Inside = !Cockpit.Inside;
            Overlay.Busy = Cockpit.Inside && !Cockpit.Out;
            Readings felt = Mission.Upper.Read();
            Cockpit.Follow(View.Chase, Vec3d.Dot(felt.ThrustAcceleration + felt.AirAcceleration, Mission.Upper.Nose), Mission.Autopilot || Mission.CapsuleAlone || Floating ? Vector2.zero : new Vector2((float)Pilot.Right, (float)Pilot.Forward), Time.deltaTime);
            FlightState s = Mission.Upper.State;
            double full = Mission.Upper.Rocket.Stages[s.Stage].Propellant;
            Cockpit.Tell(new Aboard
            {
                Home = Mission.Home, Stowed = !Mission.Exposed, Alone = Mission.Autopilot || Mission.CapsuleAlone, Countdown = Countdown.Running ? Countdown.Left : (double?)null,
                Clock = SecondsIn ?? (Countdown.Running ? -Countdown.Left : (double?)null), Propellant = full > 0 ? s.Propellant[s.Stage] / full : -1,
            }, () => LaunchPanel.Today(Mission, _timeline, Countdown.Left));
        }

        protected override void Press(Keyboard keys)
        {
            Mission mission = Mission!;
            if (_arm != null)
            {
                WorkArm(keys);
                _fast = keys.Held(Act.Faster) && _arm is { Waits: true };
                FloatAround(keys);
                Sit(keys);
                return;
            }
            if (Riding is ArmRide ride)
            {
                ride.Press(keys, Cockpit!.Afloat!, View.Chase.Attitude, mission.Station!.Attitude);
                if (ride.CameToRest()) SavedStation.Save(mission.Station);
                // Someone on their own jets has an orbit of their own, and would be gone by then.
                _fast = keys.Held(Act.Faster) && ride.Waits && !Cockpit.Flies;
                if (keys.Pressed(Act.Assist) && mission.Outside != null) mission.Outside.Assist = !mission.Outside.Assist;
                FloatAround(keys);
                Sit(keys);
                return;
            }
            if (keys.Pressed(Act.Swap)) Swap();
            bool capsule = mission.Flown == MissionHalf.Upper && mission.CanComeHome;
            if (keys.Pressed(Act.Autopilot))
            {
                if (capsule && Docked && Floating) Say("Sit down first.");
                else if (capsule && mission.Exposed) Say(Docked ? "Shut the hatch first." : "Shut the nose first.");
                else if (capsule && mission.Meeting != null) mission.Meet(false);
                else if (capsule && LaunchPanel.GoesToStation(mission)) mission.Meet(true);
                else if (capsule) mission.ComeHome(mission.Home == null);
                else mission.Autopilot = !mission.Autopilot;
            }
            if (capsule && keys.Pressed(Act.Fins)) mission.TurnShield();
            if (capsule && keys.Pressed(Act.Legs) && mission.Home == null && !mission.Exposed) mission.Upper.OpenParachutes();
            // From the seat there's no camera to steer by, so forward is the way it's going.
            if (Seated && Flight.State.BellyFirst) Face(Flight.SurfaceVelocity);
            if (Seated) PressPanel(keys);
            if (OnThePad) Count(keys);
            else Countdown.Stop();
            if (keys.Pressed(Act.Assist))
            {
                if (mission.Outside != null) mission.Outside.Assist = !mission.Outside.Assist;
                else if (!Outside) mission.Assist = !mission.Assist;
            }
            if (keys.Pressed(Act.LetGo) && mission.Flown == MissionHalf.Upper && !Floating)
            {
                if (!Docked) { if (!mission.Beside) mission.Separate(); }
                else if (!mission.Undock()) Say("Shut the hatch first.");
            }
            if (keys.Pressed(Act.Engines) && mission.Moves && !Floating) mission.Dock!.NextPort();
            FloatAround(keys);
            if (mission.Flown == MissionHalf.Booster && !mission.Assist && !mission.Autopilot) BoosterFlight.PressBoosterKeys(keys, mission.Current);
            _fast = keys.Held(Act.Faster) && !keys.Held(Act.Up) && NothingToDo(mission);

            Sit(keys);
            ChaseCamera chase = View.Chase;
            Bolt(mission.Flown == MissionHalf.Upper && mission.Beside, CapsuleVisitor.SeatUp, SeenFromAway);
            if (mission.Hands is CapsuleHandPilot by) by.Upward = Seated ? CapsuleVisitor.SeatUp : new Vec3d(Math.Sin(chase.Yaw), 0, Math.Cos(chase.Yaw));
            // Null once the player has left, which can be earlier in this same frame.
            if (CareerGame.Flying != null) CareerGame.Settle(mission);
            var (higher, back) = Chutes(mission);
            chase.Focus += (View.Rocket.Middle(Flight) + higher - chase.Focus) * (1 - Math.Exp(-Time.deltaTime / (back > 0 ? ChuteLag : FocusLag)));
            if (back > chase.Distance || back > 0 && mission.CapsuleHome) chase.Distance += (back - chase.Distance) * (1 - Math.Exp(-Time.deltaTime / ChuteLag));
        }

        private bool Docked => Mission!.Dock is { IsDocked: true };

        /// <summary>How far away the camera is next to the station, in meters.</summary>
        private const double SeenFromAway = 26;

        /// <summary>The pilot's hand goes to the panel for what the player just did.</summary>
        private void PressPanel(Keyboard keys)
        {
            if (keys.Pressed(Act.LetGo)) Cockpit!.Press(PanelButton.Stage);
            else if (keys.Pressed(Act.Legs) && Mission!.CanComeHome && Mission.Home == null) Cockpit!.Press(Mission.Upper.State.Time > Mission.Upper.State.DroguesOutAt ? PanelButton.MainChutes : PanelButton.SmallChutes);
            else if (keys.Pressed(Act.Autopilot) || OnThePad && (keys.Pressed(Act.Up) || keys.Pressed(Act.Down))) Cockpit!.Press(PanelButton.Screen);
        }

        /// <summary>Seconds the camera takes to back off for the parachutes, and for how long. After that the player can go closer again.</summary>
        private const double ChuteLag = 0.7, BacksOffFor = 6;

        /// <summary>How much higher to look so the parachutes fit in, and how far away to go for them. 0 to leave that alone.</summary>
        private static (double higher, double back) Chutes(Mission mission)
        {
            FlightState s = mission.Upper.State;
            if (mission.Flown != MissionHalf.Upper || !mission.Upper.UnderParachutes) return (0, 0);
            // Once it's in the water the camera comes closer again.
            if (s.Phase != FlightPhase.Flying) return (0, s.Time - s.AfloatSince is > 0 and < BacksOffFor ? 60 : 0);
            bool mains = s.Time > s.MainsOutAt;
            double since = s.Time - (mains ? s.MainsOutAt : s.DroguesOutAt);
            return (mains ? 20 : 7, since > BacksOffFor ? 0 : mains ? 115 : 46);
        }

        /// <summary>Space or the autopilot starts the countdown. Ctrl stops it.</summary>
        private void Count(Keyboard keys)
        {
            if (keys.Pressed(Act.Down)) Mission!.Autopilot = false;
            if (keys.Pressed(Act.Down) || keys.Pressed(Act.Autopilot) && !Mission!.Autopilot) Countdown.Stop();
            else if (keys.Pressed(Act.Up) || keys.Pressed(Act.Autopilot)) Countdown.Start();
        }

        protected override void Launch()
        {
            if (Mission!.Autopilot) return;
            Flight.State.Throttle = Flight.Engine!.MinThrottle;
            Flight.Ignite();
        }

        /// <summary>On the pad only the countdown lights the engine.</summary>
        protected override double Climb(Keyboard keys) => OnThePad ? 0 : base.Climb(keys);

        private void Swap()
        {
            Mission mission = Mission!;
            if (!mission.SwitchTo(mission.Flown == MissionHalf.Upper ? MissionHalf.Booster : MissionHalf.Upper)) return;
            _panel.Restart();
            WriteTextNow();
            View.Chase.Focus = View.Rocket.Middle(Flight);
            Bolt(false, default, 0);
            Face(mission.Flown == MissionHalf.Upper ? Ascent.Ahead(Flight.State) : Touchdown.Predict(Flight).MissTo(GroundSite.LandingPad, Flight));
        }

        private static bool NothingToDo(Mission mission)
        {
            if (mission.Booster == null || mission.Outside != null || mission.Away || mission.Upper.State.EngineOn || mission.Upper.Parting || mission.Booster.State.EngineOn) return false;
            bool boosterWaits = mission.Booster.State.Phase != FlightPhase.Flying || mission.Booster.Altitude > BoosterPanel.LongFallAbove;
            // On the way down there's something to steer from the last few km on.
            if (mission.CanComeHome && !Ascent.InOrbit(mission.Upper)) return boosterWaits && (mission.Home != null || mission.Upper.Altitude > BoosterPanel.LongFallAbove || mission.Upper.State.Time > mission.Upper.State.MainsOutAt);
            bool upperWaits = mission.Upper.State.Phase == FlightPhase.Crashed || Ascent.InOrbit(mission.Upper)
                || Ascent.SecondsToRounding(mission.Upper) > SlowBeforeBurn;
            return boosterWaits && upperWaits;
        }

        protected override void DrawMarks()
        {
            // The screens by the station's window show where the arm is going.
            if (_arm == null) _panel.DrawMarks(View, Mission!, _clock.Station);
        }

        protected override void DrawInstruments()
        {
            if (_planning != null && _planning.IsCompleted)
            {
                _plan = _planning.GetAwaiter().GetResult();
                _planning = null;
                _timeline = new Timeline(_plan);
            }
            _timeline.Watch(Mission!.Upper, Mission.Booster);
            _panel.Write(Mission, _timeline, Countdown.Left, Countdown.Running, Overlay, !_fast ? "" : ArmWorks ? FormattableString.Invariant($"{ArmControls.Pace:F0}x") : Waiting ? "50x" : FastText, NothingToDo(Mission), Question != "" ? Question : Time.unscaledTime < _saidUntil ? _said : "", Seated && Mission.Coasts && Mission.Home == null);
            if (!Outside)
            {
                Overlay.Walker.Hide();
                Overlay.Ride.Hide();
            }
            Overlay.Dials = _arm == null;
            if (Floating) WriteFloating();
        }
    }
}
