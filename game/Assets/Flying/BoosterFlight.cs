using System;
using System.Collections;
using System.Threading.Tasks;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using SpaceRace.Menus;
using UnityEngine.InputSystem;

namespace SpaceRace.Flying
{
    /// <summary>A first stage flown back to the pad by hand, from the moment it's let go.</summary>
    public sealed class BoosterFlight : HandFlight
    {
        public const string Scene = "Booster";

        public static string AssistKeys => $"{Controls.Name(Act.Up)}  burn while held\n{Controls.Lean}  steer\n";
        public static string HandKeys => $"{Controls.Name(Act.Up)} / {Controls.Name(Act.Down)}  throttle up / down\n{Controls.Lean}  swing the nose\n"
            + $"{Controls.Name(Act.Engines)}  nine engines or one\n{Controls.Name(Act.Legs)}  legs down\n{Controls.Name(Act.Fins)}  fins out\n";
        private static string OtherKeys => $"{Controls.Name(Act.Faster)}  hold to go faster, above 25 km\n{Controls.Name(Act.Assist)}  landing assist on or off\n{SharedKeys}";

        // A whole launch has to be flown to get here, so it's done once and kept.
        private static Flight.Flight? _start;

        private readonly GroundSite _pad = GroundSite.Homebase;
        private BoosterHandPilot? _pilot;
        private RocketModel _model = null!;
        private BoosterPanel _panel = null!;
        private bool _fast;

        protected override HandControls Pilot => _pilot!;
        public BoosterHandPilot Booster => _pilot!;

        private IEnumerator Start()
        {
            LoadingScreen.WaitFor(() => _pilot != null);
            Catalog parts = StockParts.Load();
            if (_start == null)
            {
                Task<Flight.Flight> launch = Task.Run(() => Practice.BoosterReturn(parts));
                while (!launch.IsCompleted) yield return null;
                _start = launch.Result;
            }
            _panel = new BoosterPanel(_pad);
            _model = new RocketModel(_start.Rocket, Paints);
            Begin(35);
            Face(Touchdown.Predict(Flight).MissTo(_pad, Flight));
            View.Chase.Pitch = 0.6;
        }

        protected override FlightView NewView() => ViewFrom(_start!.State);

        /// <summary>Starts again from a saved moment.</summary>
        public void FlyFrom(FlightState state) => Show(ViewFrom(state));

        private FlightView ViewFrom(FlightState state)
        {
            _panel.Restart();
            _pilot = new BoosterHandPilot(_pad) { LandingAssist = _pilot == null ? Settings.Assist.On : _pilot.LandingAssist };
            return new SoloView(new FlightClock(new Flight.Flight(_start!.Rocket, _start.Body, state), _pilot), _model, Scenery);
        }

        protected override void Measure(string path) => gameObject.AddComponent<BoosterMeasure>().Begin(this, path);

        /// <summary>It was already flying when it was let go.</summary>
        protected override double? SecondsIn => Flight.State.Time;

        protected override double Pace => _fast ? FastPace : 1;

        protected override void Press(Keyboard keys)
        {
            FlightState state = Flight.State;
            _fast = keys.Held(Act.Faster) && !keys.Held(Act.Up) && state.Phase == FlightPhase.Flying && !state.EngineOn
                && Flight.Altitude > BoosterPanel.LongFallAbove;
            if (keys.Pressed(Act.Assist)) _pilot!.LandingAssist = !_pilot.LandingAssist;
            if (!_pilot!.LandingAssist) PressBoosterKeys(keys, Flight);
        }

        /// <summary>The keys for what the landing assist would otherwise do.</summary>
        public static void PressBoosterKeys(Keyboard keys, Flight.Flight booster)
        {
            if (keys.Pressed(Act.Engines)) booster.State.LandingEngines = !booster.State.LandingEngines;
            if (keys.Pressed(Act.Legs)) booster.UnfoldLegs();
            if (keys.Pressed(Act.Fins)) booster.PutGridFinsOut();
        }

        protected override void DrawMarks() => _panel.DrawMarks(View, Instruments);

        protected override void DrawInstruments()
        {
            if (_pilot == null)
            {
                Instruments.Message("Flying the launch up to where the booster is let go...");
                return;
            }
            _panel.Write(Flight, Instruments, $"\nLanding assist  {(_pilot.LandingAssist ? "on" : "off")}{(_fast ? FastText : "")}");
            Instruments.Keys((_pilot.LandingAssist ? AssistKeys : HandKeys) + OtherKeys);
            Instruments.Message(_panel.Outcome(Flight) is string outcome ? $"{outcome} Press {Controls.Name(Act.TryAgain)} to try again." : _panel.Hint(Flight, _pilot));
        }
    }
}
