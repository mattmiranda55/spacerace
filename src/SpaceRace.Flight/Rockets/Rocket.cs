using System;
using System.Collections.Generic;
using System.Linq;

namespace SpaceRace.Flight
{
    /// <summary>
    /// A design turned into numbers the flight can use. It never changes in flight; what changes
    /// (propellant, stage, fairing) is in <see cref="FlightState"/>. Heights are meters above the
    /// bottom of the lowest stack part, along the body's Y axis, nose up.
    /// </summary>
    public sealed class Rocket
    {
        public sealed class PlacedPart
        {
            public readonly PartSpec Spec;
            public readonly int Stage;
            public readonly double Bottom;
            /// <summary>1 for a stack part, more for a ring of parts round the side.</summary>
            public readonly int Count;
            /// <summary>Distance of side parts from the center line. 0 for a stack part.</summary>
            public readonly double Offset;

            /// <summary>It's upside down, which only matters for one that changes width.</summary>
            public readonly bool Flipped;

            public PlacedPart(PartSpec spec, int stage, double bottom, int count, double offset, bool flipped = false)
            {
                Flipped = flipped; Spec = spec; Stage = stage; Bottom = bottom; Count = count; Offset = offset;
            }

            public double Top => Bottom + Spec.Length;
            internal double WidthAtBottom => Spec.WidthAt(Flipped ? Spec.Length : 0);
            internal double WidthAtTop => Spec.WidthAt(Flipped ? 0 : Spec.Length);
        }

        public sealed class Stage
        {
            public readonly int Index;
            public readonly double Bottom;
            public readonly EngineSpec? Engine;
            /// <summary>Where the engine's swing pushes from.</summary>
            public readonly double GimbalHeight;
            /// <summary>Lowest first, which is also the last to run dry.</summary>
            public readonly IReadOnlyList<PlacedPart> Tanks;
            public readonly double Propellant;

            internal Stage(int index, List<PlacedPart> parts)
            {
                Index = index;
                Bottom = parts.Min(p => p.Bottom);
                PlacedPart? engine = parts.SingleOrDefault(p => p.Spec.Engine != null);
                Engine = engine?.Spec.Engine;
                GimbalHeight = engine?.Top ?? Bottom;
                Tanks = parts.Where(p => p.Spec.Propellant > 0).OrderBy(p => p.Bottom).ToList();
                Propellant = Tanks.Sum(t => t.Spec.Propellant);
            }
        }

        public readonly string Id;
        public readonly string Name;
        public readonly IReadOnlyList<PlacedPart> Parts;
        public readonly IReadOnlyList<Stage> Stages;
        public readonly bool HasFairing;

        private readonly MassProperties[,] _dry;
        private readonly AeroShape[,] _shapes;

        internal Rocket(DesignSpec design, Func<string, PartSpec> find)
        {
            Id = design.Id;
            Name = design.Name;
            var placed = new List<PlacedPart>();
            double height = 0;
            int stage = 0;
            foreach (StackEntry entry in design.Stack)
            {
                PartSpec spec = find(entry.Part);
                if (spec.Engine?.Solid == true) throw new ArgumentException($"{design.Id} has a solid booster, which only rockets from the VAB can fly with.");
                for (int i = 0; i < entry.Count; i++)
                {
                    placed.Add(new PlacedPart(spec, stage, height, 1, 0));
                    foreach (AroundEntry side in entry.Around)
                    {
                        PartSpec s = find(side.Part);
                        placed.Add(new PlacedPart(s, stage, height + side.Up, side.Count, (spec.WidthAt(side.Up + s.Length / 2) + s.Diameter) / 2));
                    }
                    height += spec.Length;
                }
                // A decoupler leaves with what's below it.
                if (spec.Kind == PartKind.Decoupler) stage++;
            }
            (Parts, Stages, HasFairing, _dry, _shapes) = Assemble(Id, placed);
        }

