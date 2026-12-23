using System;
using System.Collections.Generic;
using System.Linq;

namespace SpaceRace.Flight
{
    /// <summary>
    /// A rocket from the VAB, ready to fly. It never changes in flight: what's still on it is in <see cref="FlightState"/>.
    /// Parts keep one set of axes from the pad to the end: the start of the rocket is over 0, and the lowest point is level with it.
    /// </summary>
    public sealed class BuiltRocket
    {
        public readonly string Name;
        public readonly IReadOnlyList<CraftPart> Parts;
        public readonly Sections Sections;
        /// <summary>The first one goes first. Parts are numbers in <see cref="Parts"/>.</summary>
        internal readonly IReadOnlyList<IReadOnlyList<int>> Stages;
        /// <summary>The section that flies on when the rest let go.</summary>
        internal readonly int Last;
        /// <summary>The top of the rocket, in meters above the ground.</summary>
        public readonly double Height;
        private readonly double[] _tanks;

        public int StageCount => Stages.Count;

        public BuiltRocket(Craft craft)
        {
            if (craft.Rocket.Count == 0) throw new ArgumentException("There's no rocket.");
            Name = craft.Name;
            var own = new Craft(craft.Name, craft.Rocket);
            var (low, high) = BuiltPiece.Reach(own.Rocket.SelectMany(part => BuiltPiece.Rim.Of(part, part.Spec.Shell != null)));
            Vec3d start = own.Rocket[0].Pose.At;
            own.Shift(new Vec3d(-start.X, -low, -start.Z));
            Height = high - low;
            Parts = own.Rocket;
            var staging = new Staging(own);
            Sections = staging.Sections;
            var numbers = Enumerable.Range(0, Parts.Count).ToDictionary(i => Parts[i].Id);
            Stages = staging.Stages.Select(stage => (IReadOnlyList<int>)stage.SelectMany(item => item.Parts).Select(part => numbers[part.Id]).ToList()).ToList();
            Last = Sections.Last(Parts);
            _tanks = new double[Sections.Count];
            foreach (CraftPart part in Parts) _tanks[Sections.Of(part)] += part.Spec.Propellant;
        }

        /// <summary>Kilograms a section holds when it's full.</summary>
        public double FullTank(int section) => _tanks[section];

        internal FlightState OnPad(GroundSite site, double time) => new FlightState
        {
            Time = time, Spot = site, Propellant = (double[])_tanks.Clone(), Attached = Enumerable.Repeat(true, Sections.Count).ToArray(),
            Shells = Parts.Select(part => part.Spec.Shell != null).ToArray(), Asked = new bool[Parts.Count],
        };
    }
}
