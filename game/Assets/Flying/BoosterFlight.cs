using System;
using System.Collections;
using System.Collections.Generic;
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

        public static readonly (Act act, string does)[] AssistKeys = { (Act.Up, "Burn") };
        public static readonly (Act act, string does)[] HandKeys = { (Act.Up, "Throttle up"), (Act.Down, "Throttle down"), (Act.Engines, "Fewer engines"), (Act.Legs, "Legs"), (Act.Fins, "Fins") };

        // A whole launch has to be flown to get here, so it's done once and kept.
        private static Flight.Flight? _start;
        private static string? _startedWith;
        private static IReadOnlyList<Milestone> _plan = Array.Empty<Milestone>();

        private readonly GroundSite _pad = GroundSite.LandingPad;
        private BoosterHandPilot? _pilot;
        private RocketModel _model = null!;
        private BoosterPanel _panel = null!;
        private bool _fast;
        private Timeline _timeline = null!;

        protected override string Title => "Booster landing";

        protected override HandControls Pilot => _pilot!;
        public BoosterHandPilot Booster => _pilot!;

        private IEnumerator Start()
        {
            LoadingScreen.WaitFor(() => _pilot != null);
            Catalog parts = StockParts.Load();
            if (_startedWith != LaunchFlight.Design)
            {
                string design = LaunchFlight.Design;
                Task<(Flight.Flight, IReadOnlyList<Milestone>)> launch = Task.Run(() =>
                {
                    Flight.Flight booster = Practice.BoosterReturn(parts, design);
                    return (booster, Timeline.PlanHome(booster, default));
                });
                while (!launch.IsCompleted) yield return null;
                (_start, _plan) = launch.Result;
                _startedWith = design;
            }
            _panel = new BoosterPanel(_pad);
            _model = new RocketModel(_start!.Rocket, Paints);
            Begin(Math.Max(35, _model.Height * 1.6));
            Face(Touchdown.Predict(Flight).MissTo(_pad, Flight));
            View.Chase.Pitch = 0.6;
        }

        protected override FlightView NewView() => ViewFrom(_start!.State);

        /// <summary>Starts again from a saved moment.</summary>
        public void FlyFrom(FlightState state) => Show(ViewFrom(state));

        private FlightView ViewFrom(FlightState state)
        {
            _panel.Restart();
            _timeline = new Timeline(_plan);
            _pilot = new BoosterHandPilot(_pad) { LandingAssist = _pilot == null ? Settings.Assist.On : _pilot.LandingAssist };
            return new SoloView(new FlightClock(new Flight.Flight(_start!.Rocket, _start.Body, state), _pilot), _model, Scenery);
        }

        protected override void Measure(string path) => gameObject.AddComponent<BoosterMeasure>().Begin(this, path);

        /// <summary>It was already flying when it was let go.</summary>
        protected override double? SecondsIn => Flight.State.Time;

        protected override double Pace => _fast ? FastPace : 1;

        /// <summary>It only falls, with a long way to go.</summary>
        private bool Idle => Flight.State.Phase == FlightPhase.Flying && !Flight.State.EngineOn && Flight.Altitude > BoosterPanel.LongFallAbove;

        protected override void Press(Keyboard keys)
        {
            _fast = keys.Held(Act.Faster) && !keys.Held(Act.Up) && Idle;
            if (keys.Pressed(Act.Assist)) _pilot!.LandingAssist = !_pilot.LandingAssist;
            if (!_pilot!.LandingAssist) PressBoosterKeys(keys, Flight);
        }

        /// <summary>The keys for what the landing assist would otherwise do.</summary>
        public static void PressBoosterKeys(Keyboard keys, Flight.Flight booster)
        {
            if (keys.Pressed(Act.Engines)) booster.State.LandingEngines = !booster.State.LandingEngines;
            if (keys.Pressed(Act.Legs)) booster.UnfoldLegs();
            if (!keys.Pressed(Act.Fins)) return;
            // Brake panels are in the way of a burn, so they fold again.
            if (booster is BuiltFlight { ForTower: true } && booster.State.GridFinsOut) booster.FoldGridFins();
            else booster.PutGridFinsOut();
        }

        protected override void DrawMarks() => _panel.DrawMarks(View);

        protected override void DrawInstruments()
        {
            BoosterHandPilot pilot = _pilot!;
            _panel.Write(Flight, Overlay.Left, pilot.LandingAssist ? "ASSIST" : "", pilot);
            _timeline.Watch(null, Flight);
            Overlay.Timeline.Show(_timeline.Read(null, Flight, Flight.State.Time), Flight.State.Time, _fast ? FastText : "");
            Overlay.Keys(Controls.Caps(new[] { (Controls.Lean, "Steer") }, pilot.LandingAssist ? AssistKeys : HandKeys,
                Idle ? new[] { (Act.Faster, "Faster") } : new (Act, string)[] { }));
            Overlay.Message(_panel.Outcome(Flight) is string outcome ? $"{outcome} Press {Controls.Name(Act.TryAgain)} to try again." : _panel.Hint(Flight, pilot));
        }
    }
}
