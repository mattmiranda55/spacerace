using System;
using System.Collections.Generic;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using SpaceRace.Menus;
using UnityEngine;
using UnityEngine.UIElements;

namespace SpaceRace.Flying
{
    /// <summary>The way round the planet, the next burn, and what to do before and after it.</summary>
    internal sealed class OrbitSheet : BigSheet
    {
        private static readonly int MiddleAt = Shader.PropertyToID("_Middle");
        private static readonly Vector2 Middle = new Vector2(1269, 526);
        private const float Globe = 330, Room = 395, CardsEnd = 760;
        /// <summary>The planet turns so that the middle of the map is this far ahead of them, in radians.</summary>
        private const double LooksAhead = 38 * Constants.Degree;
        private static readonly Color Rest = new Color32(0x5f, 0x7f, 0xbd, 255), Row = new Color32(0xc4, 0xd0, 0xea, 255);

        private readonly Material _paint;
        private readonly RenderTexture _globe;
        private readonly VisualElement _planet;
        private readonly Drawn _shapes;
        private readonly Label _phase, _burn, _program, _who, _you, _burns, _enters, _home;
        private readonly Label[] _facts = new Label[5];
        private readonly (Label title, Label[] names, Label[] says)[] _cards = new (Label, Label[], Label[])[3];
        private Route _route = null!;
        private Vec3d _east, _north, _out = Vec3d.UnitX;
        private float _radius = Globe;

        public OrbitSheet(Paints paints) : base("orbit")
        {
            _paint = new Material(paints.Globe);
            _globe = new RenderTexture(768, 768, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "Globe", useMipMap = false, filterMode = FilterMode.Bilinear };
            _globe.Create();
            Backing(paints.OrbitBack);
            _planet = new VisualElement { pickingMode = PickingMode.Ignore };
            _planet.style.position = Position.Absolute;
            _planet.style.backgroundImage = Background.FromRenderTexture(_globe);
            Page.Add(_planet);
            _shapes = Shapes(Draw);
            (_you, _burns, _enters, _home) = (Mark("YOU", 28, White), Mark("BURN", 26, Gold), Mark("ENTRY", 26, Gold), Mark("HOME", 27, Red));

            _phase = Text(122, 77, 34, White);
            _burn = Text(392, 77, 40, Gold);
            string[] units = { "km/s", "km", "km", "km", "°" };
            for (int i = 0; i < units.Length; i++) _facts[i] = Number(Wide - 60 - (units.Length - 1 - i) * 190, 77, 38, units[i], 26, White, From.Right);
            _program = Text(278, 162, 38, White);
            _who = Text(CardsEnd - 6, 162, 22, Green, From.Right);
            for (int c = 0; c < 3; c++)
            {
                float top = 212 + c * 234;
                _cards[c] = (Text(188, top + 35, 28, White, bold: true), new Label[3], new Label[3]);
                for (int i = 0; i < 3; i++)
                {
                    _cards[c].names[i] = Text(156, top + 82 + i * 50, 26, Row);
                    _cards[c].says[i] = Text(CardsEnd - 22, top + 82 + i * 50, 26, White, From.Right);
                }
            }
            AddFoot();
        }

        private Label Mark(string text, float size, Color color)
        {
            Label mark = Text(0, 0, size, color, From.Middle, true, text);
            mark.AddToClassList("sheet-tag");
            (mark.style.width, mark.style.left) = (160, -80);
            return mark;
        }

        public void Show(CrewReadout crew, Flight.Flight flight, Route route)
        {
            _route = route;
            Say(_phase, crew.Phase);
            Say(_burn, crew.ToBurn);
            bool flying = flight.State.Phase == FlightPhase.Flying;
            Orbit orbit = flight.Orbit;
            double top = flying ? Math.Max(Ascent.Apoapsis(flight), 0) : 0, bottom = flying ? Math.Max(Ascent.Periapsis(flight), 0) : 0;
            Say(_facts[0], FormattableString.Invariant($"{flight.SurfaceVelocity.Length / 1000:F2}"));
            Say(_facts[1], Far(Math.Max(flight.FootAltitude, 0)));
            Say(_facts[2], double.IsInfinity(top) ? CrewReadout.Unknown : Far(top));
            Say(_facts[3], Far(bottom));
            Say(_facts[4], flying ? FormattableString.Invariant($"{orbit.Inclination / Constants.Degree:F1}") : CrewReadout.Unknown);
            Say(_program, crew.Program);
            Say(_who, crew.Now.Alone ? "RUNNING" : "BY HAND", crew.Now.Alone ? Green : Dim);
            Card(0, "Before the burn", crew.Before);
            Card(1, "Burn", crew.TheBurn);
            Card(2, crew.WayTitle, crew.TheWay(route.EntersAt));
            Foot(crew.Doing, Bearing.At(flight).ToString(), crew.Now.Clock);
            DrawGlobe(flight);
            _shapes.MarkDirtyRepaint();
        }

