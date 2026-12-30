using System;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using SpaceRace.Menus;
using UnityEngine;
using UnityEngine.UIElements;

namespace SpaceRace.Flying
{
    /// <summary>Which way the ship points and turns, what holds it there, and what its engines and thrusters do.</summary>
    internal sealed class AttitudeSheet : BigSheet
    {
        private static readonly Vector2 Middle = new Vector2(705.6f, 506), GDial = new Vector2(158, 158), Jets = new Vector2(1267, 158), Small = new Vector2(158, 858);
        /// <summary>The white ring and the window with the horizon.</summary>
        private const float Radius = 330, Window = 208;
        /// <summary>Pixels for each degree in the window and in the small one.</summary>
        private const float Scale = 5.8f, SmallScale = 1.6f;
        private const float Right = 1425, RightWide = 341, MostG = 8;
        /// <summary>Turning slower than this, in radians a second each second, isn't worth a puff.</summary>
        private const double Puff = 0.05 * Constants.Degree;
        private static readonly Color Earth = new Color32(208, 146, 64, 87), SmallSky = new Color32(0x6f, 0x93, 0xcd, 255), SmallEarth = new Color32(0xb9, 0x82, 0x38, 255), Plane = new Color32(0x10, 0x20, 0x4e, 255),
            Jet = new Color32(0x7d, 0x97, 0xcc, 255), Picked = new Color32(255, 192, 77, 51), NotPicked = new Color32(70, 100, 170, 64);
        private static readonly Pointing[] Holds = { Pointing.Prograde, Pointing.Retrograde, Pointing.Horizon, Pointing.Target };

        private readonly Drawn _shapes;
        private readonly Label[] _off, _rate, _angle, _hold, _ladder;
        private readonly Label _g, _throttle, _propellant, _burn;

        private Bearing _bearing;
        private Vec3d _jets;
        private Pointing _held;
        private float _felt, _gas, _left;
        private bool _burning;

        public AttitudeSheet(Paints paints) : base("attitude")
        {
            Backing(paints.AttitudeBack);
            _shapes = Shapes(Draw);
            // Pitch at the right, yaw at the bottom and roll at the top.
            _off = new[] { Text(Middle.x + Radius - 24, Middle.y - 16, 34, Green, From.Right), Text(Middle.x, Middle.y + Radius - 74, 34, Green, From.Middle), Text(Middle.x, Middle.y - Radius + 44, 34, Green, From.Middle) };
            _rate = new[] { Text(Middle.x + Radius - 24, Middle.y + 18, 24, Blue, From.Right), Text(Middle.x, Middle.y + Radius - 42, 24, Blue, From.Middle), Text(Middle.x, Middle.y - Radius + 76, 24, Blue, From.Middle) };
            _angle = new Label[3];
            for (int i = 0; i < 3; i++) _angle[i] = Text(Middle.x - Radius + 106, Middle.y - 34 + i * 34, 25, White, From.Right);
            _g = Text(GDial.x, GDial.y - 4, 50, White, From.Middle);
            _hold = new Label[Holds.Length];
            for (int i = 0; i < Holds.Length; i++) _hold[i] = Text(Right + 64, 119 + i * 84, 25, White, text: Holds[i].ToString().ToUpperInvariant());
            _throttle = Text(Right + RightWide, 470, 28, White, From.Right);
            _propellant = Text(Right + RightWide, 580, 28, White, From.Right);
            _burn = Text(Right + RightWide / 2, 840, 56, White, From.Middle);
            _ladder = new Label[6];
            for (int i = 0; i < _ladder.Length; i++)
            {
                _ladder[i] = Text(0, 0, 22, Dim, From.Middle);
                (_ladder[i].style.width, _ladder[i].style.left, _ladder[i].style.top) = (60, -30, -17.6f);
            }
            AddFoot();
        }

