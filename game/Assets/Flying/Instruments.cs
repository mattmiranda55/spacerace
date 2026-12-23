using System;
using System.Collections.Generic;
using System.Linq;
using SpaceRace.Flight;
using SpaceRace.Menus;
using UnityEngine;

namespace SpaceRace.Flying
{
    /// <summary>
    /// The words over the picture. Call <see cref="Begin"/> before the rest. What's written stays up until
    /// <see cref="Clear"/>, and <see cref="Show"/> draws it.
    /// </summary>
    public sealed class Instruments
    {
        private GUIStyle? _style;
        private readonly List<(Rect where, string text)> _texts = new List<(Rect, string)>();
        private readonly List<(Rect where, Color color)> _boxes = new List<(Rect, Color)>();

        /// <summary>Height of a line of text, in pixels.</summary>
        public float Line { get; private set; }

        public void Begin()
        {
            _style ??= new GUIStyle(GUI.skin.label) { richText = false, wordWrap = false };
            Line = Screen.height / 36f;
            _style.fontSize = Mathf.RoundToInt(Line * 0.75f);
        }

        public void Clear()
        {
            _texts.Clear();
            _boxes.Clear();
        }

        public void Show()
        {
            foreach (var (where, color) in _boxes)
            {
                GUI.color = color;
                GUI.DrawTexture(where, Texture2D.whiteTexture);
            }
            GUI.color = Color.white;
            foreach (var (where, text) in _texts) DrawText(where.x, where.y, text, Color.white);
        }

        /// <summary>Gives back how far down the screen it got.</summary>
        public float Readouts(Flight.Flight flight, string more)
        {
            FlightState state = flight.State;
            return Readouts(flight, state.Propellant[state.Stage], flight.Rocket.Stages[state.Stage].Propellant, more);
        }

        /// <param name="left">Kilograms of propellant, and how much there was when it was full.</param>
        public float Readouts(Flight.Flight flight, double left, double full, string more)
        {
            Vec3d up = CelestialBody.Up(flight.State.Position), speed = flight.SurfaceVelocity;
            string propellant = full == 0 ? "" : FormattableString.Invariant($"Propellant  {left:F0} kg ({left / full * 100:F0}%)\n");
            string all = $"Height  {Distance(Math.Max(flight.FootAltitude, 0))}\n" +
                FormattableString.Invariant($"Speed up  {Vec3d.Dot(speed, up):F1} m/s\n") +
                FormattableString.Invariant($"Speed sideways  {speed.Without(up).Length:F1} m/s\n") +
                propellant + more;
            Text(Line, Line, all);
            return Line + _style!.CalcSize(new GUIContent(all)).y;
        }

        /// <summary>The pause screen lists them too, for players who turn this off.</summary>
        public void Keys(string keys)
        {
            if (Settings.Hints.On) Text(Screen.width - Line * 13, Line, keys);
        }

        public void Message(string message) => Text(Line, Screen.height - Line * (4 + message.Count(c => c == '\n')), message);

        /// <summary>How full something is, with a line across it at a part that matters.</summary>
        public void Bar(float x, float y, double part, double mark, string name)
        {
            float width = Line * 9, height = Line * 0.5f;
            Fill(x, width, new Color(0, 0, 0, 0.5f));
            Fill(x, width * (float)part, Color.white);
            Fill(x + width * (float)mark - 1, 3, new Color(1, 0.6f, 0.1f));
            Text(x + width + Line * 0.5f, y - Line * 0.3f, name);

            void Fill(float from, float wide, Color color) => _boxes.Add((new Rect(from, y, wide, height), color));
        }

        public static string Distance(double meters) => meters < 10_000
            ? FormattableString.Invariant($"{meters:F1} m") : FormattableString.Invariant($"{meters / 1000:F1} km");

        public static string Dollars(double dollars) => (dollars < 0 ? "-$" : "$") + Math.Abs(dollars).ToString("N0", System.Globalization.CultureInfo.InvariantCulture);

        public static string Throttle(Flight.Flight flight) => !flight.State.EngineOn ? "off"
            : FormattableString.Invariant($"{Math.Clamp(flight.State.Throttle, flight.Engine!.MinThrottle, 1) * 100:F0}%");

        /// <summary>How it landed or crashed, or null if it hasn't yet.</summary>
        public static string? Outcome(Flight.Flight flight)
        {
            if (flight.State.Phase == FlightPhase.Flying) return null;
            FlightEvent last = flight.Events.LastOrDefault(e => e.Kind == FlightEventKind.Landed || e.Kind == FlightEventKind.Crashed);
            if (last.Kind == FlightEventKind.Landed) return $"Landed: {last.Detail}.";
            if (last.Kind != FlightEventKind.Crashed) return null;
            LegSpec? legs = flight.Legs;
            return $"Crashed: {last.Detail}." + (legs == null ? "" : "\n" + FormattableString.Invariant(
                $"The legs take {legs.MaxDescentSpeed:F0} m/s down, {SpaceRace.Flight.Flight.MaxLandingDrift:F0} m/s sideways and {SpaceRace.Flight.Flight.MaxLandingTilt / Constants.Degree:F0} deg of tilt."));
        }

        private void Text(float x, float y, string text) => _texts.Add((new Rect(x, y, Screen.width, Screen.height), text));

        /// <summary>Draws text for this frame only.</summary>
        public void DrawText(float x, float y, string text, Color color)
        {
            _style!.normal.textColor = new Color(0, 0, 0, color.a);
            GUI.Label(new Rect(x + 2, y + 2, Screen.width, Screen.height), text, _style);
            _style.normal.textColor = color;
            GUI.Label(new Rect(x, y, Screen.width, Screen.height), text, _style);
        }
    }
}
