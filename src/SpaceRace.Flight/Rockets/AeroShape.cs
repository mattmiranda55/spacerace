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
            public Lifter(double height, double slope) { Height = height; Slope = slope; }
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
        private readonly List<Lifter> _lifters = new List<Lifter>();

        private AeroShape(double area, double noseDrag, double sideArea, double sideCenter, double extraDragArea, double bottom)
        {
            _bottom = bottom;
            Area = area; NoseDrag = noseDrag; _sideArea = sideArea; _sideCenter = sideCenter; _extraDragArea = extraDragArea;
        }

        internal static AeroShape Of(IReadOnlyList<Rocket.PlacedPart> parts, double bottom, bool fairing)
        {
            List<Rocket.PlacedPart> stack = parts.Where(p => p.Offset == 0).ToList();
            double diameter = stack.Max(p => p.Spec.Diameter);
            double area = Math.PI * diameter * diameter / 4;
            double top = stack.Max(p => p.Top);
            double noseLength = 0, noseDrag = BluntDrag;

            Rocket.PlacedPart? shroud = fairing ? stack.FirstOrDefault(p => p.Spec.Shell != null) : null;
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

            double sideArea = diameter * (top - bottom - noseLength / 3);
            var shape = new AeroShape(area, noseDrag, sideArea, (bottom + top - noseLength / 3) / 2,
                parts.Sum(p => p.Spec.DragArea * p.Count), bottom);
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
            shape._lifters.Add(new Lifter(top - 0.466 * noseLength, 2));
            foreach (Rocket.PlacedPart p in parts.Where(p => p.Spec.Fin != null))
                shape._lifters.Add(Fins(p, diameter));
            return shape;
        }

        /// <summary>Barrowman's fin set, for 3 or 4 fins.</summary>
        private static Lifter Fins(Rocket.PlacedPart part, double diameter)
        {
            FinSpec f = part.Spec.Fin!;
            double cr = f.RootChord, ct = f.TipChord, s = f.Span, r = diameter / 2;
            double midSweep = f.Sweep + ct / 2 - cr / 2;
            double mid = Math.Sqrt(s * s + midSweep * midSweep);
            double slope = (1 + r / (s + r)) * 4 * part.Count * Math.Pow(s / diameter, 2)
                / (1 + Math.Sqrt(1 + Math.Pow(2 * mid / (cr + ct), 2)));
            double behindFront = f.Sweep / 3 * (cr + 2 * ct) / (cr + ct) + (cr + ct - cr * ct / (cr + ct)) / 6;
            return new Lifter(part.Bottom + cr - behindFront, slope);
        }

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

            double drag = (along >= 0 ? NoseDrag * WaveDrag(speed / speedOfSound) : BluntDrag) * Area + _extraDragArea + (gridFins ? _gridDrag : 0);
            var force = new Vec3d(0, -q * drag * along, 0);
            Vec3d torque = Vec3d.Zero;

            for (int i = 0; i < _lifters.Count; i++)
            {
                // The body's own push acts on whichever end goes first. The rest stay where they are.
                double height = i == 0 && along < 0 ? _bottom : _lifters[i].Height;
                Vec3d side = SidewaysAt(wind, turn, height - center) / speed;
                Add(side * (-q * Area * _lifters[i].Slope * Math.Abs(along)), height - center);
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

        /// <summary>Sideways motion through the air at a height, including what the turn adds there.</summary>
        private static Vec3d SidewaysAt(Vec3d wind, Vec3d turn, double arm) =>
            new Vec3d(wind.X - turn.Z * arm, 0, wind.Z + turn.X * arm);
    }
}