        public void Show(CrewReadout crew, Flight.Flight flight, Vec3d head)
        {
            _bearing = new Bearing(flight, head);
            _held = Bearing.At(flight);
            _burning = crew.Burning;
            _felt = (float)crew.Felt;
            _left = (float)crew.Now.Propellant;
            FlightState s = flight.State;
            _gas = s.EngineOn && flight.Engine != null ? (float)Math.Clamp(s.Throttle, flight.Engine.MinThrottle, 1) : crew.Burning ? 1 : 0;
            Vec3d top = head.Without(Vec3d.UnitY).Normalized, right = Vec3d.Cross(Vec3d.UnitY, top), push = flight.Thrusters;
            Inertia inertia = flight.Mass.Inertia;
            _jets = new Vec3d(Vec3d.Dot(push, right) / inertia.XX, -Vec3d.Dot(push, top) / inertia.XX, push.Y / inertia.YY);

            Vec3d? off = _bearing.Off;
            Three(_off, off?.X, off?.Y, off?.Z, "°");
            Three(_rate, _bearing.Turns.X, _bearing.Turns.Y, _bearing.Turns.Z, "°/s");
            Three(_angle, _bearing.Pitch, _bearing.Heading, _bearing.Roll, "°");
            Say(_g, FormattableString.Invariant($"{_felt:F2}"));
            Say(_throttle, FormattableString.Invariant($"{_gas * 100:F0}%"));
            Say(_propellant, _left < 0 ? CrewReadout.Unknown : FormattableString.Invariant($"{_left * 100:F0}%"));
            Say(_burn, CrewReadout.Clock(crew.Burned));
            for (int i = 0; i < Holds.Length; i++) Say(_hold[i], _hold[i].text, _held == Holds[i] ? Gold : White);
            Foot(crew.Doing, _held.ToString(), crew.Now.Clock);
            PutLadder();
            _shapes.MarkDirtyRepaint();
        }

        private static void Three(Label[] labels, double? x, double? y, double? z, string unit)
        {
            Say(labels[0], One(x, unit));
            Say(labels[1], One(y, unit));
            Say(labels[2], One(z, unit));
        }

        private static string One(double? angle, string unit)
        {
            if (!(angle is double radians)) return CrewReadout.Unknown;
            string text = (radians / Constants.Degree).ToString("F1", System.Globalization.CultureInfo.InvariantCulture);
            return (text == "-0.0" ? "0.0" : text) + unit;
        }

        private float Pitch => (float)(_bearing.Pitch / Constants.Degree);
        private float Roll => (float)(_bearing.Roll / Constants.Degree);

        /// <summary>The numbers beside every other line of the ladder.</summary>
        private void PutLadder()
        {
            int first = Mathf.CeilToInt((Pitch - 28) / 20), used = 0;
            for (int k = first; k * 20 <= Pitch + 28 && used < _ladder.Length; k++)
            {
                if (k == 0 || Mathf.Abs(k * 20) > 80) continue;
                Label label = _ladder[used++];
                Say(label, Mathf.Abs(k * 20).ToString());
                Vector2 at = Turned(Middle, 112, (Pitch - k * 20) * Scale, Roll);
                label.style.translate = new Translate(at.x, at.y);
                label.style.rotate = new Rotate(-Roll);
                label.style.display = DisplayStyle.Flex;
            }
            for (int i = used; i < _ladder.Length; i++) _ladder[i].style.display = DisplayStyle.None;
        }

        private void Draw(Painter2D p)
        {
            float pitch = Pitch, roll = Roll;
            Ground(p, Middle, Window - 1, pitch * Scale, roll, Earth);
            Level(p, Middle, Window - 2, pitch * Scale, roll, -Window, Window, Gold, 3.5f);
            for (int k = -9; k <= 9; k++)
            {
                if (k == 0) continue;
                float down = (pitch - k * 10) * Scale, far = k % 2 == 0 ? 86 : 52;
                Level(p, Middle, Window - 6, down, roll, -far, -26, White, 2.5f);
                Level(p, Middle, Window - 6, down, roll, 26, far, White, 2.5f);
            }
            Ring(p, Middle, 24, White, 3.5f);
            for (int a = 0; a < 360; a += 90) Stroke(p, White, 3, At(Middle, 10, a), At(Middle, 24, a));
            foreach (int side in new[] { -1, 1 }) Stroke(p, Gold, 6, Middle + new Vector2(side * 120, 0), Middle + new Vector2(side * 58, 0), Middle + new Vector2(side * 40, 18));
            DrawWay(p);

            if (_felt > 0.005f) Ring(p, GDial, 82, Gold, 12, 135, 135 + 270 * Mathf.Min(_felt / MostG, 1));
            DrawJets(p);

            Disc(p, Small, 86, SmallSky);
            Ground(p, Small, 86, pitch * SmallScale, roll, SmallEarth);
            Level(p, Small, 85, pitch * SmallScale, roll, -86, 86, White, 3);
            for (int k = -5; k <= 5; k++)
                if (k != 0) Level(p, Small, 82, (pitch - k * 15) * SmallScale, roll, -20, 20, White, 2);
            for (int a = 0; a < 360; a += 15) Stroke(p, White, 2.5f, At(Small, 90, a), At(Small, 100, a));
            Stroke(p, Plane, 5, Small + new Vector2(-24, 0), Small + new Vector2(-8, 0), Small + new Vector2(0, 8), Small + new Vector2(8, 0), Small + new Vector2(24, 0));

            for (int i = 0; i < Holds.Length; i++)
            {
                bool on = _held == Holds[i];
                Box(p, Right, 84 + i * 84, RightWide, 68, 10, on ? Gold : Edge, on ? Picked : NotPicked, 3);
                var dot = new Vector2(Right + 38, 118 + i * 84);
                if (on) Disc(p, dot, 9, Gold);
                Ring(p, dot, 9, on ? Gold : Dim, 3);
            }
            if (_gas > 0) Box(p, Right + 4, 498, (RightWide - 8) * _gas, 18, 4, null, Gold);
            if (_left > 0.002f) Box(p, Right + 4, 608, (RightWide - 8) * Mathf.Min(_left, 1), 18, 4, null, Blue);
            if (_burning) Box(p, Right + 14 + RightWide / 2 - 7, 890, RightWide / 2 - 21, 62, 8, Gold, null, 4);
        }