        /// <summary>One stage of a rocket on its own, with its bottom at 0.</summary>
        private Rocket(Rocket whole, int stage)
        {
            Id = $"{whole.Id} stage {stage + 1}";
            Name = $"{whole.Name}, stage {stage + 1}";
            double bottom = whole.Stages[stage].Bottom;
            List<PlacedPart> own = whole.Parts.Where(p => p.Stage == stage)
                .Select(p => new PlacedPart(p.Spec, 0, p.Bottom - bottom, p.Count, p.Offset)).ToList();
            (Parts, Stages, HasFairing, _dry, _shapes) = Assemble(Id, own);
        }

        /// <summary>A stage as a craft of its own, for after it's been let go.</summary>
        public Rocket Alone(int stage) => new Rocket(this, stage);

        private static (IReadOnlyList<PlacedPart>, IReadOnlyList<Stage>, bool, MassProperties[,], AeroShape[,]) Assemble(string id, List<PlacedPart> placed)
        {
            if (placed.Count == 0) throw new ArgumentException($"{id} has no parts.");
            var stages = new List<Stage>();
            for (int i = 0; i <= placed.Max(p => p.Stage); i++)
            {
                List<PlacedPart> own = placed.Where(p => p.Stage == i).ToList();
                if (own.Count(p => p.Spec.Engine != null) > 1)
                    throw new ArgumentException($"{id}: stage {i + 1} has more than one engine.");
                stages.Add(new Stage(i, own));
            }
            var dry = new MassProperties[stages.Count, 2];
            var shapes = new AeroShape[stages.Count, 2];
            for (int s = 0; s < stages.Count; s++)
                for (int f = 0; f < 2; f++)
                {
                    List<PlacedPart> left = placed.Where(p => p.Stage >= s).ToList();
                    dry[s, f] = DryMass(left, f == 1);
                    shapes[s, f] = AeroShape.Of(left, stages[s].Bottom, f == 1);
                }
            return (placed, stages, placed.Any(p => p.Spec.Shell != null && p.Spec.Shell.Jaws == null), dry, shapes);
        }

        /// <summary>The air's view of the rocket from a stage up.</summary>
        public AeroShape Shape(int stage, bool fairing) => _shapes[stage, fairing ? 1 : 0];

        /// <summary>Mass, balance and resistance to turning from a stage up, with what's left in its tanks.</summary>
        public MassProperties Mass(int stage, bool fairing, double[] propellant)
        {
            MassProperties total = _dry[stage, fairing ? 1 : 0];
            for (int s = stage; s < Stages.Count; s++)
            {
                double left = propellant[s];
                foreach (PlacedPart tank in Stages[s].Tanks)
                {
                    if (left <= 0) break;
                    double here = Math.Min(left, tank.Spec.Propellant);
                    left -= here;
                    // Propellant sits at the bottom of its tank, so the column gets shorter as it drains.
                    double depth = tank.Spec.Length * here / tank.Spec.Propellant;
                    total = total.Plus(MassProperties.Cylinder(here, tank.Spec.MeanWidth / 2, depth, tank.Bottom + depth / 2));
                }
            }
            return total;
        }

        /// <summary>The lowest point: the feet if it has legs and they're down, otherwise its base.</summary>
        public double Foot(int stage, bool legsDown)
        {
            double lowest = Stages[stage].Bottom;
            if (!legsDown) return lowest;
            foreach (PlacedPart p in Parts)
                if (p.Stage == stage && p.Spec.Leg != null) lowest = Math.Min(lowest, p.Bottom - p.Spec.Leg.Reach);
            return lowest;
        }

        /// <summary>The parachutes it can come down on, once nothing is left under them.</summary>
        public ChuteSpec? Parachutes(int stage)
        {
            foreach (PlacedPart p in Parts)
                if (p.Stage == stage && p.Spec.Parachutes != null) return p.Spec.Parachutes;
            return null;
        }

