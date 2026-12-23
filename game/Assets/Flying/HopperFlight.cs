using System;
using System.Linq;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace SpaceRace.Flying
{
    /// <summary>The hopper, flown by hand from the pad. It's the first scene, so it also reads which scene was asked for.</summary>
    public sealed class HopperFlight : HandFlight
    {
        public const string Scene = "Hopper";
        private const string Keys = "W A S D  move\nSpace / Ctrl  up / down\nH  hover assist on or off\n" + SharedKeys;

        private static bool _sceneChosen;

        private readonly HandPilot _pilot = new HandPilot();
        private Rocket _rocket = null!;
        private RocketModel _model = null!;

        protected override HandControls Pilot => _pilot;

        private void Start()
        {
            string[] args = Environment.GetCommandLineArgs();
            string? other = _sceneChosen ? null : args.Contains("-jitter") ? JitterTest.JitterTest.Scene : args.Contains("-booster") ? BoosterFlight.Scene
                : args.Contains("-launch") ? LaunchFlight.Scene : null;
            _sceneChosen = true;
            if (other != null)
            {
                SceneManager.LoadScene(other);
                enabled = false;
                return;
            }
            _rocket = StockParts.Load().Build("HP-1");
            _model = new RocketModel(_rocket, Paints);
            Begin(20);
        }

        protected override FlightView NewView() => new SoloView(
            new FlightClock(new Flight.Flight(_rocket, CelestialBody.Earth, GroundSite.Homebase), _pilot), _model, Pad, Ground, Lens);

        protected override void Measure(string path) => gameObject.AddComponent<HopperMeasure>().Begin(this, path);

        protected override void Press(Keyboard keys)
        {
            if (keys.hKey.wasPressedThisFrame) _pilot.HoverAssist = !_pilot.HoverAssist;
        }

        protected override void DrawInstruments()
        {
            FlightState state = Flight.State;
            Instruments.Readouts(Flight, $"Engine  {Instruments.Throttle(Flight)}\nHover assist  {(_pilot.HoverAssist ? "on" : "off")}");
            Instruments.Keys(Keys);
            Instruments.Message(Message(state.Phase));
        }

        private string Message(FlightPhase phase)
        {
            string? outcome = Instruments.Outcome(Flight);
            if (phase == FlightPhase.Crashed) return $"{outcome} Press R to try again.";
            if (phase == FlightPhase.Flying) return "";
            return outcome == null ? "Hold Space to lift off." : $"{outcome} Hold Space to fly again.";
        }
    }
}
