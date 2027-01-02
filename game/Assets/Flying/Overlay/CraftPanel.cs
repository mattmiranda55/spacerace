using System;
using System.Collections.Generic;
using SpaceRace.Flight;
using SpaceRace.Menus;
using UnityEngine;
using UnityEngine.UIElements;

namespace SpaceRace.Flying
{
    /// <summary>One craft in a bottom corner: its throttle, its engines from below, how fast, how high, and how much propellant is left.</summary>
    public sealed class CraftPanel : VisualElement
    {
        private const float Ring = 55, Thick = 7;
        /// <summary>Below this height a pilot has to see how fast it slides sideways, in meters.</summary>
        private const double Low = 2_000;

        private readonly Dial _speed, _height;
        private readonly Drawn _engines, _lever;
        private readonly VisualElement _circle, _slot;
        private readonly Label _name = Widgets.Text("", "craft-name"), _tag = Widgets.Text("", "craft-tag");
        private readonly List<(FootSign, string)> _foot = new List<(FootSign, string)>();
        private IReadOnlyList<Bell> _bells = Array.Empty<Bell>();
        private double _throttle, _left;
        private double? _reserve;

        /// <param name="to">For something that moves slowly next to something bigger: what the second dial counts to. "" for a craft on its own.</param>
        public CraftPanel(bool onTheRight, string to = "")
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("overlay-side");
            AddToClassList(onTheRight ? "right" : "left");
            float dials = onTheRight ? 0 : 158, engines = onTheRight ? 336 : 22, lever = onTheRight ? 464 : 0;
            _speed = to != "" ? Dial.Slow(dials) : Dial.Speed(dials);
            _height = to != "" ? Dial.Away(to, dials + 164) : Dial.Height("ALTITUDE", dials + 164);
            _engines = new Drawn(DrawEngines);
            _lever = new Drawn(DrawLever);
            _circle = Widgets.Box("engines", _engines);
            _slot = Widgets.Box("throttle", _lever);
            _circle.pickingMode = _slot.pickingMode = PickingMode.Ignore;
            _slot.style.left = lever;
            _circle.style.left = _name.style.left = _tag.style.left = engines;
            Add(_slot);
            Add(_circle);
            Add(_speed);
            Add(_height);
            Add(_name);
            Add(_tag);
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
            ShowEngines(flight.Bells, flight.State.EngineOn && flight.Engine != null ? Math.Clamp(flight.State.Throttle, flight.Engine.MinThrottle, 1) : flight.Burning ? 1 : 0);
            ReadDials(flight);
        }

        /// <summary>Someone with jets of their own: how fast they go past the ship, how far it is back to the door, and how much gas they have left.</summary>
        /// <param name="walker">Null while they hold on to the ship.</param>
        public void Show(Spacewalker? walker, double speed, JetPack jets, string name, double away)
        {
            style.display = DisplayStyle.Flex;
            AddToClassList("flown");
            Say(name, walker is { Assist: true } ? "ASSIST" : "");
            _slot.style.display = DisplayStyle.None;
            _speed.ShowSpeed(speed);
            _height.ShowHeight(away, null);
            Fuel(jets.Left, null);
        }

        /// <summary>A robot arm: how fast its hand goes, and how far it is from what it's for.</summary>
        public void Show(double speed, double away, string name, string tag)
        {
            style.display = DisplayStyle.Flex;
            AddToClassList("flown");
            Say(name, tag);
            _slot.style.display = _circle.style.display = DisplayStyle.None;
            _speed.ShowSpeed(speed);
            _height.ShowHeight(away, null);
        }

        private Vector2? _port, _goes;
        private bool _lined;

        /// <summary>Something next to a station: how fast it goes past it, how far its ring is from the port, and where the port is, looking along the nose.</summary>
        /// <param name="up">The way that's up on screen, along the rocket's own axes. It's across the nose.</param>
        public void Show(Dock dock, Flight.Flight visitor, string name, string tag, Vec3d up)
        {
            style.display = DisplayStyle.Flex;
            AddToClassList("flown");
            Say(name, tag);
            _slot.style.display = DisplayStyle.None;
            _bells = Array.Empty<Bell>();
            _speed.ShowSpeed(dock.Free ? dock.Drift.Length : 0);
            _height.ShowHeight(dock.Free ? dock.Distance : 0, null);
            Vec3d side = Vec3d.Cross(Vec3d.UnitY, up);
            Vector2 Seen(Vec3d way)
            {
                Vec3d own = visitor.State.Attitude.InverseRotate(dock.Held.Rotate(way));
                return new Vector2((float)Vec3d.Dot(own, side), -(float)Vec3d.Dot(own, up));
            }
            _port = Seen(-dock.Place);
            _goes = Seen(-dock.Drift);
            // From the far side of the station it can be straight behind.
            _lined = dock.Place.Y < Dock.SticksOut && _port.Value.magnitude < Dock.MostOff && dock.Tilt < Dock.MostTilt && Math.Abs(dock.Rolled) < Dock.MostTilt;
            Fuel(visitor.JetPropellant / visitor.JetTank, null);
        }

