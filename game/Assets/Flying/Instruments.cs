using System;
using System.Linq;
using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Flying
{
    /// <summary>The readouts over the picture.</summary>
    public sealed class Instruments
    {
        private const string Keys =
            "W A S D  move\nSpace / Ctrl  up / down\nH  hover assist on or off\nR  try again\nMouse  look, scroll to zoom\nEsc  free the mouse";

        private readonly HandPilot _pilot;
        private GUIStyle? _style;

        public Instruments(HandPilot pilot) { _pilot = pilot; }

        public void Draw(Flight.Flight flight)
        {
            if (Event.current.type != EventType.Repaint) return;
            _style ??= new GUIStyle(GUI.skin.label) { richText = false };
            float line = Screen.height / 36f;
            _style.fontSize = Mathf.RoundToInt(line * 0.75f);

            FlightState state = flight.State;
            Vec3d up = CelestialBody.Up(state.Position), speed = flight.SurfaceVelocity;
            double full = flight.Rocket.Stages[state.Stage].Propellant, left = state.Propellant[state.Stage];
            string engine = !state.EngineOn ? "off"
                : FormattableString.Invariant($"{Math.Clamp(state.Throttle, flight.Engine!.MinThrottle, 1) * 100:F0}%");
            Text(line, line, FormattableString.Invariant($"Height  {Math.Max(flight.FootAltitude, 0):F1} m\n") +
                FormattableString.Invariant($"Speed up  {Vec3d.Dot(speed, up):F1} m/s\n") +
                FormattableString.Invariant($"Speed sideways  {speed.Without(up).Length:F1} m/s\n") +
                FormattableString.Invariant($"Propellant  {left:F0} kg ({left / full * 100:F0}%)\n") +
                $"Engine  {engine}\n" +
                $"Hover assist  {(_pilot.HoverAssist ? "on" : "off")}");
            Text(Screen.width - line * 13, line, Keys);
            Text(line, Screen.height - line * 4, Outcome(flight));
        }

        private static string Outcome(Flight.Flight flight)
        {
            if (flight.State.Phase == FlightPhase.Flying) return "";
            FlightEvent last = flight.Events.LastOrDefault(e => e.Kind == FlightEventKind.Landed || e.Kind == FlightEventKind.Crashed);
            if (last.Kind == FlightEventKind.Landed) return $"Landed: {last.Detail}. Hold Space to fly again.";
            if (last.Kind != FlightEventKind.Crashed) return "Hold Space to lift off.";
            LegSpec legs = flight.Rocket.Legs(flight.State.Stage)!;
            return $"Crashed: {last.Detail}.\n" + FormattableString.Invariant(
                $"The legs take {legs.MaxDescentSpeed:F0} m/s down, {SpaceRace.Flight.Flight.MaxLandingDrift:F0} m/s sideways and {SpaceRace.Flight.Flight.MaxLandingTilt / Constants.Degree:F0} deg of tilt. Press R to try again.");
        }

        private void Text(float x, float y, string text)
        {
            var place = new Rect(x, y, Screen.width, Screen.height);
            _style!.normal.textColor = Color.black;
            GUI.Label(new Rect(x + 2, y + 2, place.width, place.height), text, _style);
            _style.normal.textColor = Color.white;
            GUI.Label(place, text, _style);
        }
    }
}
