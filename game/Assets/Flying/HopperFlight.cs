using System;
using System.Linq;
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
        private readonly HandPilot _pilot = new HandPilot { HoverAssist = Settings.Assist.On };
        private Rocket _rocket = null!;
        private RocketModel _model = null!;
        private Timeline _timeline = null!;

        protected override string Title => "Hopper";

        protected override HandControls Pilot => _pilot;

        private void Start()
        {
            _rocket = StockParts.Load().Build("HP-1");
            _model = new RocketModel(_rocket, Paints);
            Begin(20);
        }

        protected override FlightView NewView()
        {
            _timeline = new Timeline(Array.Empty<Milestone>());
            return new SoloView(new FlightClock(new Flight.Flight(_rocket, CelestialBody.Earth, GroundSite.LandingPad), _pilot), _model, Scenery);
        }

        protected override void Measure(string path)
        {
            if (Environment.GetCommandLineArgs().Contains(AstronautMeasure.Argument)) gameObject.AddComponent<AstronautMeasure>().Begin(this, Paints, path);
            else gameObject.AddComponent<HopperMeasure>().Begin(this, path);
        }

        protected override void Press(Keyboard keys)
        {
            if (keys.Pressed(Act.Assist)) _pilot.HoverAssist = !_pilot.HoverAssist;
        }

        protected override void DrawInstruments()
        {
            double now = SecondsIn ?? 0;
            Overlay.Left.Show(Flight, "HOPPER", _pilot.HoverAssist ? "ASSIST" : "", true);
            Overlay.Left.Mark(Flight, null);
            Overlay.Left.Fuel(Flight.State.Propellant[0] / _rocket.Stages[0].Propellant, null);
            Overlay.Timeline.Show(_timeline.Read(Flight, null, now), now, "");
            Overlay.Keys((Controls.Lean, "Move"), ($"{Controls.Name(Act.Up)}  {Controls.Name(Act.Down)}", "Up, down"),
                (Controls.Name(Act.Assist), "Assist"), (Controls.Name(Act.TryAgain), "Try again"), (Controls.Name(Act.Leave), "Leave"));
            Overlay.Message(Message(Flight.State.Phase));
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
