using System;
using System.Collections.Generic;
using System.Linq;

namespace SpaceRace.Flight
{
    /// <summary>
    /// How the air pushes on a rocket. Sideways forces follow Barrowman's method for slender rockets, each
    /// applied where it acts, so stability and damping come out of the shape instead of being set by hand.
    /// </summary>
    public sealed class AeroShape
    {
        private readonly struct Lifter
        {
            public readonly double Height, Slope;
            /// <summary>The slope when the rocket falls engines first.</summary>
            public readonly double Falling;
            public Lifter(double height, double slope) : this(height, slope, slope) { }
            public Lifter(double height, double slope, double falling) { Height = height; Slope = slope; Falling = falling; }
        }

        private const double BluntDrag = 0.9;
        private const double SideDrag = 1.1;

        /// <summary>Cross-section all coefficients refer to.</summary>
        public readonly double Area;
        public readonly double NoseDrag;
        private readonly double _sideArea, _sideCenter, _extraDragArea;
        private readonly double _bottom;
        // Grid fins, which only count when they're out. Area here is slope times area, one way.
        private double _gridArea, _gridDrag;
        /// <summary>The heat shield it falls on, when that's the lowest thing on it.</summary>
        public ShieldSpec? Shield { get; private set; }
        /// <summary>Leaning less than this, the shield keeps the wind off its sides.</summary>
        private const double Sheltered = 0.42;
        private readonly List<Lifter> _lifters = new List<Lifter>();

        private AeroShape(double area, double noseDrag, double sideArea, double sideCenter, double extraDragArea, double bottom)
        {
            _bottom = bottom;
            Area = area; NoseDrag = noseDrag; _sideArea = sideArea; _sideCenter = sideCenter; _extraDragArea = extraDragArea;
        }

        /// <param name="flatFins">False leaves out the push of flat fins, for a caller that works out each one where it is.</param>
        internal static AeroShape Of(IReadOnlyList<Rocket.PlacedPart> parts, double bottom, bool fairing, bool flatFins = true)
        {
            List<Rocket.PlacedPart> stack = parts.Where(p => p.Offset == 0).ToList();
            Rocket.PlacedPart? shroud = stack.FirstOrDefault(p => p.Spec.Shell != null && (fairing || p.Spec.Shell.Jaws != null));
            JawsSpec? jaws = shroud?.Spec.Shell!.Jaws;
            double body = stack.Max(p => p.Spec.Diameter), diameter = Math.Max(body, jaws?.Diameter ?? 0);
            double area = Math.PI * diameter * diameter / 4;
            double top = stack.Max(p => p.Top);
            double noseLength = 0, noseDrag = BluntDrag;

            Rocket.PlacedPart last = stack.OrderBy(p => p.Top).Last();
            if (shroud != null)
            {
                top = shroud.Top + shroud.Spec.Shell!.Length;
                noseLength = shroud.Spec.Shell.NoseLength;
                noseDrag = shroud.Spec.DragCoefficient ?? BluntDrag;
            }
            else if (last.Spec.Kind == PartKind.Nose)
            {
                noseLength = last.Spec.Length;
                noseDrag = last.Spec.DragCoefficient ?? BluntDrag;
            }
            // A capsule gets narrower on its own, and that's counted with the parts that do.
            else noseDrag = last.Spec.DragCoefficient ?? BluntDrag;

            double sideArea = diameter * (top - bottom - noseLength / 3);
            List<Rocket.PlacedPart> tapered = stack.Where(p => p.Spec.Shape != null && p.Spec.Kind != PartKind.Nose).ToList();
            if (tapered.Count > 0) sideArea *= stack.Sum(p => p.Spec.MeanWidth * p.Spec.Length) / (diameter * stack.Sum(p => p.Spec.Length));
            var shape = new AeroShape(area, noseDrag, sideArea, (bottom + top - noseLength / 3) / 2,
                parts.Sum(p => p.Spec.DragArea * p.Count), bottom);
            shape.Shield = stack.OrderBy(p => p.Bottom).First().Spec.Shield;
            foreach (Rocket.PlacedPart p in parts.Where(p => p.Spec.GridFin != null))
            {
                GridFinSpec g = p.Spec.GridFin!;
                // Fins sit all round, so half of them push any one way.
                shape._gridArea += g.Area * g.Slope * p.Count / 2;
                shape._gridDrag += g.DragArea * p.Count;
                shape.GridFinHeight = p.Bottom + p.Spec.Length / 2;
                shape.GridFinMaxAngle = g.MaxAngle * Constants.Degree;
            }

            // Any closed nose: slope 2 per radian. An ogive's push acts 0.466 of its length behind the tip.
            // Falling, the bottom goes first, and that's only as wide as the body.
            double narrow = body * body / (diameter * diameter);
            // Going up, a body that widens toward the bottom takes its share of the push where it widens. One that gets narrower
            // there loses some of it again, and takes it when it falls.
            double Share(Rocket.PlacedPart p) => 2 * Widening(p) / (diameter * diameter);
            double widens = tapered.Sum(p => Math.Max(Share(p), 0)), narrows = tapered.Sum(p => Math.Max(-Share(p), 0));
            shape._lifters.Add(new Lifter(top - 0.466 * noseLength, 2 - widens, 2 * narrow - narrows));
            foreach (Rocket.PlacedPart p in tapered)
                shape._lifters.Add(new Lifter(p.Bottom + p.Spec.Length / 3 * (1 + p.WidthAtTop / (p.WidthAtBottom + p.WidthAtTop)), Share(p), Math.Max(-Share(p), 0)));
            // Going up, the air closes in behind a wide nose. Falling, it meets a skirt there, which holds the rocket straight.
            if (jaws != null) shape._lifters.Add(new Lifter(shroud!.Top + (jaws.FlareBottom + jaws.FlareTop) / 2, -2 * (1 - narrow), 2 * (1 - narrow)));
            foreach (Rocket.PlacedPart p in stack.Where(p => p.Spec.Skirt != null))
                shape._lifters.Add(new Lifter(p.Bottom + p.Spec.Skirt!.PushAt(p.Spec.Diameter), p.Spec.Skirt.Slope(p.Spec.Diameter) / area));
            // Three or more all round, so half of them push any one way.
            foreach (Rocket.PlacedPart p in parts.Where(p => flatFins && p.Spec.Fin != null))
                shape._lifters.Add(new Lifter(p.Top - p.Spec.Fin!.PushBehindFront, p.Spec.Fin.Slope(diameter / 2) * p.Count / 2 / area));
            return shape;
        }

