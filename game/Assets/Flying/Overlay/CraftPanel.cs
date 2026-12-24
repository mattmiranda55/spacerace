using System;
using System.Collections.Generic;
using SpaceRace.Flight;
using SpaceRace.Menus;
using UnityEngine;
using UnityEngine.UIElements;

namespace SpaceRace.Flying
{
    /// <summary>One craft in a bottom corner: its engines from below, how fast, how high, and how much propellant is left.</summary>
    public sealed class CraftPanel : VisualElement
    {
        private const float Ring = 56;
        /// <summary>Below this height a pilot has to see how fast it slides sideways, in meters.</summary>
        private const double Low = 2_000;

        private readonly Dial _speed, _height;
        private readonly Drawn _engines, _fuel;
        private readonly Label _name = Widgets.Text("", "craft-name"), _tag = Widgets.Text("", "craft-tag");
        private readonly List<(FootSign, string)> _foot = new List<(FootSign, string)>();
        private IReadOnlyList<Bell> _bells = Array.Empty<Bell>();
        private double _throttle, _left;
        private double? _reserve;

        public CraftPanel(bool onTheRight)
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("overlay-side");
            AddToClassList(onTheRight ? "right" : "left");
            float dials = onTheRight ? 0 : 136, engines = onTheRight ? 336 : 0;
            _speed = Dial.Speed(dials);
            _height = Dial.Height("ALTITUDE", dials + 164);
            _engines = new Drawn(DrawEngines);
            _fuel = new Drawn(DrawFuel);
            VisualElement circle = Widgets.Box("engines", _engines), bar = Widgets.Box("fuel", _fuel);
            circle.pickingMode = bar.pickingMode = PickingMode.Ignore;
            circle.style.left = _name.style.left = _tag.style.left = engines;
            bar.style.left = dials + 5;
            Add(circle);
            Add(_speed);
            Add(_height);
            Add(_name);
            Add(_tag);
            Add(bar);
        }

        /// <param name="flight">Where its speed and height come from.</param>
        /// <param name="tag">Who's flying it, or "".</param>
        /// <param name="flown">The player is with this one.</param>
        public void Show(Flight.Flight flight, string name, string tag, bool flown)
        {
            style.display = DisplayStyle.Flex;
            RemoveFromClassList("waiting");
            EnableInClassList("flown", flown);
            Say(name, tag);
            _bells = flight.Bells;
            _throttle = flight.State.EngineOn && flight.Engine != null ? Math.Clamp(flight.State.Throttle, flight.Engine.MinThrottle, 1) : flight.Burning ? 1 : 0;
            _engines.MarkDirtyRepaint();
            ReadDials(flight);
        }

        /// <summary>A stage that's still riding on the one below.</summary>
        public void Wait(Flight.Flight carrier, string name, IReadOnlyList<Bell> bells)
        {
            style.display = DisplayStyle.Flex;
            AddToClassList("waiting");
            RemoveFromClassList("flown");
            Say(name, "");
            _bells = bells;
            _throttle = 0;
            _engines.MarkDirtyRepaint();
            ReadDials(carrier);
            HeightFoot(null, null, null);
            Mark(carrier, null);
            Fuel(1, null);
        }

        public void Hide() => style.display = DisplayStyle.None;

        private void Say(string name, string tag)
        {
            if (_name.text != name) _name.text = name;
            if (_tag.text != tag) _tag.text = tag;
        }

        private void ReadDials(Flight.Flight flight)
        {
            Vec3d speed = flight.SurfaceVelocity, up = CelestialBody.Up(flight.State.Position);
            _speed.ShowSpeed(speed.Length);
            _foot.Clear();
            if (flight.State.Phase == FlightPhase.Flying && !ClassListContains("waiting"))
            {
                double climb = Vec3d.Dot(speed, up);
                bool low = flight.FootAltitude < Low;
                // In orbit it's 0 all the time.
                if (low || Math.Abs(climb) > 1) _foot.Add((climb < 0 ? FootSign.Down : FootSign.Up, Hour(Math.Abs(climb))));
                if (low) _foot.Add((FootSign.Sideways, Hour(speed.Without(up).Length)));
            }
            _speed.Foot(_foot);
        }

        private static string Hour(double metersPerSecond) => (metersPerSecond * 3.6).ToString("N0", System.Globalization.CultureInfo.InvariantCulture);

        /// <summary>The height, with a mark on the dial for one that matters.</summary>
        public void Mark(Flight.Flight flight, double? height) => _height.ShowHeight(Math.Max(flight.FootAltitude, 0), height);

        /// <summary>How high its path goes, how low, and how far from the pad it would come down. Null leaves one out.</summary>
        public void HeightFoot(double? top, double? bottom, double? miss)
        {
            _foot.Clear();
            if (top is double high) _foot.Add((FootSign.Up, Short(high)));
            if (bottom is double low) _foot.Add((FootSign.Down, Short(low)));
            if (miss is double off) _foot.Add((FootSign.Cross, Short(off)));
            _height.Foot(_foot);
        }

        private static string Short(double meters) => meters < 1_000 ? FormattableString.Invariant($"{meters:F0} m")
            : FormattableString.Invariant($"{(meters / 1000).ToString(meters < 100_000 ? "F1" : "N0", System.Globalization.CultureInfo.InvariantCulture)} km");

        /// <param name="left">Share of the propellant, or below 0 for a craft that doesn't carry any.</param>
        /// <param name="reserve">The share to leave in.</param>
        public void Fuel(double left, double? reserve)
        {
            _left = left;
            _reserve = reserve;
            _fuel.MarkDirtyRepaint();
        }

        private void DrawEngines(Painter2D painter, Vector2 size)
        {
            Vector2 middle = size / 2;
            painter.fillColor = new Color(0.016f, 0.047f, 0.07f, 0.45f);
            painter.BeginPath();
            painter.Arc(middle, Ring, 0, 360);
            painter.Fill();
            painter.lineWidth = 4;
            Dial.Arc(painter, middle, Ring, 0, 360, FlightOverlay.Faint);
            if (_throttle > 0) Dial.Arc(painter, middle, Ring, -180, -180 + 360 * (float)_throttle, FlightOverlay.Cream);
            double wide = 0.8;
            foreach (Bell bell in _bells) wide = Math.Max(wide, Math.Sqrt(bell.X * bell.X + bell.Z * bell.Z) + bell.Radius);
            float scale = (Ring - 9) / (float)wide;
            painter.lineWidth = 2;
            foreach (Bell bell in _bells)
            {
                Color color = bell.Lit || bell.Ready ? FlightOverlay.Cream : FlightOverlay.Faint;
                painter.fillColor = painter.strokeColor = color;
                painter.BeginPath();
                painter.Arc(middle + new Vector2((float)bell.X, (float)bell.Z) * scale, Math.Max((float)bell.Radius * scale - 1.5f, 1.5f), 0, 360);
                painter.ClosePath();
                if (bell.Lit) painter.Fill();
                painter.Stroke();
            }
        }

        private void DrawFuel(Painter2D painter, Vector2 size)
        {
            if (_left < 0) return;
            Bar(0, size.x, 6, 7, FlightOverlay.Faint);
            Bar(0, size.x * (float)_left, 6, 7, FlightOverlay.Cream);
            if (_reserve is double part) Bar(size.x * (float)part - 2, 4, 1, 17, MenuLook.Mustard);

            void Bar(float x, float wide, float y, float tall, Color color) => Drawn.Polygon(painter, color,
                new Vector2(x, y), new Vector2(x + wide, y), new Vector2(x + wide, y + tall), new Vector2(x, y + tall));
        }
    }
}
