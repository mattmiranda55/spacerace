using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using SpaceRace.Flying;
using SpaceRace.Menus;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace SpaceRace.Building
{
    /// <summary>A rocket straight from the VAB, flown by hand from the pad.</summary>
    public sealed class VabFlight : HandFlight
    {
        public const string Scene = "VabFlight";
        /// <summary>Seconds the camera takes to look at the middle of what's left when part of the rocket goes.</summary>
        private const double FocusLag = 0.5;
        /// <summary>Which way the camera looks at first on the raised pad, so its tower isn't behind the rocket.</summary>
        private const double PastTheTower = -40 * Constants.Degree;

        private static BuiltRocket? _next;
        private static string _from = CareerGame.WorkshopScene;

        /// <param name="from">The scene to go back to afterward.</param>
        public static void Go(BuiltRocket rocket, string from)
        {
            _next = rocket;
            _from = from;
            LoadingScreen.Go(Scene);
        }

        /// <summary>The player has just taken their seat in the ship, so the flight starts there.</summary>
        public static bool Aboard;

        /// <summary>Seconds that a reason for not doing something stays up.</summary>
        private const float SayFor = 5;

        private static readonly (Act act, string does)[] StageKey = { (Act.LetGo, "Next stage") },
            EngineKey = { (Act.Engines, "Fewer engines") }, LegKey = { (Act.Legs, "Legs") }, FinKey = { (Act.Fins, "Fins") }, SwapKey = { (Act.Swap, "Swap") }, Nothing = { },
            HomeKeys = { (Act.Autopilot, "Fly home"), (Act.Fins, "Belly first") }, TakeOver = { (Act.Autopilot, "Take over") }, UpKey = { (Act.Autopilot, "Autopilot") },
            FasterKey = { (Act.Faster, "Faster") }, ViewKey = { (Act.View, "Inside or outside") },
            ThrottleKeys = { (Act.Up, "Throttle up"), (Act.Down, "Throttle down") }, FloatKeys = { (Act.Up, "Up"), (Act.Down, "Down") }, GetUpKey = { (Act.Engines, "Get up") }, SitKey = { (Act.Engines, "Sit down") },
            SuitKey = { (Act.Engines, "Spacewalk suit") }, UnsuitKey = { (Act.Engines, "Launch suit") }, PackKey = { (Act.Assist, "Assist") }, AirOutKey = { (Act.Engines, "Let the air out") }, AirInKey = { (Act.Engines, "Let the air in") }, GetInKey = { (Act.Engines, "Jet pack") }, HangKey = { (Act.Engines, "Hang it back") },
            OpenKey = { (Act.Cargo, "Cargo door") }, ShutKey = { (Act.Cargo, "Shut the door") }, TrayKey = { (Act.LetGo, "Next tray") }, LetGoKey = { (Act.LetGo, "Let go") },
            DockKey = { (Act.Autopilot, "Dock") }, PortKey = { (Act.Engines, "Next port") }, TurnKey = { (Act.Fins, "Turn") }, ArmKey = { (Act.Swap, "Robot arm") }, RocketKey = { (Act.Swap, "Rocket") };

        private BuiltRocket _rocket = null!;
        private FlyingModel[] _models = null!;
        private BoosterPanel _booster = null!;
        private BuiltClock _clock = null!;
        /// <summary>Only for a rocket with a crew section.</summary>
        public Cockpit? Cockpit { get; private set; }
        /// <summary>The part that the cabin is in.</summary>
        private int _cabinIn;
        private bool _fast;
        private string _said = "";
        private float _saidUntil;
        /// <summary>How the autopilot would fly this rocket from the pad, and whether it can. Null until that's worked out.</summary>
        private ClimbPlan? _plan;
        /// <summary>How high that goes, in meters.</summary>
        private double _plannedFor;
        private Task<ClimbPlan>? _planning, _checking;
        private readonly CancellationTokenSource _stopPlanning = new CancellationTokenSource();
        private CancellationTokenSource _stopChecking = new CancellationTokenSource();
        /// <summary>The player asked for the autopilot before that.</summary>
        private bool _wantsAutopilot;
        private Timeline _timeline = null!;
        private Flying.Marks _marks = null!;
        /// <summary>The player has the station's robot arm. Null while they're with the rocket or a piece of it.</summary>
        private ArmControls? _arm;
        /// <summary>Where the camera was before that.</summary>
        private (double yaw, double pitch, double distance) _wasAt;
        /// <summary>The station with the new parts is on file.</summary>
        private bool _saved;

        protected override string Title => _rocket.Name;

        public BuiltLaunch Built { get; private set; } = null!;
        protected override HandControls Pilot => Built.Hands;
        protected override int MostRockets => _models.Length;
        protected override double Pace => !_fast ? 1 : _arm != null ? ArmControls.Pace : Waiting ? WaitingPace : FastPace;
        /// <summary>How much faster it goes with nothing to do but wait in orbit for the moment to come home.</summary>
        private const double WaitingPace = 50;
        /// <summary>Seconds before the burn that it slows down again.</summary>
        private const double SlowBefore = 60;
        private bool Waiting => Built.Meeting is { Quiet: true } || Built.Home is { Now: HomePilot.Step.Wait, BurnsAt: double at } && Built.Rocket.State.Time < at - SlowBefore;
        protected override string Home => _from;

        private void Start()
        {
            _rocket = _next ?? throw new InvalidOperationException("There's no rocket to fly. Launch one from the VAB.");
            _booster = new BoosterPanel(GroundSite.LandingPad);
            _marks = new Flying.Marks();
            _models = BuiltModel.Of(_rocket, new PartShelf(Paints), Paints);
            if (((BuiltModel)_models[0]).Cabin is var (cabin, part))
            {
                _cabinIn = part;
                Cockpit = new Cockpit(_models[0], cabin, Paints) { Inside = Aboard };
            }
            Aboard = false;
            CrewTower walkway = CrewTower.Heavy();
            if (walkway.Reaches(_rocket)) Countdown = new Countdown(Math.Max(walkway.CountFrom, SteeringCheck.Starts));
            Begin(Math.Clamp(_rocket.Height * 2.2, 20, 190));
            if (Built.Pad == LaunchPad.Raised) View.Chase.Yaw = PastTheTower;
        }

        /// <summary>Works out how the autopilot gets to an orbit this high.</summary>
        private void Plan(double altitude)
        {
            if (altitude == _plannedFor) return;
            (_plannedFor, _plan) = (altitude, null);
            BuiltRocket rocket = _rocket;
            CancellationToken stop = _stopPlanning.Token;
            _planning = Task.Run(() => ClimbPlan.For(rocket, CelestialBody.Earth, GroundSite.LandingPad, stop, altitude), stop);
        }

        private void OnDestroy()
        {
            Cockpit?.Dispose();
            _stopPlanning.Cancel();
            _stopChecking.Cancel();
        }

        private void Say(string what)
        {
            _said = what;
            _saidUntil = Time.unscaledTime + SayFor;
            WriteTextNow();
        }

        /// <summary>The autopilot can take the rocket to orbit from here, as far as anyone knows.</summary>
        private bool CanFlyUp => Built.Flown == 0 && !Floating && !Built.Autopilot && !Built.CanComeHome && Built.Home == null && Built.Rocket.State.Phase != FlightPhase.Crashed
            && (OnThePad || Built.Rocket.State.Phase == FlightPhase.Flying && Built.Rocket.Guided && !Ascent.InOrbit(Built.Rocket));

        /// <summary>Hands the rocket to the autopilot, or takes it back.</summary>
        private void ToggleAutopilot()
        {
            if (Built.Autopilot || _wantsAutopilot)
            {
                _wantsAutopilot = false;
                Built.TakeOver();
                if (OnThePad) Countdown.Stop();
            }
            else if (!CanFlyUp) return;
            else if (OnThePad) _wantsAutopilot = true;
            else
            {
                // It takes over at once, and finds out on the way whether it gets there.
                double reserve = _plan?.Reserve ?? 0;
                Built.FlyUp(reserve);
                _stopChecking.Cancel();
                _stopChecking = new CancellationTokenSource();
                CancellationToken stop = _stopChecking.Token;
                var now = new BuiltFlight(_rocket, CelestialBody.Earth, Built.Rocket.State);
                double altitude = Built.OrbitAltitude;
                _checking = Task.Run(() => ClimbPlan.From(now, altitude, reserve, stop), stop);
            }
        }

        /// <summary>Says so when the autopilot can't get the rocket to orbit.</summary>
        private void HearFromAutopilot()
        {
            if (_planning is { IsCompleted: true })
            {
                _plan = _planning.GetAwaiter().GetResult();
                _planning = null;
            }
            if (_wantsAutopilot && _plan != null)
            {
                _wantsAutopilot = false;
                if (_plan.Problem != null) Say(Cant(_plan.Problem));
                else if (OnThePad)
                {
                    Built.FlyUp(_plan.Reserve);
                    Countdown.Start();
                }
            }
            if (!(_checking is { IsCompleted: true })) return;
            if (!_checking.IsCanceled && Built.Autopilot && _checking.GetAwaiter().GetResult().Problem is string problem) Say(Cant(problem));
            _checking = null;
        }

        private static string Cant(string problem) => $"The autopilot can't get to orbit: {problem}.";

        /// <summary>The crew only sees the ship's own flight from their seats.</summary>
        private bool Seated => Cockpit != null && Cockpit.Inside && Built.Flown == 0 && _arm == null;

        /// <summary>Out of the seat, so the keys that fly the ship move them instead.</summary>
        private bool Floating => Seated && Cockpit!.Afloat != null;
        /// <summary>On jets of their own, outside the ship or on the way there.</summary>
        private bool Outside => Floating && Cockpit!.Flies;
        protected override bool AtTheStick => !Floating && _arm == null;
        /// <summary>The cargo bay of the ship the player is with.</summary>
        private CargoBay? Cargo => Built.Flown == 0 ? Built.Cargo : null;

        private BuiltModel Ship => (BuiltModel)_models[0];
        /// <summary>All the way in the airlock, where its valves are in reach.</summary>
        private bool InAirlock => Cockpit?.Afloat is { Flies: false, Rooms: DeckRooms rooms } afloat && rooms.InAirlock(afloat.At);

        /// <summary>What there is to do for someone out of their seat, where they are.</summary>
        private (Act, string)[] HereKey => Cockpit!.Afloat! is var me && me.Gliding ? Nothing : me.PackNear >= 0 ? me.Pack >= 0 ? HangKey : GetInKey : InAirlock ? Built.Airlock!.Empties ? AirInKey : AirOutKey
            : me.AtLockers ? me.Suited ? UnsuitKey : SuitKey : Cockpit.AtSeat && !me.Suited ? SitKey : Nothing;

        /// <summary>Gets the player out of their seat and back, and moves them in between.</summary>
        private void FloatAround(Keyboard keys)
        {
            if (Cockpit == null) return;
            // Someone has to sit down before the engines or the air push on the ship.
            if (!Built.Rocket.Coasts) Cockpit.SitDown(slowly: false);
            else if (Seated && keys.Pressed(Act.Engines) && !(Built.Moves && !Floating))
            {
                if (Cockpit.Afloat == null) Cockpit.GetUp((cabin, root) => new DeckRooms((CrewDeckModel)cabin, Ship.Bay is { WayUp: true } bay ? bay : null, root, Built), Built);
                else if (Cockpit.Afloat.Gliding) { }
                else if (Cockpit.Afloat.PackNear >= 0) Cockpit.Afloat.UsePack(Built.Packs);
                else if (InAirlock)
                {
                    if (Cockpit.Afloat.Suited) Built.Airlock!.Empties = !Built.Airlock.Empties;
                    else Say("Put on the spacewalk suit first.");
                }
                else if (Cockpit.Afloat.AtLockers) Overlay.Blink(() => Cockpit.ChangeSuit(Ship.Outside(Built.Rocket)));
                else if (Cockpit.AtSeat && Cockpit.Afloat.Suited) Say("Change suits at the lockers first.");
                else if (Cockpit.AtSeat) Cockpit.SitDown(slowly: true);
            }
            // From outside there's a hull between the cabin and the bay again.
            Ship.Within = Floating && !Cockpit.Out;
            Ship.Worn = Cockpit.Afloat?.Pack ?? -1;
            if (!Floating && Built.Outside != null) Built.Outside.Wanted = Vec3d.Zero;
            bool mayLeave = Built.Cargo is { Opens: true } bay_ && bay_.Door(Built.Rocket.State.Time) == 1 && Built.Home == null && Ascent.InOrbit(Built.Rocket);
            if (Floating) Cockpit.Afloat!.Move(_clock.Part, mayLeave, new Vector3((float)keys.Between(Act.Left, Act.Right), (float)keys.Between(Act.Down, Act.Up), (float)keys.Between(Act.Back, Act.Forward)), Time.deltaTime);
        }

        protected override void Look(Mouse mouse)
        {
            if (Seated) Cockpit!.Look(MouseLook.Read(mouse));
            else base.Look(mouse);
        }

        /// <summary>Which eyes to see through. After this the camera follows whatever it's on.</summary>
        private void Sit(Keyboard keys)
        {
            if (Cockpit == null) return;
            BuiltFlight ship = Built.Rocket;
            // After a blast there's nothing left to sit in.
            if (Built.Flown != 0 || _arm != null || ship.State.Exploded || !ship.Has(_cabinIn)) Cockpit.Inside = false;
            else if (Cockpit.Flies)
            {
                Cockpit.Inside = true;
                if (keys.Pressed(Act.View)) Cockpit.FromBehind = !Cockpit.FromBehind;
            }
            else if (keys.Pressed(Act.View)) Cockpit.Inside = !Cockpit.Inside;
            Overlay.Busy = Cockpit.Inside && !Cockpit.Out;
            Readings felt = ship.Read();
            Cockpit.Follow(View.Chase, Vec3d.Dot(felt.ThrustAcceleration + felt.AirAcceleration, ship.Nose), Built.Autopilot || Built.Home != null || Floating ? Vector2.zero : new Vector2((float)Pilot.Right, (float)Pilot.Forward), Time.deltaTime);
            var (left, full) = ship.Supply;
            double? clock = ship.State.Time - Timeline.Start(ship) ?? (Countdown.Running ? -Countdown.Left : (double?)null);
            Cockpit.Tell(new Aboard
            {
                Home = Built.Home, Stowed = !(Built.Cargo is CargoBay bay) || !bay.Opens && bay.Door(ship.State.Time) == 0, Alone = Built.Autopilot || Built.Home != null, Countdown = Countdown.Running ? Countdown.Left : (double?)null,
                Clock = clock, Propellant = full > 0 ? left / full : -1,
            }, () => _timeline.Read(ship, clock ?? 0));
        }

        protected override FlightView NewView()
        {
            LeaveArm();
            _timeline = new Timeline(Array.Empty<Milestone>());
            _booster.Restart(GroundSite.LandingPad);
            _saidUntil = 0;
            _wantsAutopilot = false;
            _stopChecking.Cancel();
            _checking = null;
            Cockpit?.SitDown(slowly: false);
            Built = new BuiltLaunch(_rocket, CelestialBody.Earth, GroundSite.LandingPad, Built?.RocketAssist ?? Settings.Assist.On, Built?.LandingAssist ?? Settings.Assist.On,
                SavedStation.ForLaunch(LaunchPad.For(_rocket).Site, out string? problem));
            _saved = false;
            if (problem != null) Say(problem);
            Plan(Built.OrbitAltitude);
            Cockpit?.Screens.Follow(Built.Rocket);
            return new BuiltView(_clock = new BuiltClock(Built), _models, Scenery);
        }

        protected override void Measure(string path) => throw new InvalidOperationException("A measuring run gets here through the VAB.");

        protected override void GoElsewhere(Keyboard keys)
        {
            if (keys.Pressed(Act.Leave)) GoHome();
        }

        /// <summary>By the rocket's clock, whichever piece the player is with.</summary>
        protected override double? SecondsIn => Built.Current.State.Time - Timeline.Start(Built.Rocket);

        protected override void Press(Keyboard keys)
        {
            BuiltFlight rocket = Built.Rocket;
            if (keys.Pressed(Act.Swap)) Swap();
            if (_arm != null)
            {
                _arm.Press(keys, View.Chase.Attitude, Vec3d.UnitZ);
                _fast = keys.Held(Act.Faster) && _arm.Waits;
                Sit(keys);
                SeeToStation();
                return;
            }
            if (Seated) PressPanel(keys);
            if (OnThePad)
            {
                if (keys.Pressed(Act.Down))
                {
                    _wantsAutopilot = false;
                    Built.TakeOver();
                    Countdown.Stop();
                }
                else if (keys.Pressed(Act.LetGo) || keys.Pressed(Act.Up)) Countdown.Start();
            }
            else if (keys.Pressed(Act.LetGo) && Built.Flown == 0)
            {
                if (Cargo is { Opens: true } bay) bay.Go();
                // A part that's let go next to the station is lost.
                else if (!Floating && !(Built.Beside && Built.Dock!.Free)) Built.NextStage();
            }
            // It stays open for whoever is outside.
            if (keys.Pressed(Act.Cargo) && !(Cockpit is { Out: true })) Cargo?.OpenDoor(!Cargo.Opens);
            if (keys.Pressed(Act.Assist))
            {
                if (Outside) Built.Outside!.Assist = !Built.Outside.Assist;
                else Built.Assist = !Built.Assist;
            }
            bool ship = Built.Flown == 0 && Built.CanComeHome && !Floating;
            if (keys.Pressed(Act.Autopilot) && Built.Outside == null)
            {
                if (Built.Flown == 0 && !Floating && (Built.Meeting != null || Built.CanMeet)) Built.Meet(Built.Meeting == null);
                else if (ship && !Built.Autopilot) Built.ComeHome(Built.Home == null);
                else if (Built.Flown == 0) ToggleAutopilot();
            }
            HearFromAutopilot();
            if (Built.Beside && !Floating)
            {
                if (keys.Pressed(Act.Engines) && Built.Moves) Built.Dock!.NextPort();
                if (keys.Pressed(Act.Fins)) Built.TurnPart();
            }
            else if (ship && keys.Pressed(Act.Fins)) Built.TurnBelly();
            else if (!(Pilot is BoosterHandPilot { LandingAssist: true }) && !(Seated && rocket.Coasts)) BoosterFlight.PressBoosterKeys(keys, Built.Current);
            // From the seat there's no camera to steer by, so forward is the way it's going.
            if (Seated && ship && rocket.State.BellyFirst) Face(rocket.SurfaceVelocity);
            FloatAround(keys);
            Sit(keys);
            SeeToStation();
            _fast = keys.Held(Act.Faster) && !keys.Held(Act.Up) && NothingToDo;
            View.Chase.Focus += (Built.Current.Middle - View.Chase.Focus) * (1 - Math.Exp(-Time.deltaTime / FocusLag));
        }

        /// <summary>How far away the camera is next to the station, in lengths of the rocket, and at least, in meters.</summary>
        private const double SeenFromLengths = 1.9, SeenFromAway = 26;

        /// <summary>Holds the camera behind the rocket while it's there, and keeps what it brought.</summary>
        private void SeeToStation()
        {
            if (_arm == null) Bolt(Built.Beside, Vec3d.UnitZ, Math.Max(Built.Rocket.Tall * SeenFromLengths, SeenFromAway));
            if (Pilot is BuiltHandPilot by) by.Upward = new Vec3d(Math.Sin(View.Chase.Yaw), 0, Math.Cos(View.Chase.Yaw));
            if (_arm != null && _arm.CameToRest()) SavedStation.Save(Built.Station!);
            if (_saved || !Built.Joined) return;
            SavedStation.Save(Built.Station!);
            _saved = true;
        }

        /// <summary>The pilot's hand goes to the panel for what the player just did.</summary>
        private void PressPanel(Keyboard keys)
        {
            if (keys.Pressed(Act.LetGo)) Cockpit!.Press(PanelButton.Stage);
            else if (keys.Pressed(Act.Cargo) && Cargo != null) Cockpit!.Press(PanelButton.HatchLock);
            else if (keys.Pressed(Act.Autopilot) || OnThePad && (keys.Pressed(Act.Up) || keys.Pressed(Act.Down))) Cockpit!.Press(PanelButton.Screen);
        }

        /// <summary>Nothing is burning, and nobody has to land soon.</summary>
        private bool NothingToDo
        {
            get
            {
                if (Built.Current.State.Phase != FlightPhase.Flying || Pilot is BoosterHandPilot && Built.Current.Altitude < BoosterPanel.LongFallAbove) return false;
                if (Built.Outside != null || Built.Away || Built.Rocket.Burning || Built.Rocket.Parting || Built.Rocket.State.BellyFirst && Built.Rocket.Altitude < BoosterPanel.LongFallAbove) return false;
                foreach (BuiltFlight piece in Built.Pieces)
                    if (piece.Burning) return false;
                return true;
            }
        }

        /// <summary>Goes to the station's robot arm, if it can help with what the rocket carries.</summary>
        private void TakeArm()
        {
            Built.SwitchToArm(true);
            ChaseCamera chase = View.Chase;
            _wasAt = (chase.Yaw, chase.Pitch, chase.Distance);
            _arm = new ArmControls(Built.Station!, Built.Arm!, () => Built.Dock, Built.TurnPart);
            _arm.Watch(chase, () => (_clock.Station, _clock.Part));
            WriteTextNow();
        }

        private void LeaveArm()
        {
            if (_arm == null) return;
            Built.SwitchToArm(false);
            _arm = null;
            ChaseCamera chase = View.Chase;
            chase.Other = null;
            (chase.Yaw, chase.Pitch, chase.Distance) = _wasAt;
            WriteTextNow();
        }

        private void Swap()
        {
            if (_arm == null && Built.Flown == 0 && !Floating && Built.Arm != null)
            {
                TakeArm();
                return;
            }
            if (_arm != null)
            {
                LeaveArm();
                if (Built.Next == Built.Flown) return;
            }
            if (!Built.SwitchTo(Built.Next))
            {
                if (Built.Pieces.Count > 0) Say("Nothing aboard to steer it with.");
                return;
            }
            GroundSite spot = Built.SpotOf(Built.Flown) ?? GroundSite.LandingPad;
            _booster.Restart(spot);
            WriteTextNow();
            View.Chase.Focus = Built.Current.Middle;
            Bolt(false, default, 0);
            Face(Pilot is BoosterHandPilot ? Touchdown.Predict(Built.Current).MissTo(spot, Built.Current) : Ascent.Ahead(Built.Current.State));
        }

        protected override void Launch() => Built.NextStage();

        /// <summary>Nothing has been lit yet.</summary>
        private bool OnThePad => Built.Rocket.State.NextStage == 0 && Built.Rocket.State.Phase == FlightPhase.Grounded;

        /// <summary>On the pad only the countdown lights the engines, so the walkway is out of the way by then.</summary>
        protected override double Climb(Keyboard keys) => OnThePad ? 0 : base.Climb(keys);

        protected override void DrawMarks()
        {
            if (_arm != null) _arm.DrawMark(_marks, _clock.Station, View);
            else if (Built.Flown == 0 && Built.Dock != null && Ascent.InOrbit(Built.Rocket)) _marks.Port(Built.Dock, _clock.Station, View);
            if (Pilot is BoosterHandPilot) _booster.DrawMarks(View);
            else if (Built.Flown == 0 && Built.Home == null && Built.ComesDown != null && Built.Rocket.Altitude < BoosterPanel.LongFallAbove && Built.SpotOf(0) is GroundSite spot) _booster.DrawPad(View, spot);
        }

        /// <summary>The piece to show beside the rocket: the one being flown, or one that's landing itself. 0 for none.</summary>
        private int Beside
        {
            get
            {
                if (Built.Flown > 0) return Built.Flown;
                for (int piece = 1; piece <= Built.Pieces.Count; piece++)
                    if (Built.SpotOf(piece) != null && Built.Of(piece).State.Phase == FlightPhase.Flying) return piece;
                return 0;
            }
        }

        protected override void DrawInstruments()
        {
            BuiltFlight rocket = Built.Rocket;
            int beside = Beside;
            double now = SecondsIn ?? -Countdown.Left;
            bool docking = Built.Beside && !Outside;
            if (_arm != null)
            {
                Overlay.Left.Hide();
                Overlay.Right.Hide();
                Overlay.Path.style.display = DisplayStyle.None;
                _arm.Write(Overlay, View.Chase.Attitude.Rotate(Vec3d.UnitY));
                Overlay.Timeline.Show(_timeline.Read(rocket, now), now, !_fast ? "" : FormattableString.Invariant($"{ArmControls.Pace:F0}x"));
                Overlay.Keys(_arm.Keys.Concat(Controls.Caps(new (string, string)[] { }, Built.Next == Built.Flown ? RocketKey : SwapKey)).ToArray());
                Overlay.Message(_arm.Message);
                return;
            }
            Overlay.Arm.Hide();
            if (!docking)
            {
                Overlay.Docking.Hide();
                WriteRocket(rocket, beside == 0 ? Overlay.Left : Overlay.Right);
            }
            else
            {
                Overlay.Left.Hide();
                Overlay.Docking.Show(Built.Dock!, rocket, "STAGE", !Built.Dock!.Free ? "" : Built.Meeting != null ? "AUTO" : Built.Assist ? "ASSIST" : "", (Pilot as BuiltHandPilot)?.Upward ?? Vec3d.UnitZ);
            }
            if (Outside)
            {
                Overlay.Left.Hide();
                Overlay.Walker.Show(Built.Outside!, Built.Outside!.Drift.Length, Built.Outside.Pack, Cockpit!.Afloat!.Pack >= 0 ? "JET PACK" : "SUIT JETS", Cockpit.Afloat.ToDoor);
                Overlay.Keys(Controls.Caps(new[] { (Controls.Lean, "Move") }, FloatKeys, PackKey, HereKey, Cockpit.Out ? Nothing : CargoKey, Cargo?.Next switch { CargoStep.SlideTray => TrayKey, CargoStep.LetGo => LetGoKey, _ => Nothing }, ViewKey));
            }
            else Overlay.Walker.Hide();
            if (beside == 0 || docking) Overlay.Right.Hide();
            if (beside != 0 && !Outside) WritePiece(beside);
            Overlay.Path.style.display = beside == 0 && !docking ? DisplayStyle.Flex : DisplayStyle.None;
            if (beside == 0) Overlay.Path.Show(rocket);
            Overlay.Timeline.Show(_timeline.Read(rocket, now), now, !_fast ? "" : Waiting ? "50x" : FastText);
            if (Outside)
            {
                Overlay.Message(Message(Built.Current));
                return;
            }
            (Act, string)[] cargo = CargoKey, load = Cargo?.Next switch { CargoStep.SlideTray => TrayKey, CargoStep.LetGo => LetGoKey, _ => Nothing };
            if (Floating)
            {
                Overlay.Keys(Controls.Caps(new[] { (Controls.Lean, "Move") }, FloatKeys, HereKey, cargo, load, ViewKey));
                Overlay.Message(Message(Built.Current));
                return;
            }
            Overlay.Keys(KeysNow(cargo, load));
            Overlay.Message(Message(Built.Current));
        }

        private (Act, string)[] CargoKey => !(Cargo is CargoBay bay) || !bay.Opens && !bay.CanOpen ? Nothing : bay.Opens ? ShutKey : OpenKey;

        /// <summary>Only the keys that do something right now. The rest are on the controls page.</summary>
        private (string, string)[] KeysNow((Act, string)[] cargo, (Act, string)[] load)
        {
            BuiltFlight flown = Built.Current;
            FlightState s = flown.State;
            bool flying = s.Phase == FlightPhase.Flying, alone = Built.Flown == 0 && (Built.Home != null || Built.Autopilot || Built.Meeting != null);
            (Act, string)[] swap = Built.Flown == 0 && Built.Arm != null ? ArmKey : Built.Next == Built.Flown ? Nothing : SwapKey, view = Cockpit != null && Built.Flown == 0 ? ViewKey : Nothing, faster = NothingToDo ? FasterKey : Nothing;
            if (Built.Beside && Built.Dock is Dock dock)
            {
                bool moves = Built.Moves;
                return Controls.Caps(moves ? new[] { (Controls.Lean, "Move") } : new (string, string)[] { }, moves ? FloatKeys : Nothing, moves ? PackKey : Nothing, moves && dock.Station.Ports.Count > 1 ? PortKey : Nothing,
                    dock.Free ? TurnKey : Nothing, Built.Meeting != null ? TakeOver : Built.CanMeet ? DockKey : Nothing, dock.IsDocked ? LetGoKey : Nothing, swap, view, faster);
            }
            if (alone) return Controls.Caps(new (string, string)[] { }, TakeOver, cargo, load, swap, view, faster);
            if (OnThePad) return Controls.Caps(new (string, string)[] { }, UpKey, view);
            if (!flying) return Controls.Caps(new (string, string)[] { }, swap, view);
            if (Pilot is BoosterHandPilot) return Controls.Caps(new[] { (Controls.Lean, "Steer") }, Built.Assist ? BoosterFlight.AssistKeys : BoosterFlight.HandKeys, swap, faster);
            bool ship = Built.Flown == 0 && Built.CanComeHome, falls = !ship && Vec3d.Dot(flown.SurfaceVelocity, CelestialBody.Up(s.Position)) < 0 && flown.Altitude < flown.Body.Air.Top;
            return Controls.Caps(flown.Guided ? new[] { (Controls.Lean, "Steer") } : new (string, string)[] { },
                flown.Engine == null ? Nothing : ThrottleKeys, Built.Flown == 0 && s.NextStage < _rocket.StageCount && !(Cargo is { Opens: true }) ? StageKey : Nothing,
                Built.Flown == 0 && Built.CanMeet ? DockKey : ship ? HomeKeys : CanFlyUp ? UpKey : Nothing, falls && flown.Engine is { } engine && engine.LandingEngines < engine.Engines ? EngineKey : Nothing,
                falls && flown.Legs?.UnfoldTime > 0 && !flown.LegsDown ? LegKey : Nothing, falls && flown.HasGridFins ? FinKey : Nothing,
                Seated && flown.Coasts ? GetUpKey : Nothing, cargo, load, swap, view, faster);
        }

        private void WriteRocket(BuiltFlight rocket, CraftPanel panel)
        {
            bool flown = Built.Flown == 0, flying = rocket.State.Phase == FlightPhase.Flying;
            var (left, full) = rocket.Supply;
            panel.Show(rocket, Built.Joined ? "STATION" : "ROCKET", Built.Joined ? "" : !rocket.Guided ? "NO GUIDANCE" : !flown || Built.Home != null || Built.Autopilot || Built.Meeting != null ? "AUTO" : Built.Assist ? "ASSIST" : "", flown);
            panel.Mark(rocket, Built.ComesDown?.FlipHeight(rocket) is double flip ? BoosterPanel.OnDial(rocket, flip) : (double?)null);
            double bottom = flying ? Ascent.Periapsis(rocket) : 0;
            // The big dials show these when it's alone.
            panel.HeightFoot(flying && panel == Overlay.Right ? Ascent.Apoapsis(rocket) : (double?)null, bottom > 0 && panel == Overlay.Right ? bottom : (double?)null, null);
            panel.Fuel(full > 0 ? left / full : -1, null);
        }

        private void WritePiece(int craft)
        {
            BuiltFlight piece = Built.Of(craft);
            bool flown = craft == Built.Flown;
            string tag = !flown ? "AUTO" : Built.Assist ? "ASSIST" : "";
            if (Built.SpotOf(craft) != null)
            {
                _booster.Write(piece, Overlay.Left, tag, flown ? Pilot as BoosterHandPilot : null);
                return;
            }
            var (left, full) = piece.Supply;
            Overlay.Left.Show(piece, "STAGE", tag, flown);
            Overlay.Left.Mark(piece, null);
            Overlay.Left.HeightFoot(null, null, null);
            Overlay.Left.Fuel(full > 0 ? left / full : -1, null);
        }

        /// <summary>When to swing the ship upright, for a player who brings it down with the assist.</summary>
        private string FlipHint(BuiltFlight ship)
        {
            if (Built.Home != null || !Built.Assist || !Settings.Hints.On || !(Built.ComesDown is HomePilot down)) return "";
            string burn = Controls.Name(Act.Up);
            if (down.Landing) return ship.State.EngineOn ? $"Keep holding {burn}." : $"Hold {burn}.";
            if (!(down.FlipHeight(ship) is double flip)) return "";
            return ship.HeightLeft > flip * 1.2 ? $"Get ready to hold {burn}." : $"Hold {burn} now.";
        }

        private string Message(BuiltFlight flown)
        {
            if (Time.unscaledTime < _saidUntil) return _said;
            var landing = Pilot as BoosterHandPilot;
            if ((landing != null ? _booster.Outcome(flown) : Built.SpotOf(Built.Flown) is GroundSite spot ? BoosterPanel.Outcome(flown, spot) : Instruments.Outcome(flown)) is string outcome)
                return Built.Next == Built.Flown ? $"{outcome} Press {Controls.Name(Act.TryAgain)} to try again." : $"{outcome} Press {Controls.Name(Act.Swap)} to swap.";
            if (landing != null) return _booster.Hint(flown, landing);
            if (Built.Flown == 0 && LaunchPanel.OnTheWay(Built.Meeting, flown) is string when) return when;
            if (Pilot is BuiltHandPilot { Stopping: true }) return "The engine stops when the air is thin enough.";
            if (Built.Flown == 0 && Built.Home is { Now: HomePilot.Step.Wait, BurnsAt: double at })
            {
                int left = Math.Max((int)(at - flown.State.Time), 0);
                return $"Heading home in {left / 60}:{left % 60:00}.";
            }
            if (flown.State.Phase != FlightPhase.Grounded) return FlipHint(flown);
            if (flown.Burning) return flown.State.Throttle == 1 ? "Too heavy to lift off." : "";
            return Settings.Hints.On && !Countdown.Running ? $"Press {Controls.Name(Act.LetGo)} to launch." : "";
        }
    }
}