        private static double Widening(Rocket.PlacedPart part) => part.WidthAtBottom * part.WidthAtBottom - part.WidthAtTop * part.WidthAtTop;

        /// <summary>Sideways push per radian of lean, for small angles.</summary>
        public double NormalSlope => _lifters.Sum(l => l.Slope);

        /// <summary>Where that push acts. Below the center of mass, the rocket flies straight on its own.</summary>
        public double CenterOfPressure => _lifters.Sum(l => l.Slope * l.Height) / NormalSlope;

        public double GridFinHeight { get; private set; }
        public double GridFinMaxAngle { get; private set; }

        /// <summary>The most the grid fins can push sideways when the air comes along the rocket.</summary>
        public double GridFinPush(double dynamicPressure) => dynamicPressure * _gridArea * GridFinMaxAngle;

        /// <summary>Drag when falling engines first, as coefficient times area.</summary>
        public double FallingDragArea(bool gridFins) => BluntDrag * Area + _extraDragArea + (gridFins ? _gridDrag : 0);

        /// <summary>Drag climbs near the speed of sound, to 1.8 times at Mach 1.1, then falls away.</summary>
        public static double WaveDrag(double mach)
        {
            if (mach <= 0.8) return 1;
            if (mach >= 1.1) return 1 + 0.8 * 1.1 / mach;
            double t = (mach - 0.8) / 0.3;
            return 1 + 0.8 * t * t * (3 - 2 * t);
        }