        private static string Far(double meters) => (meters / 1000).ToString(meters < 1_000_000 ? "F1" : "N0", System.Globalization.CultureInfo.InvariantCulture);

        private void Card(int which, string title, IReadOnlyList<Line> lines)
        {
            var (label, names, says) = _cards[which];
            Say(label, title);
            for (int i = 0; i < names.Length; i++)
            {
                Say(names[i], lines[i].Name, lines[i].Done ? White : Row);
                Say(says[i], lines[i].Says, lines[i].Done ? Green : White);
            }
        }

        private void DrawGlobe(Flight.Flight flight)
        {
            _radius = Mathf.Min(Globe, Room / (float)_route.Top);
            Vec3d you = _route.You.Normalized;
            // The faster they go round, the farther ahead they look.
            double ahead = LooksAhead * Math.Clamp(flight.State.Velocity.Length / flight.Body.CircularSpeed(0), 0, 1);
            _out = _route.Round.LengthSquared == 0 ? you : Quatd.FromAxisAngle(_route.Round, ahead).Rotate(you);
            _east = Vec3d.Cross(Vec3d.UnitZ, _out).Normalized;
            _north = Vec3d.Cross(_out, _east);
            _paint.SetVector(MiddleAt, new Vector4((float)Math.Atan2(_out.Y, _out.X), (float)Math.Asin(Math.Clamp(_out.Z, -1, 1)), _globe.width));
            RenderTexture before = RenderTexture.active;
            Graphics.Blit(null, _globe, _paint);
            RenderTexture.active = before;
            IStyle style = _planet.style;
            (style.left, style.top, style.width, style.height) = (Middle.x - _radius, Middle.y - _radius, 2 * _radius, 2 * _radius);

            Vec3d ground = new GroundPlace(GroundSite.Homebase).Out;
            Put(_you, _route.You, new Vector2(4, 46));
            Put(_burns, _route.Burn, new Vector2(-40, -34));
            Put(_enters, _route.Entry, new Vector2(-62, -20));
            // Their own mark is already there while they're close to home.
            Put(_home, Vec3d.Angle(ground, you) < 0.06 ? (Vec3d?)null : ground, new Vector2(70, 4));
        }

        private readonly struct GroundPlace
        {
            public readonly Vec3d Out;
            public GroundPlace(GroundSite at) => Out = new Vec3d(Math.Cos(at.Latitude) * Math.Cos(at.Longitude), Math.Cos(at.Latitude) * Math.Sin(at.Longitude), Math.Sin(at.Latitude));
        }

        /// <summary>Where a place is on the page, or null when the planet is in front of it.</summary>
        private Vector2? Seen(Vec3d place)
        {
            double x = Vec3d.Dot(place, _east), y = Vec3d.Dot(place, _north);
            return Vec3d.Dot(place, _out) > 0 || x * x + y * y > 1 ? Middle + new Vector2((float)x, -(float)y) * _radius : (Vector2?)null;
        }

        private void Put(Label mark, Vec3d? place, Vector2 aside)
        {
            Vector2? at = place is Vec3d there ? Seen(there) : null;
            mark.style.display = at == null ? DisplayStyle.None : DisplayStyle.Flex;
            if (at is Vector2 on) mark.style.translate = new Translate(on.x + aside.x, on.y + aside.y);
        }

        private void Draw(Painter2D p)
        {
            if (_route == null) return;
            Trail(p, _route.Rest, Rest, 3);
            Trail(p, _route.Next, Blue, 7);
            Trail(p, _route.Then, Gold, 7);
            foreach (Vec3d? mark in new[] { _route.Entry, _route.Burn })
                if (mark is Vec3d place && Seen(place) is Vector2 at)
                {
                    Disc(p, at, 11, Deep);
                    Ring(p, at, 11, Gold, 4);
                }
            if (Seen(new GroundPlace(GroundSite.Homebase).Out) is Vector2 home)
            {
                Ring(p, home, 13, Red, 4);
                Disc(p, home, 4, Red);
            }
            if (!(Seen(_route.You) is Vector2 you)) return;
            Ring(p, you, 22, White, 4);
            Disc(p, you, 9, White);
        }

        private void Trail(Painter2D p, List<Vec3d> places, Color color, float width)
        {
            (p.strokeColor, p.lineWidth, p.lineJoin, p.lineCap) = (color, width, LineJoin.Round, LineCap.Round);
            bool on = false;
            foreach (Vec3d place in places)
            {
                Vector2? at = Seen(place);
                if (at is Vector2 here)
                {
                    if (on) p.LineTo(here);
                    else
                    {
                        p.BeginPath();
                        p.MoveTo(here);
                    }
                }
                else if (on) p.Stroke();
                on = at != null;
            }
            if (on) p.Stroke();
        }

        public override void Dispose()
        {
            base.Dispose();
            _globe.Release();
            UnityEngine.Object.Destroy(_globe);
            UnityEngine.Object.Destroy(_paint);
        }
    }
}
