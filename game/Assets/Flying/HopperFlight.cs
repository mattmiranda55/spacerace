using SpaceRace.Drawing;
using SpaceRace.Flight;
using SpaceRace.Menus;
using UnityEngine.InputSystem;

namespace SpaceRace.Flying
{
    /// <summary>The hopper, flown by hand from the pad.</summary>
    public sealed class HopperFlight : HandFlight
    {
        public const string Scene = "Hopper";
        private static string Keys => $"{Controls.Lean}  move\n{Controls.Name(Act.Up)} / {Controls.Name(Act.Down)}  up / down\n{Controls.Name(Act.Assist)}  hover assist on or off\n{SharedKeys}";

        private readonly HandPilot _pilot = new HandPilot { HoverAssist = Settings.Assist.On };
        private Rocket _rocket = null!;
        private RocketModel _model = null!;

        protected override HandControls Pilot => _pilot;

        private void Start()
        {
            _rocket = StockParts.Load().Build("HP-1");
            _model = new RocketModel(_rocket, Paints);
            Begin(20);
        }

        protected override FlightView NewView() => new SoloView(
            new FlightClock(new Flight.Flight(_rocket, CelestialBody.Earth, GroundSite.Homebase), _pilot), _model, Scenery);

        protected override void Measure(string path) => gameObject.AddComponent<HopperMeasure>().Begin(this, path);

        protected override void Press(Keyboard keys)
        {
            if (keys.Pressed(Act.Assist)) _pilot.HoverAssist = !_pilot.HoverAssist;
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
            if (phase == FlightPhase.Crashed) return $"{outcome} Press {Controls.Name(Act.TryAgain)} to try again.";
            if (phase == FlightPhase.Flying) return "";
            string up = Settings.Hints.On ? $"Hold {Controls.Name(Act.Up)} to {(outcome == null ? "lift off" : "fly again")}." : "";
            return outcome == null ? up : $"{outcome} {up}";
        }
    }
}
