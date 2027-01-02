using System;
using System.Linq;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using SpaceRace.Menus;
using UnityEngine;
using UnityEngine.UIElements;
using Pose = SpaceRace.Flight.Pose;

namespace SpaceRace.Flying
{
    /// <summary>A station's robot arm from the side, with how far each joint is turned.</summary>
    internal sealed class ArmSheet : BigSheet
    {
        private const float Left = 30, Top = 30, MapWide = 1188, MapTall = 958, Margin = 90, Column = 1250, BarWide = 424, BarsAt = 386, BarApart = 76;
        private static readonly Color Hull = new Color32(0x7d, 0x97, 0xcc, 255), HullIn = new Color32(0x22, 0x37, 0x6f, 255);

        private readonly Drawn _map, _bars;
        private readonly Label _to, _far, _speed, _doing, _how;
        private readonly Label[] _angles;
        private Station _station = null!;
        private RobotArm _arm = null!;
        private Vec3d? _target;

        public ArmSheet(Paints paints) : base("arm")
        {
            Backing(paints.ArmBack);
            _map = Shapes(DrawMap);
            _bars = Shapes(DrawBars);
            _to = Text(Column, 62, 23, Dim);
            _far = Text(Column, 116, 62, White);
            _speed = Text(Column, 246, 50, Blue);
            _doing = Text(66, Tall - 41, 34, Gold);
            _how = Text(Wide - 46, Tall - 41, 34, Green, From.Right);
            _angles = Enumerable.Range(0, ArmJoints.Count).Select(i => Text(Wide - 46, BarsAt + i * BarApart, 34, White, From.Right)).ToArray();
        }

        /// <param name="target">What the hand is for, in the station's axes, and how far that is. Null without anything.</param>
        public void Show(Station station, RobotArm arm, (Vec3d at, double far)? target)
        {
            (_station, _arm, _target) = (station, arm, target?.at);
            Say(_to, target == null ? "" : arm.Load != null ? "TO THE PORT" : "TO THE POST");
            Say(_far, target is var (_, far) ? Meters(far) : "");
            Say(_speed, FormattableString.Invariant($"{arm.Speed * 100:F0} cm/s"));
            Say(_doing, arm.Load != null ? "Placing" : arm.Closed > 0 ? "Holding on" : arm.Busy || arm.Speed > 0 ? "Moving" : "Standing by");
            Say(_how, arm.Busy ? "By itself" : "");
            for (int i = 0; i < _angles.Length; i++) Say(_angles[i], FormattableString.Invariant($"{arm.Angles[i] / Constants.Degree:F0}°").Replace("-0°", "0°"));
            _map.MarkDirtyRepaint();
            _bars.MarkDirtyRepaint();
        }

        public static string Meters(double far) => FormattableString.Invariant($"{far:F2} m");

        private void DrawBars(Painter2D p)
        {
            if (_arm == null) return;
            const float middle = Column + BarWide / 2, half = BarWide / 2 - 4;
            for (int i = 0; i < ArmJoints.Count; i++)
            {
                float y = BarsAt + i * BarApart, turned = Mathf.Clamp((float)(_arm.Angles[i] / ArmJoints.Most), -1, 1) * half;
                if (Mathf.Abs(turned) > 1) Box(p, Mathf.Min(middle, middle + turned), y - 9, Mathf.Abs(turned), 18, 3, null, i == 3 ? Gold : Blue);
                Stroke(p, White, 3, new Vector2(middle, y - 20), new Vector2(middle, y + 20));
            }
        }

