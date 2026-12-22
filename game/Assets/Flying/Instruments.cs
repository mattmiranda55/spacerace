using System;
using System.Linq;
using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Flying
{
    /// <summary>The words over the picture. Call <see cref="Begin"/> before the rest.</summary>
    public sealed class Instruments
    {
        private GUIStyle? _style;

        /// <summary>Height of a line of text, in pixels.</summary>
        public float Line { get; private set; }

        public void Begin()
        {
            _style ??= new GUIStyle(GUI.skin.label) { richText = false, wordWrap = false };
            Line = Screen.height / 36f;
            _style.fontSize = Mathf.RoundToInt(Line * 0.75f);
        }

        public void Readouts(Flight.Flight flight, string more)
        {
            FlightState state = flight.State;
            Vec3d up = CelestialBody.Up(state.Position), speed = flight.SurfaceVelocity;
            double full = flight.Rocket.Stages[state.Stage].Propellant, left = state.Propellant[state.Stage];
            Text(Line, Line, $"Height  {Distance(Math.Max(flight.FootAltitude, 0))}\n" +
                FormattableString.Invariant($"Speed up  {Vec3d.Dot(speed, up):F1} m/s\n") +
                FormattableString.Invariant($"Speed sideways  {speed.Without(up).Length:F1} m/s\n") +
                FormattableString.Invariant($"Propellant  {left:F0} kg ({left / full * 100:F0}%)\n") + more);
        }

        public void Keys(string keys) => Text(Screen.width - Line * 13, Line, keys);

        public void Message(string message) => Text(Line, Screen.height - Line * 4, message);

        public static string Distance(double meters) => meters < 10_000
            ? FormattableString.Invariant($"{meters:F1} m") : FormattableString.Invariant($"{meters / 1000:F1} km");

        public static string Throttle(Flight.Flight flight) => !flight.State.EngineOn ? "off"
            : FormattableString.Invariant($"{Math.Clamp(flight.State.Throttle, flight.Engine!.MinThrottle, 1) * 100:F0}%");

        /// <summary>How it landed or crashed, or null if it hasn't yet.</summary>
        public static string? Outcome(Flight.Flight flight)
        {
            if (flight.State.Phase == FlightPhase.Flying) return null;
            FlightEvent last = flight.Events.LastOrDefault(e => e.Kind == FlightEventKind.Landed || e.Kind == FlightEventKind.Crashed);
            if (last.Kind == FlightEventKind.Landed) return $"Landed: {last.Detail}.";
            if (last.Kind != FlightEventKind.Crashed) return null;
            LegSpec legs = flight.Rocket.Legs(flight.State.Stage)!;
            return $"Crashed: {last.Detail}.\n" + FormattableString.Invariant(
                $"The legs take {legs.MaxDescentSpeed:F0} m/s down, {SpaceRace.Flight.Flight.MaxLandingDrift:F0} m/s sideways and {SpaceRace.Flight.Flight.MaxLandingTilt / Constants.Degree:F0} deg of tilt.");
        }

        public void Text(float x, float y, string text) => Text(x, y, text, Color.white);

        public void Text(float x, float y, string text, Color color)
        {
            _style!.normal.textColor = new Color(0, 0, 0, color.a);
            GUI.Label(new Rect(x + 2, y + 2, Screen.width, Screen.height), text, _style);
            _style.normal.textColor = color;
            GUI.Label(new Rect(x, y, Screen.width, Screen.height), text, _style);
        }
    }
}