        /// <summary>
        /// Force and turning force in body axes. <paramref name="wind"/> is the craft's velocity through the air,
        /// <paramref name="turn"/> its turn rate, both in body axes; <paramref name="center"/> its center of mass.
        /// </summary>
        public (Vec3d force, Vec3d torque) Push(Vec3d wind, Vec3d turn, double density, double speedOfSound, double center, bool gridFins = false)
        {
            double speed = wind.Length;
            if (density <= 0 || speed < 1e-6) return (Vec3d.Zero, Vec3d.Zero);
            double q = density * speed * speed / 2;
            double along = wind.Y / speed;
            if (Shield != null && along < 0) return OnShield(Shield, wind, turn, q, speed / speedOfSound, center);

            double drag = (along >= 0 ? NoseDrag * WaveDrag(speed / speedOfSound) : BluntDrag) * Area + _extraDragArea + (gridFins ? _gridDrag : 0);
            var force = new Vec3d(0, -q * drag * along, 0);
            Vec3d torque = Vec3d.Zero;

            for (int i = 0; i < _lifters.Count; i++)
            {
                // The body's own push acts on whichever end goes first. The rest stay where they are.
                double height = i == 0 && along < 0 ? _bottom : _lifters[i].Height;
                Vec3d side = SidewaysAt(wind, turn, height - center) / speed;
                Add(side * (-q * Area * (along < 0 ? _lifters[i].Falling : _lifters[i].Slope) * Math.Abs(along)), height - center);
            }
            if (gridFins && _gridArea > 0)
            {
                Vec3d side = SidewaysAt(wind, turn, GridFinHeight - center) / speed;
                Add(side * (-q * _gridArea * Math.Abs(along)), GridFinHeight - center);
            }
            Vec3d across = SidewaysAt(wind, turn, _sideCenter - center) / speed;
            Add(across * (-q * _sideArea * SideDrag * across.Length), _sideCenter - center);
            return (force, torque);

            void Add(Vec3d f, double arm)
            {
                force += f;
                torque += new Vec3d(arm * f.Z, 0, -arm * f.X);
            }
        }

        private (Vec3d force, Vec3d torque) OnShield(ShieldSpec shield, Vec3d wind, Vec3d turn, double q, double mach, double center)
        {
            double speed = wind.Length, arm = _bottom + shield.Curve - center;
            Vec3d side = SidewaysAt(wind, turn, arm) / speed;
            double lean = Math.Min(side.Length, 1);
            var (along, across) = shield.Push(lean, Math.Sqrt(Area * 4 / Math.PI), mach);
            var force = new Vec3d(0, q * Area * along, 0);
            if (lean > 1e-9) force -= side * (q * Area * across / lean);
            Vec3d torque = Vec3d.Cross(new Vec3d(0, arm, 0) - shield.Lifts * shield.OffCenter, force);
            Vec3d body = SidewaysAt(wind, turn, _sideCenter - center) / speed;
            double bare = Math.Max(body.Length - Sheltered, 0);
            if (bare > 0)
            {
                Vec3d push = body.Normalized * (-q * _sideArea * SideDrag * bare * bare);
                force += push;
                torque += Vec3d.Cross(new Vec3d(0, _sideCenter - center, 0), push);
            }
            return (force, torque);
        }

        /// <summary>How it hangs on its shield with nothing else turning it: its lean in radians, its lift as a share of its drag, and its drag as coefficient times area.</summary>
        public (double lean, double lift, double drag) Hangs(double center)
        {
            ShieldSpec shield = Shield ?? throw new System.InvalidOperationException("It has no heat shield.");
            double low = 0, high = 0.7, width = Math.Sqrt(Area * 4 / Math.PI), arm = _bottom + shield.Curve - center;
            for (int i = 0; i < 40; i++)
            {
                double lean = (low + high) / 2;
                var (a, b) = shield.Push(Math.Sin(lean), width, 5);
                if (b * arm < a * shield.OffCenter) low = lean;
                else high = lean;
            }
            var (along, across) = shield.Push(Math.Sin(low), width, 5);
            double drag = along * Math.Cos(low) + across * Math.Sin(low), lift = along * Math.Sin(low) - across * Math.Cos(low);
            return (low, lift / drag, drag * Area);
        }

        /// <summary>Sideways motion through the air at a height, including what the turn adds there.</summary>
        private static Vec3d SidewaysAt(Vec3d wind, Vec3d turn, double arm) =>
            new Vec3d(wind.X - turn.Z * arm, 0, wind.Z + turn.X * arm);
    }
}
