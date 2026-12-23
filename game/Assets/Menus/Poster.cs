using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace SpaceRace.Menus
{
    /// <summary>A travel poster of the launch site, drawn flat. A rocket flies along its path as things load.</summary>
    public sealed class Poster : VisualElement
    {
        private static readonly Vector2 Frame = new Vector2(1600, 900);
        private static readonly Vector2 Start = new Vector2(610, 690), Bend = new Vector2(700, 250), End = new Vector2(1400, 120);
        /// <summary>How many would fit along the whole path.</summary>
        private const int Dots = 58;
        /// <summary>Clear of the rocket's nose.</summary>
        private const float DotsFrom = 0.12f;

        private static readonly Color Sky1 = MenuLook.Teal, Sky2 = new Color32(0x17, 0x60, 0x6b, 255), Sky3 = new Color32(0x4f, 0xa5, 0xa8, 255),
            Sky4 = new Color32(0x9b, 0xd3, 0xcd, 255), Dune = new Color32(0xe9, 0xc4, 0x8d, 255), NearDune = new Color32(0xd3, 0x9f, 0x62, 255);

        private static readonly Vector3[] Stars =
        {
            new Vector3(120, 90, 3), new Vector3(420, 60, 4), new Vector3(690, 110, 3), new Vector3(930, 50, 4),
            new Vector3(1190, 140, 3), new Vector3(1510, 210, 4), new Vector3(560, 160, 3),
        };

        /// <summary>The rocket's right side, from the tip of its nose down to its tail.</summary>
        private static readonly Vector2[] Side = Curve(new Vector2(0, -92), new Vector2(26, -60), new Vector2(24, -10), new Vector2(20, 58));

        private readonly VisualElement[] _trail = new VisualElement[Dots], _dots = new VisualElement[Dots];
        private readonly VisualElement _rocket;
        private float _flown;

        public Poster()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("drawn");
            Add(new Drawn((painter, size) => DrawPlace(new Pen(painter, size))));
            for (int i = 0; i < Dots; i++)
            {
                // Each piece of trail also covers half of the one before, so no seams show.
                float from = (float)i / Dots, to = (float)(i + 1) / Dots, early = Mathf.Max(0, i - 0.5f) / Dots;
                Add(_trail[i] = new Drawn((painter, size) => DrawTrail(new Pen(painter, size), early, to)));
                Add(_dots[i] = new Drawn((painter, size) => new Pen(painter, size).Disc(Color.white, OnPath(from).x, OnPath(from).y, 3)));
            }
            Add(_rocket = new Drawn((painter, size) => DrawRocket(new Pen(painter, size))) { usageHints = UsageHints.DynamicTransform });
            RegisterCallback<GeometryChangedEvent>(_ => Arrange());
        }

        /// <summary>How far along its path the rocket is, from 0 to 1.</summary>
        public float Flown
        {
            get => _flown;
            set
            {
                _flown = value;
                Arrange();
            }
        }

        /// <summary>Every shape is drawn once and only moved, shown or hidden here. Shapes redrawn every frame flicker when frames come fast.</summary>
        private void Arrange()
        {
            for (int i = 0; i < Dots; i++)
            {
                _trail[i].style.opacity = i + 1 <= _flown * Dots ? 1 : 0;
                _dots[i].style.opacity = i >= (_flown + DotsFrom) * Dots ? 1 : 0;
            }
            Vector2 size = contentRect.size, start = OnScreen(size, Start), way = 2 * (1 - _flown) * (Bend - Start) + 2 * _flown * (End - Bend), moved = OnScreen(size, OnPath(_flown)) - start;
            _rocket.style.transformOrigin = new TransformOrigin(start.x, start.y);
            _rocket.style.translate = new Translate(moved.x, moved.y);
            _rocket.style.rotate = new Rotate(Angle.Radians(Mathf.Atan2(way.x, -way.y)));
        }

        /// <summary>Where the rocket is, in parts of the poster's width and height from the top left.</summary>
        public Vector2 Rocket => OnPath(_flown) / Frame;

        private static float Scale(Vector2 size) => Mathf.Max(size.x / Frame.x, size.y / Frame.y);
        private static Vector2 OnScreen(Vector2 size, Vector2 point) => (size - Frame * Scale(size)) / 2 + point * Scale(size);

        /// <summary>Draws in the poster's own units, cropped to fill whatever shape the screen is.</summary>
        private sealed class Pen
        {
            public readonly Painter2D Painter;
            private readonly Vector2 _size;
            private Vector2 _from = Vector2.zero;
            private float _larger = 1;

            public Pen(Painter2D painter, Vector2 size)
            {
                Painter = painter;
                _size = size;
            }

            /// <summary>Puts the zero point somewhere else.</summary>
            public void MoveTo(Vector2 from, float larger = 1) { _from = from; _larger = larger; }

            public Vector2 At(float x, float y) => OnScreen(_size, _from + new Vector2(x, y) * _larger);

            public float Long(float length) => length * _larger * Scale(_size);

            public void Shape(Color color, params Vector2[] corners) => Drawn.Polygon(Painter, color, Array.ConvertAll(corners, c => At(c.x, c.y)));

            public void Band(Color color, float left, float top, float right, float bottom) =>
                Shape(color, new Vector2(left, top), new Vector2(right, top), new Vector2(right, bottom), new Vector2(left, bottom));

            public void Disc(Color color, float x, float y, float radius)
            {
                Painter.fillColor = color;
                Painter.BeginPath();
                Painter.Arc(At(x, y), Long(radius), 0f, 360f);
                Painter.Fill();
            }

            /// <summary>Curves through sets of two bends and an end, six numbers each.</summary>
            public void Curves(Color color, float x, float y, float[] curves, params Vector2[] corners)
            {
                Painter.fillColor = color;
                Painter.BeginPath();
                Painter.MoveTo(At(x, y));
                for (int i = 0; i < curves.Length; i += 6)
                    Painter.BezierCurveTo(At(curves[i], curves[i + 1]), At(curves[i + 2], curves[i + 3]), At(curves[i + 4], curves[i + 5]));
                foreach (Vector2 corner in corners) Painter.LineTo(At(corner.x, corner.y));
                Painter.ClosePath();
                Painter.Fill();
            }
        }

        private static void DrawPlace(Pen pen)
        {
            pen.Band(Sky1, 0, 0, 1600, 900);
            pen.Band(Sky2, 0, 190, 1600, 900);
            pen.Band(Sky3, 0, 350, 1600, 900);
            pen.Band(Sky4, 0, 490, 1600, 900);
            foreach (Vector3 star in Stars) pen.Disc(Color.white, star.x, star.y, star.z);
            pen.Disc(MenuLook.Mustard, 1130, 600, 210);
            pen.Band(Sky2, 0, 612, 1600, 900);
            pen.Band(MenuLook.Mustard, 950, 632, 1310, 644);
            pen.Band(MenuLook.Mustard, 1000, 660, 1260, 672);
            pen.Band(MenuLook.Mustard, 1060, 688, 1200, 700);

            pen.MoveTo(new Vector2(300, 700));
            DrawLighthouse(pen);
            pen.MoveTo(Vector2.zero);
            pen.Disc(MenuLook.Mustard, End.x, End.y, 13);

            var down = new[] { new Vector2(1600, 900), new Vector2(0, 900) };
            pen.Curves(Dune, 0, 760, new[] { 200f, 690, 420, 720, 640, 694, 880, 668, 1100, 740, 1600, 700 }, down);
            pen.Curves(NearDune, 0, 830, new[] { 300f, 770, 620, 800, 900, 780, 1180, 760, 1400, 800, 1600, 770 }, down);
        }

        private static void DrawLighthouse(Pen pen)
        {
            var tower = new[] { new Vector2(-34, -420), new Vector2(34, -420), new Vector2(54, 0), new Vector2(-54, 0) };
            pen.Shape(Color.white, tower);
            for (int i = 0; i < 6; i++)
            {
                float y = -430 + i * 96;
                pen.Shape(MenuLook.Teal, Inside(tower, new[] { new Vector2(-70, y), new Vector2(70, y - 74), new Vector2(70, y - 28), new Vector2(-70, y + 46) }));
            }
            pen.Band(MenuLook.Teal, -48, -438, 48, -418);
            pen.Band(MenuLook.Mustard, -26, -486, 26, -438);
            pen.Shape(MenuLook.Orange, new Vector2(-36, -486), new Vector2(36, -486), new Vector2(0, -524));
            pen.Band(MenuLook.Orange, -68, 0, 68, 60);
        }

        /// <summary>The part of a shape that's inside another. Both go clockwise on screen and have no dents.</summary>
        private static Vector2[] Inside(Vector2[] edge, Vector2[] shape)
        {
            var kept = new List<Vector2>(shape);
            for (int i = 0; i < edge.Length; i++)
            {
                Vector2 from = edge[i], along = edge[(i + 1) % edge.Length] - from;
                float Side(Vector2 p) => along.x * (p.y - from.y) - along.y * (p.x - from.x);
                List<Vector2> before = kept;
                kept = new List<Vector2>();
                for (int j = 0; j < before.Count; j++)
                {
                    Vector2 a = before[j], b = before[(j + 1) % before.Count];
                    float sideA = Side(a), sideB = Side(b);
                    if (sideA >= 0) kept.Add(a);
                    if (sideA >= 0 != sideB >= 0) kept.Add(Vector2.Lerp(a, b, sideA / (sideA - sideB)));
                }
            }
            return kept.ToArray();
        }

        private static Vector2 OnPath(float t) => (1 - t) * (1 - t) * Start + 2 * t * (1 - t) * Bend + t * t * End;

        private static void DrawTrail(Pen pen, float from, float to)
        {
            Painter2D painter = pen.Painter;
            painter.strokeColor = Color.white;
            painter.lineWidth = pen.Long(16);
            painter.lineCap = LineCap.Round;
            painter.lineJoin = LineJoin.Round;
            painter.BeginPath();
            painter.MoveTo(pen.At(OnPath(from).x, OnPath(from).y));
            for (int i = 1; i <= 4; i++)
            {
                Vector2 next = OnPath(Mathf.Lerp(from, to, i / 4f));
                painter.LineTo(pen.At(next.x, next.y));
            }
            painter.Stroke();
        }

        /// <summary>Points up, at the start of its path.</summary>
        private static void DrawRocket(Pen pen)
        {
            pen.MoveTo(Start, 1.25f);
            pen.Shape(MenuLook.Orange, new Vector2(-20, 34), new Vector2(-40, 66), new Vector2(40, 66), new Vector2(20, 34));
            pen.Shape(Color.white, Section(6.5f, 58));
            pen.Shape(MenuLook.Teal, Section(-8.5f, 7));
            pen.Shape(Color.white, Section(-36.5f, -8));
            pen.Shape(MenuLook.Orange, Section(-92, -36));
        }

        /// <summary>The slice of the rocket's body between two heights. Slices hardly overlap, so none shows along the edge of another.</summary>
        private static Vector2[] Section(float top, float bottom)
        {
            var right = new List<Vector2> { new Vector2(HalfWidth(top), top) };
            foreach (Vector2 point in Side)
                if (point.y > top && point.y < bottom) right.Add(point);
            right.Add(new Vector2(HalfWidth(bottom), bottom));
            var all = new List<Vector2>(right);
            for (int i = right.Count - 1; i >= 0; i--)
                if (right[i].x > 0) all.Add(new Vector2(-right[i].x, right[i].y));
            return all.ToArray();
        }

        private static float HalfWidth(float y)
        {
            int below = Array.FindIndex(Side, point => point.y >= y);
            return below == 0 ? Side[0].x : Mathf.Lerp(Side[below - 1].x, Side[below].x, Mathf.InverseLerp(Side[below - 1].y, Side[below].y, y));
        }

        private static Vector2[] Curve(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            var points = new Vector2[33];
            for (int i = 0; i < points.Length; i++)
            {
                float t = i / (points.Length - 1f), u = 1 - t;
                points[i] = u * u * u * a + 3 * u * u * t * b + 3 * u * t * t * c + t * t * t * d;
            }
            return points;
        }
    }
}