        /// <summary>The port as seen along the nose: a cross in the middle to get it on, and a line for where it's going. Close by it moves faster, so small errors show.</summary>
        private void DrawPort(Painter2D painter, Vector2 middle)
        {
            const float most = Ring - 14, knob = 6;
            Vector2 Placed(Vector2 off) => off.normalized * most * (1 - Mathf.Exp(-off.magnitude * 0.9f));
            painter.strokeColor = FlightOverlay.Faint;
            painter.lineWidth = 2;
            painter.BeginPath();
            painter.MoveTo(middle + Vector2.left * most);
            painter.LineTo(middle + Vector2.right * most);
            painter.MoveTo(middle + Vector2.up * most);
            painter.LineTo(middle + Vector2.down * most);
            painter.Stroke();
            // As far off as the ring can still catch it.
            Dial.Arc(painter, middle, Placed(Vector2.right * (float)Dock.MostOff).x + knob, 0, 360, FlightOverlay.Cream);
            Vector2 at = middle + Placed(_port!.Value), then = middle + Placed(_port.Value + _goes!.Value * 8);
            painter.strokeColor = painter.fillColor = _lined ? FlightOverlay.Cream : MenuLook.Mustard;
            painter.lineWidth = 3;
            painter.BeginPath();
            painter.MoveTo(at);
            painter.LineTo(then);
            painter.Stroke();
            painter.BeginPath();
            painter.Arc(at, knob, 0, 360);
            painter.Fill();
        }

        /// <summary>A stage that's still riding on the one below.</summary>
        public void Wait(Flight.Flight carrier, string name, IReadOnlyList<Bell> bells)
        {
            style.display = DisplayStyle.Flex;
            AddToClassList("waiting");
            RemoveFromClassList("flown");
            Say(name, "");
            ShowEngines(bells, 0);
            ReadDials(carrier);
            HeightFoot(null, null, null);
            Mark(carrier, null);
            Fuel(1, null);
        }

        /// <summary>Nothing at all for a craft without engines, like a satellite.</summary>
        private void ShowEngines(IReadOnlyList<Bell> bells, double throttle)
        {
            _bells = bells;
            _throttle = throttle;
            _circle.style.display = _slot.style.display = bells.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            _lever.MarkDirtyRepaint();
            _engines.MarkDirtyRepaint();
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
            _engines.MarkDirtyRepaint();
        }

        /// <summary>Goes up and down like the keys do. Mustard marks where it stands.</summary>
        private void DrawLever(Painter2D painter, Vector2 size)
        {
            const float knob = 5;
            float middle = size.x / 2, bottom = size.y - knob / 2, at = Mathf.Lerp(bottom, knob / 2, (float)_throttle);
            Line(FlightOverlay.Faint, 8, new Vector2(middle, bottom), new Vector2(middle, knob / 2));
            if (_throttle > 0) Line(FlightOverlay.Cream, 8, new Vector2(middle, bottom), new Vector2(middle, at));
            Line(MenuLook.Mustard, knob, new Vector2(0, at), new Vector2(size.x, at));

            void Line(Color color, float wide, Vector2 from, Vector2 to)
            {
                painter.strokeColor = color;
                painter.lineWidth = wide;
                painter.BeginPath();
                painter.MoveTo(from);
                painter.LineTo(to);
                painter.Stroke();
            }
        }

        private void DrawEngines(Painter2D painter, Vector2 size)
        {
            Vector2 middle = size / 2;
            painter.fillColor = new Color(0.016f, 0.047f, 0.07f, 0.45f);
            painter.BeginPath();
            painter.Arc(middle, Ring, 0, 360);
            painter.Fill();
            DrawFuel(painter, middle);
            if (_port != null) DrawPort(painter, middle);
            double wide = 0.8;
            foreach (Bell bell in _bells) wide = Math.Max(wide, Math.Sqrt(bell.X * bell.X + bell.Z * bell.Z) + bell.Radius);
            float scale = (Ring - 10) / (float)wide;
            painter.lineWidth = 2;
            foreach (Bell bell in _bells)
            {
                Color color = bell.Lit || bell.Ready ? FlightOverlay.Cream : FlightOverlay.Faint;
                painter.fillColor = painter.strokeColor = color;
                Vector2 at = middle + new Vector2((float)bell.X, (float)bell.Z) * scale;
                float radius = Math.Max((float)bell.Radius * scale - 1.5f, 1.5f);
                painter.BeginPath();
                painter.Arc(at, radius, 0, 360);
                painter.ClosePath();
                if (bell.Lit) painter.Fill();
                painter.Stroke();
            }
        }

        /// <summary>A ring around the engines that empties back to the top.</summary>
        private void DrawFuel(Painter2D painter, Vector2 middle)
        {
            painter.lineWidth = Thick;
            Dial.Arc(painter, middle, Ring, 0, 360, FlightOverlay.Faint);
            if (_left > 0.002) Dial.Arc(painter, middle, Ring, 0, 360 * (float)Math.Min(_left, 1), FlightOverlay.Cream);
            if (!(_reserve is double part)) return;
            painter.lineWidth = 5;
            painter.strokeColor = MenuLook.Mustard;
            painter.BeginPath();
            painter.MoveTo(FlightOverlay.Around(middle, Ring - 7, 360 * (float)part));
            painter.LineTo(FlightOverlay.Around(middle, Ring + 7, 360 * (float)part));
            painter.Stroke();
        }
    }
}