        /// <summary>The way it goes. It waits at the edge while that's out of the window.</summary>
        private void DrawWay(Painter2D p)
        {
            if (_bearing.Way.LengthSquared == 0) return;
            var off = new Vector2((float)Math.Atan2(_bearing.Way.X, _bearing.Way.Z), -(float)Math.Asin(Math.Clamp(_bearing.Way.Y, -1, 1))) * Mathf.Rad2Deg * Scale;
            Vector2 at = Middle + (off.magnitude < Window - 32 ? off : off.normalized * (Radius - 60));
            Ring(p, at, 17, Blue, 4);
            Disc(p, at, 5, Blue);
            foreach (int a in new[] { 270, 0, 180 }) Stroke(p, Blue, 4, At(at, 17, a), At(at, 30, a));
        }

        /// <summary>Four groups of thrusters round the hull and the engines between them, seen from behind.</summary>
        private void DrawJets(Painter2D p)
        {
            for (int a = 45; a < 360; a += 90)
            {
                bool low = a < 180, left = a > 90 && a < 270;
                // The ones that blow backward push their own side ahead. The ones that blow along the hull roll it.
                if (_jets.X > Puff && low || _jets.X < -Puff && !low || _jets.Y > Puff && left || _jets.Y < -Puff && !left) Disc(p, At(Jets, 72, a), 8, Gold);
                if (Math.Abs(_jets.Z) > Puff) Disc(p, At(Jets, 72, a - 13 * Math.Sign(_jets.Z)), 8, Gold);
                if (_burning) Disc(p, At(Jets, 24, a), 9, Gold);
                else Ring(p, At(Jets, 24, a), 9, Jet, 3);
            }
        }
    }

    /// <summary>The small one that would still work if everything else went dark: the horizon and the height.</summary>
    internal sealed class StandbySheet : Sheet
    {
        private static readonly Color Sky = new Color32(0x37, 0x63, 0x9f, 255), Earth = new Color32(0x9a, 0x6a, 0x2c, 255);
        private const float Scale = 3;
        private readonly Drawn _shapes;
        private readonly Label _height;
        private float _pitch, _roll;

        public StandbySheet() : base("standby", 420, 420, 0.5f)
        {
            Page.style.backgroundColor = Sky;
            Page.style.overflow = Overflow.Hidden;
            _shapes = Shapes(Draw);
            _height = Text(Wide / 2, Tall - 40, 52, White, From.Middle, true);
        }

        public void Show(Flight.Flight flight, Vec3d head)
        {
            var bearing = new Bearing(flight, head);
            (_pitch, _roll) = ((float)(bearing.Pitch / Constants.Degree), (float)(bearing.Roll / Constants.Degree));
            Say(_height, FormattableString.Invariant($"{Math.Max(flight.FootAltitude, 0) / 1000:F1}"));
            _shapes.MarkDirtyRepaint();
        }

        private void Draw(Painter2D p)
        {
            var middle = new Vector2(Wide / 2, Tall / 2);
            Ground(p, middle, 300, _pitch * Scale, _roll, Earth);
            Level(p, middle, 300, _pitch * Scale, _roll, -300, 300, White, 5);
            for (int k = -8; k <= 8; k++)
                if (k != 0) Level(p, middle, 170, (_pitch - k * 10) * Scale, _roll, -30, 30, White, 3);
            Stroke(p, Gold, 9, new Vector2(Wide * 0.22f, Tall / 2), new Vector2(Wide * 0.4f, Tall / 2), new Vector2(Wide * 0.5f, Tall * 0.57f), new Vector2(Wide * 0.6f, Tall / 2), new Vector2(Wide * 0.78f, Tall / 2));
        }
    }
}
