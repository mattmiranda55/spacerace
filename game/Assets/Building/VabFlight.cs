using System;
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

        /// <summary>Seconds that a reason for not swapping stays up.</summary>
        private const float SayFor = 3;

        private static readonly (Act act, string does)[] RocketKeys = { (Act.LetGo, "Next stage"), (Act.Up, "Throttle up"), (Act.Down, "Throttle down") },
            PartKeys = { (Act.Engines, "Engines"), (Act.Legs, "Legs"), (Act.Fins, "Fins") }, SwapKey = { (Act.Swap, "Swap") }, Nothing = { },
            HomeKeys = { (Act.Autopilot, "Fly home"), (Act.Fins, "Belly first") }, TakeOver = { (Act.Autopilot, "Take over") },
            OtherKeys = { (Act.Faster, "Faster"), (Act.Assist, "Assist"), (Act.TryAgain, "Try again") }, ToVab = { (Act.Leave, "Back to the VAB") }, ToTitle = { (Act.Leave, "Back to title") };

        private BuiltRocket _rocket = null!;
        private FlyingModel[] _models = null!;
        private BoosterPanel _booster = null!;
        private bool _fast;
        private float _cantSwapUntil;
        private Timeline _timeline = null!;

        protected override string Title => _rocket.Name;

        public BuiltLaunch Built { get; private set; } = null!;
        protected override HandControls Pilot => Built.Hands;
        protected override int MostRockets => _models.Length;
        protected override double Pace => !_fast ? 1 : Waiting ? WaitingPace : FastPace;
        /// <summary>How much faster it goes with nothing to do but wait in orbit for the moment to come home.</summary>
        private const double WaitingPace = 50;
        /// <summary>Seconds before the burn that it slows down again.</summary>
        private const double SlowBefore = 60;
        private bool Waiting => Built.Home is { Now: HomePilot.Step.Wait, BurnsAt: double at } && Built.Rocket.State.Time < at - SlowBefore;
        protected override string Home => _from;

        private void Start()
        {
            _rocket = _next ?? throw new InvalidOperationException("There's no rocket to fly. Launch one from the VAB.");
            _booster = new BoosterPanel(GroundSite.LandingPad);
            _models = BuiltModel.Of(_rocket, new PartShelf(Paints), Paints);
            Begin(Math.Clamp(_rocket.Height * 2.2, 20, 190));
            if (Built.Pad == LaunchPad.Raised) View.Chase.Yaw = PastTheTower;
        }

        protected override FlightView NewView()
        {
            _timeline = new Timeline(Array.Empty<Milestone>());
            _booster.Restart(GroundSite.LandingPad);
            _cantSwapUntil = 0;
            Built = new BuiltLaunch(_rocket, CelestialBody.Earth, GroundSite.LandingPad, Built?.RocketAssist ?? Settings.Assist.On, Built?.LandingAssist ?? Settings.Assist.On);
            Built.Rocket.State.Luck = UnityEngine.Random.Range(1, int.MaxValue);
            return new BuiltView(new BuiltClock(Built), _models, Scenery);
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
            bool waiting = rocket.State.NextStage == 0 && rocket.State.Phase == FlightPhase.Grounded;
            if (waiting && keys.Pressed(Act.Down)) Countdown.Stop();
            if (keys.Pressed(Act.LetGo) && Built.Flown == 0)
            {
                if (waiting) Countdown.Start();
                else rocket.NextStage();
            }
            if (keys.Pressed(Act.Assist)) Built.Assist = !Built.Assist;
            bool ship = Built.Flown == 0 && Built.CanComeHome;
            if (ship && keys.Pressed(Act.Autopilot)) Built.ComeHome(Built.Home == null);
            if (ship && keys.Pressed(Act.Fins)) Built.TurnBelly();
            else if (!(Pilot is BoosterHandPilot { LandingAssist: true })) BoosterFlight.PressBoosterKeys(keys, Built.Current);
            _fast = keys.Held(Act.Faster) && !keys.Held(Act.Up) && NothingToDo;
            View.Chase.Focus += (Built.Current.Middle - View.Chase.Focus) * (1 - Math.Exp(-Time.deltaTime / FocusLag));
        }

        /// <summary>Nothing is burning, and nobody has to land soon.</summary>
        private bool NothingToDo
        {
            get
            {
                if (Built.Current.State.Phase != FlightPhase.Flying || Pilot is BoosterHandPilot && Built.Current.Altitude < BoosterPanel.LongFallAbove) return false;
                if (Built.Rocket.Burning || Built.Rocket.Parting || Built.Rocket.State.BellyFirst && Built.Rocket.Altitude < BoosterPanel.LongFallAbove) return false;
                foreach (BuiltFlight piece in Built.Pieces)
                    if (piece.Burning) return false;
                return true;
            }
        }

        private void Swap()
        {
            if (!Built.SwitchTo(Built.Next))
            {
                if (Built.Pieces.Count > 0) _cantSwapUntil = Time.unscaledTime + SayFor;
                WriteTextNow();
                return;
            }
            GroundSite spot = Built.SpotOf(Built.Flown) ?? GroundSite.LandingPad;
            _booster.Restart(spot);
            WriteTextNow();
            View.Chase.Focus = Built.Current.Middle;
            Face(Pilot is BoosterHandPilot ? Touchdown.Predict(Built.Current).MissTo(spot, Built.Current) : Ascent.Ahead(Built.Current.State));
        }

        protected override void Launch() => Built.Rocket.NextStage();

        protected override void DrawMarks()
        {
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
            WriteRocket(rocket, beside == 0 ? Overlay.Left : Overlay.Right);
            if (beside == 0) Overlay.Right.Hide();
            else WritePiece(beside);
            Overlay.Path.style.display = beside == 0 ? DisplayStyle.Flex : DisplayStyle.None;
            if (beside == 0) Overlay.Path.Show(rocket);
            Overlay.Timeline.Show(_timeline.Read(rocket, now), now, !_fast ? "" : Waiting ? "50x" : FastText);
            bool lands = Pilot is BoosterHandPilot;
            Overlay.Keys(Controls.Caps(new[] { (Controls.Lean, "Steer") }, lands ? Built.Assist ? BoosterFlight.AssistKeys : BoosterFlight.HandKeys : RocketKeys,
                lands ? Nothing : Built.Home != null && Built.Flown == 0 ? TakeOver : Built.Flown == 0 && Built.CanComeHome ? HomeKeys : PartKeys, Built.Next == Built.Flown ? Nothing : SwapKey, OtherKeys, Home == CareerGame.WorkshopScene ? ToVab : ToTitle));
            Overlay.Message(Message(Built.Current));
        }

        private void WriteRocket(BuiltFlight rocket, CraftPanel panel)
        {
            bool flown = Built.Flown == 0, flying = rocket.State.Phase == FlightPhase.Flying;
            var (left, full) = rocket.Supply;
            panel.Show(rocket, "ROCKET", !rocket.Guided ? "NO GUIDANCE" : !flown || Built.Home != null ? "AUTO" : Built.Assist ? "ASSIST" : "", flown);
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
            if (Time.unscaledTime < _cantSwapUntil) return "Nothing aboard to steer it with.";
            var landing = Pilot as BoosterHandPilot;
            if ((landing != null ? _booster.Outcome(flown) : Built.SpotOf(Built.Flown) is GroundSite spot ? BoosterPanel.Outcome(flown, spot) : Instruments.Outcome(flown)) is string outcome)
                return Built.Next == Built.Flown ? $"{outcome} Press {Controls.Name(Act.TryAgain)} to try again." : $"{outcome} Press {Controls.Name(Act.Swap)} to swap.";
            if (landing != null) return _booster.Hint(flown, landing);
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
