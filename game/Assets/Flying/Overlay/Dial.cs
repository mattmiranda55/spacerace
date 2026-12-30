using System;
using System.Collections.Generic;
using SpaceRace.Menus;
using UnityEngine;
using UnityEngine.UIElements;

namespace SpaceRace.Flying
{
    /// <summary>A small sign in front of a number under a dial.</summary>
    public enum FootSign { Up, Down, Sideways, Cross }

    /// <summary>A round scale with a number in the middle. The scale changes by itself to suit the number.</summary>
    public sealed class Dial : VisualElement
    {
        private const float Radius = 70, Thick = 6;
        /// <summary>Degrees either side of the top.</summary>
        private const float Sweep = 135;
        /// <summary>The number has to fall this far below a smaller scale before the dial goes back to it.</summary>
        private const double StepDownAt = 0.85;
        /// <summary>Share of the way to a new scale it goes each time it's drawn.</summary>
        private const double Ease = 0.2;

        private static readonly double[] Speeds = { 500, 2_000, 10_000, 50_000 }, Heights = { 1_000, 10_000, 150_000, 1_000_000, 10_000_000, 100_000_000 },
            SlowSpeeds = { 5, 20, 100, 500, 50_000 }, Aways = { 20, 100, 1_000, 10_000, 100_000, 10_000_000 };

        private readonly double[] _scales;
        private readonly Figures _value = new Figures(37, "dial-value");
        private readonly Label _unit = Widgets.Text("", "dial-unit");
        private readonly VisualElement _foot = Widgets.Box("dial-foot");
        private readonly Drawn _picture;
        private int _scale;
        private double _top, _reading;
        private double? _mark;

        private Dial(string name, string unit, double[] scales, float left)
        {
            _scales = scales;
            _top = scales[0];
            pickingMode = PickingMode.Ignore;
            AddToClassList("dial");
            style.left = left;
            _picture = new Drawn(Draw);
            _unit.text = unit;
            _foot.pickingMode = PickingMode.Ignore;
            Add(_picture);
            Add(Widgets.Text(name, "dial-name"));
            Add(_value);
            Add(_unit);
            Add(_foot);
        }

        public static Dial Speed(float left) => new Dial("SPEED", "KM/H", Speeds, left);
        /// <summary>For someone with a jet pack.</summary>
        public static Dial Slow(float left) => new Dial("SPEED", "KM/H", SlowSpeeds, left);
        public static Dial Away(string name, float left) => new Dial(name, "M", Aways, left);
        public static Dial Height(string name, float left) => new Dial(name, "KM", Heights, left);

        /// <param name="metersPerSecond">Shown in km/h.</param>
        public void ShowSpeed(double metersPerSecond)
        {
            double speed = metersPerSecond * 3.6;
            _value.Show(speed.ToString(_scales == SlowSpeeds && speed < 9.95 ? "F1" : "N0", System.Globalization.CultureInfo.InvariantCulture));
            Turn(speed, null);
        }

        /// <param name="mark">A height worth watching for, in meters. It only shows when it's on the scale.</param>
        public void ShowHeight(double meters, double? mark)
        {
            bool near = meters < 9_999.5;
            _value.Show(near ? meters.ToString(_scales == Aways && meters < 9.95 ? "F1" : "N0", System.Globalization.CultureInfo.InvariantCulture)
                : (meters / 1000).ToString(meters < 999_950 ? "F1" : "N0", System.Globalization.CultureInfo.InvariantCulture));
            string unit = near ? "M" : "KM";
            if (_unit.text != unit) _unit.text = unit;
            Turn(meters, mark);
        }

        private void Turn(double reading, double? mark)
        {
            while (_scale < _scales.Length - 1 && reading > _scales[_scale]) _scale++;
            while (_scale > 0 && reading < _scales[_scale - 1] * StepDownAt) _scale--;
            _top *= Math.Pow(_scales[_scale] / _top, Ease);
            _reading = reading;
            _mark = mark;
            _picture.MarkDirtyRepaint();
        }

        /// <summary>Numbers in the gap at the bottom.</summary>
        public void Foot(List<(FootSign sign, string text)> numbers)
        {
            while (_foot.childCount < numbers.Count * 2)
            {
                var sign = new FootPicture();
                _foot.Add(sign);
                _foot.Add(Widgets.Text("", "foot-text"));
            }
            for (int i = 0; i < _foot.childCount / 2; i++)
            {
                var sign = (FootPicture)_foot[i * 2];
                var text = (Label)_foot[i * 2 + 1];
                sign.style.display = text.style.display = i < numbers.Count ? DisplayStyle.Flex : DisplayStyle.None;
                if (i >= numbers.Count) continue;
                sign.Show(numbers[i].sign);
                if (text.text != numbers[i].text) text.text = numbers[i].text;
            }
        }

        private void Draw(Painter2D painter, Vector2 size)
        {
            Vector2 middle = size / 2;
            painter.lineWidth = Thick;
            Arc(painter, middle, Radius, -Sweep, Sweep, FlightOverlay.Faint);
            float part = Mathf.Clamp01((float)(_reading / _top));
            if (part > 0.002f) Arc(painter, middle, Radius, -Sweep, -Sweep + 2 * Sweep * part, FlightOverlay.Cream);
            if (!(_mark is double mark) || mark > _top) return;
            float at = -Sweep + 2 * Sweep * (float)(mark / _top);
            painter.lineWidth = 5;
            painter.strokeColor = MenuLook.Mustard;
            painter.BeginPath();
            painter.MoveTo(FlightOverlay.Around(middle, Radius - 9, at));
            painter.LineTo(FlightOverlay.Around(middle, Radius + 7, at));
            painter.Stroke();
        }

        /// <summary>Degrees go clockwise from the top.</summary>
        public static void Arc(Painter2D painter, Vector2 middle, float radius, float from, float to, Color color)
        {
            painter.strokeColor = color;
            painter.BeginPath();
            painter.Arc(middle, radius, from - 90, to - 90);
            painter.Stroke();
        }

        private sealed class FootPicture : VisualElement
        {
            private FootSign _sign;

            public FootPicture()
            {
                pickingMode = PickingMode.Ignore;
                AddToClassList("foot-sign");
                generateVisualContent += context => Draw(context.painter2D);
            }

            public void Show(FootSign sign)
            {
                if (_sign == sign) return;
                _sign = sign;
                MarkDirtyRepaint();
            }

            private void Draw(Painter2D painter)
            {
                switch (_sign)
                {
                    case FootSign.Up: Drawn.Polygon(painter, MenuLook.Mustard, new Vector2(6, 1), new Vector2(12, 11), new Vector2(0, 11)); break;
                    case FootSign.Down: Drawn.Polygon(painter, MenuLook.Mustard, new Vector2(6, 11), new Vector2(12, 1), new Vector2(0, 1)); break;
                    case FootSign.Sideways: Drawn.Polygon(painter, MenuLook.Mustard, new Vector2(11, 6), new Vector2(1, 12), new Vector2(1, 0)); break;
                    default:
                        painter.strokeColor = MenuLook.Mustard;
                        painter.lineWidth = 3;
                        painter.BeginPath();
                        painter.MoveTo(new Vector2(1, 1));
                        painter.LineTo(new Vector2(11, 11));
                        painter.MoveTo(new Vector2(11, 1));
                        painter.LineTo(new Vector2(1, 11));
                        painter.Stroke();
                        break;
                }
            }
        }
    }
}