        /// <summary>The way it goes is to the right, and up is up.</summary>
        private void DrawMap(Painter2D p)
        {
            if (_arm == null) return;
            Rect[] hulls = _station.Parts.SelectMany(part => (part.Open > 0 && part.Module.Opened != null ? part.Module.Opened : part.Module.Solids).Select(solid => Side(part.Pose, solid))).ToArray();
            ArmJoints.Shape arm = _arm.Shape;
            Vector2[] line = { Flat(_arm.Foot.At), Flat(arm.LowerFrom), Flat((arm.LowerTo + arm.UpperFrom) / 2), Flat(arm.UpperTo), Flat(arm.Hand.At) };
            Vector2 low = line[0], high = line[0];
            foreach (Vector2 point in hulls.SelectMany(hull => new[] { hull.min, hull.max }).Concat(line)) (low, high) = (Vector2.Min(low, point), Vector2.Max(high, point));
            Vector2 size = high - low, middle = (low + high) / 2;
            float scale = Mathf.Min((MapWide - 2 * Margin) / size.x, (MapTall - 2 * Margin) / size.y, 90);
            Vector2 On(Vector2 at) => new Vector2(Left + MapWide / 2 + (at.x - middle.x) * scale, Top + MapTall / 2 - (at.y - middle.y) * scale);

            foreach (Rect hull in hulls)
            {
                Vector2 from = On(new Vector2(hull.xMin, hull.yMax));
                Box(p, from.x, from.y, hull.width * scale, hull.height * scale, 0.3f * scale, Hull, HullIn, 3);
            }
            line = Array.ConvertAll(line, On);
            Stroke(p, White, Mathf.Max(0.36f * scale, 8), line);
            for (int i = 1; i < 4; i++)
            {
                Disc(p, line[i], Mathf.Max(0.36f * scale, 9), White);
                Disc(p, line[i], Mathf.Max(0.26f * scale, 5), HullIn);
            }
            if (_target is Vec3d target) Ring(p, On(Flat(target)), Mathf.Max(0.6f * scale, 12), Green, 5);
        }

        private static Vector2 Flat(Vec3d at) => new Vector2((float)at.Y, (float)at.Z);

        /// <summary>The box round a piece of a part, as seen from the side. Parts only join at right angles.</summary>
        private static Rect Side(Pose part, SolidSpec solid)
        {
            Vec3d from = new Vec3d(solid.From[0], solid.From[1], solid.From[2]), to = new Vec3d(solid.To[0], solid.To[1], solid.To[2]), along = (to - from).Normalized;
            // A round one is as wide as it's thick, but not any longer.
            Vec3d wide = new Vec3d(1 - Math.Abs(along.X), 1 - Math.Abs(along.Y), 1 - Math.Abs(along.Z)) * solid.Radius;
            Vector2 a = Flat(part.Point(from - wide)), b = Flat(part.Point(to + wide));
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }
    }

    /// <summary>What one of the arm's two cameras sees, with its name and how far the hand has to go.</summary>
    internal sealed class ArmCameraSheet : Sheet
    {
        private const float Edge0 = 40, Row = 54;
        private readonly Label _far;
        private readonly RenderTexture _seen;

        /// <param name="aims">With a ring in the middle to put things in.</param>
        public ArmCameraSheet(string name, string says, bool aims, int pixels) : base(name, 1200, 723, 0.6f)
        {
            _seen = new RenderTexture(pixels, Mathf.RoundToInt(pixels * 723f / 1200), 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "Camera " + name };
            _seen.Create();
            Page.style.backgroundImage = Background.FromRenderTexture(_seen);
            if (aims)
                Shapes(p =>
                {
                    Vector2 middle = new Vector2(Wide, Tall) / 2;
                    Ring(p, middle, Tall * 0.17f, Green, 5);
                    for (int i = 0; i < 4; i++) Stroke(p, Green, 5, At(middle, Tall * 0.11f, 90 * i), At(middle, Tall * 0.25f, 90 * i));
                });
            Text(Edge0, Row, 40, White, text: says);
            _far = Text(Wide - Edge0, Row, 48, Green, From.Right, bold: true);
        }

        /// <summary>What its camera draws into.</summary>
        public RenderTexture Seen => _seen;

        /// <summary>There's a new picture.</summary>
        public void Show(double? far)
        {
            Say(_far, far is double meters ? ArmSheet.Meters(meters) : "");
            Page.MarkDirtyRepaint();
        }

        public override void Dispose()
        {
            base.Dispose();
            _seen.Release();
            UnityEngine.Object.Destroy(_seen);
        }
    }
}