        /// <summary>The first stage of what it brings to orbit. A capsule's trunk and the capsule itself are two of them.</summary>
        public int PayloadStage
        {
            get
            {
                for (int i = 0; i < Stages.Count; i++) if (Stages[i].Engine == null) return i;
                return Stages.Count - 1;
            }
        }

        /// <summary>Whether people ride on it.</summary>
        public bool Crewed => Parts.Any(p => p.Spec.Seats > 0);

        /// <summary>The small engines of the capsule on top.</summary>
        public JetSpec? Jets => Parts.Where(p => p.Stage >= PayloadStage).Select(p => p.Spec.Jets).FirstOrDefault(jets => jets != null);

        /// <summary>Whether a stage has a nose that opens and stays on it.</summary>
        public bool HasJaws(int stage) => Jaws(stage) != null;
        /// <summary>The jaws of a stage whose nose opens like that.</summary>
        public JawsSpec? Jaws(int stage) => Parts.Select(p => p.Stage == stage ? p.Spec.Shell?.Jaws : null).FirstOrDefault(jaws => jaws != null);

        public LegSpec? Legs(int stage) =>
            Parts.Where(p => p.Stage == stage && p.Spec.Leg != null && p.Count >= 3).Select(p => p.Spec.Leg).FirstOrDefault();

        /// <summary>The most the thrusters can pitch and roll it, about a center of mass.</summary>
        public (double pitch, double roll) ThrusterTorque(int stage, double center)
        {
            double inside = 0, pitch = 0, roll = 0;
            foreach (PlacedPart p in Parts)
            {
                if (p.Stage < stage) continue;
                inside = Math.Max(inside, p.Spec.ThrusterTorque);
                double push = p.Spec.ThrusterForce * p.Count;
                // Blocks sit all round, so half of them can push any one way.
                pitch += push / 2 * Math.Abs(p.Bottom + p.Spec.Length / 2 - center);
                roll += push * p.Offset;
            }
            return (inside + pitch, inside + roll);
        }

        /// <summary>A stage's engines, seen from below.</summary>
        public IReadOnlyList<Bell> Bells(int stage, bool lit = false, bool landing = false)
        {
            var bells = new List<Bell>();
            foreach (PlacedPart part in Parts)
                if (part.Stage == stage && part.Spec.Engine != null) Bell.Add(bells, part.Spec.Engine, part.Spec.Diameter, 0, 0, lit, landing);
            return bells;
        }

        public double[] FullTanks() => Stages.Select(s => s.Propellant).ToArray();

        /// <summary>
        /// Speed a stage can add in a vacuum (Tsiolkovsky), carrying everything above it.
        /// </summary>
        public double IdealDeltaV(int stage, bool fairing)
        {
            Stage s = Stages[stage];
            if (s.Engine == null) return 0;
            double[] tanks = FullTanks();
            double full = Mass(stage, fairing, tanks).Mass;
            return s.Engine.IspVacuum * Constants.StandardGravity * Math.Log(full / (full - s.Propellant));
        }

        private static MassProperties DryMass(List<PlacedPart> parts, bool fairing)
        {
            var total = new MassProperties(0, 0, 0, 0);
            foreach (PlacedPart p in parts)
            {
                double mass = p.Spec.Mass * p.Count;
                double middle = p.Bottom + p.Spec.Length / 2;
                total = total.Plus(p.Offset > 0
                    ? MassProperties.Ring(mass, p.Offset, middle)
                    : MassProperties.Cylinder(mass, p.Spec.MeanWidth / 2, p.Spec.Length, middle));
                if (p.Spec.Shell is ShellSpec shell && (fairing || shell.Jaws != null))
                    total = total.Plus(MassProperties.Tube(shell.Mass, (shell.Jaws?.Diameter ?? p.Spec.Diameter) / 2, shell.Length, p.Top + shell.Length / 2));
            }
            return total;
        }
    }
}
