using System;
using System.Linq;

namespace SpaceRace.Flight
{
    /// <summary>
    /// A launch pad: where it stands, how high its ground is, and where fire and water come out of it. art/outer-banks/scene.py and
    /// heavy_pad.py have the same numbers. Turns go from east toward north, and heights are above the flat ground around it.
    /// </summary>
    public sealed class LaunchPad
    {
        /// <summary>The flat one with a trench to one side and two stacks that pour water on it.</summary>
        public static readonly LaunchPad Trench = new LaunchPad(GroundSite.Homebase, hole: 3, mouths: new[] { 150 * Constants.Degree }, mouth: 19, mouthWidth: 2.4,
            smokeFrom: -2, smokeTo: -0.5, puff: 2.5, puffEvery: 1 / 45.0) { Depth = 3, Open = 9 };
        /// <summary>The raised one with a tunnel right through it, for the heavy lifter.</summary>
        public static readonly LaunchPad Raised = new LaunchPad(GroundSite.HeavyPad, hole: 8.2, mouths: new[] { 0, Math.PI }, mouth: 25, mouthWidth: 10,
            smokeFrom: 0.8, smokeTo: 8, puff: 8, puffEvery: 1 / 80.0) { Rush = 0.55, Swell = 2.2, Linger = 1.6, Deck = 15.4, DeckWidth = 24, FootWidth = 46.2 };

        /// <summary>One of the trench pad's stacks stands this way from the middle, and the other across from it.</summary>
        public const double StackTurn = 0;
        /// <summary>Where the water leaves a stack: meters from the middle, meters up, and how wide.</summary>
        public const double Lip = 8.2, LipHeight = 5.6, LipWidth = 2.5;
        /// <summary>Where the middle of it lands, in meters from the middle of the pad.</summary>
        public const double Splash = 2.1;
        /// <summary>Where the raised pad's water leaves the ring round the engines: meters from the middle, and meters up.</summary>
        public const double RingOut = 10.15, RingHeight = 16.15;

        /// <summary>Only a base wider than this fills the raised pad's hole.</summary>
        private const double FillsHole = 10;
        /// <summary>Anything beside the middle of the rocket has to start this high to stay clear of the raised pad's deck.</summary>
        private const double ClearsDeck = 3.5;

        /// <summary>Its height is where the bottom of the rocket goes.</summary>
        public readonly GroundSite Site;
        /// <summary>Engines this close to the middle blow into the pad instead of over the ground, in meters.</summary>
        public readonly double Hole;
        /// <summary>The ways the smoke comes out.</summary>
        internal readonly double[] Mouths;
        /// <summary>Meters from the middle to a mouth, how wide it is, and the heights that smoke comes out at.</summary>
        internal readonly double Mouth, MouthWidth, SmokeFrom, SmokeTo;
        /// <summary>How wide a puff starts, and the seconds between two.</summary>
        internal readonly double Puff, PuffEvery;
        /// <summary>How deep the ground is at a mouth.</summary>
        internal double Depth { get; private set; }
        /// <summary>From here to the mouth there's no roof, in meters from the middle. 0 for a roof all the way.</summary>
        internal double Open { get; private set; }
        /// <summary>How fast the smoke comes out, how fast it swells and how long it lasts, next to the trench pad's for the same engines.</summary>
        internal double Rush { get; private set; } = 1;
        internal double Swell { get; private set; } = 1;
        internal double Linger { get; private set; } = 1;
        /// <summary>How high the deck is, and how wide it and the foot of its slopes are.</summary>
        private double Deck { get; set; }
        private double DeckWidth { get; set; }
        private double FootWidth { get; set; }

        private LaunchPad(GroundSite site, double hole, double[] mouths, double mouth, double mouthWidth, double smokeFrom, double smokeTo, double puff, double puffEvery)
        {
            Site = site; Hole = hole; Mouths = mouths; Mouth = mouth; MouthWidth = mouthWidth; SmokeFrom = smokeFrom; SmokeTo = smokeTo; Puff = puff; PuffEvery = puffEvery;
        }

        /// <summary>The concrete that lies flat on the ground: its middles in the planet's own frame, and half its widths. The trench pad, two landing pads, and what's round the raised pad.</summary>
        internal static readonly (Vec3d at, double half)[] Slabs =
        {
            (OnGround(GroundSite.Homebase), 19), (OnGround(GroundSite.LandingPad), 26),
            (OnGround(new GroundSite(GroundSite.LandingPad.Latitude + GroundSite.LandingPadsApart / CelestialBody.Earth.Radius, GroundSite.LandingPad.Longitude)), 26), (OnGround(GroundSite.HeavyPad), 43),
        };

        private static Vec3d OnGround(GroundSite site) => CelestialBody.Earth.PointAbove(new GroundSite(site.Latitude, site.Longitude), 0, 0);

        /// <param name="at">In the planet's own frame.</param>
        internal static bool OnConcrete(Vec3d at) => Slabs.Any(slab => (at - slab.at).Length < slab.half);

        /// <summary>Whether a spot in the planet's own frame is on the thick concrete that holds the raised pad and its tower.</summary>
        internal static bool AtRaised(Vec3d at) => (at - Slabs[^1].at).Length < Slabs[^1].half;

        /// <summary>The one a rocket from the VAB starts from.</summary>
        public static LaunchPad For(BuiltRocket rocket) =>
            rocket.Parts[0].Spec.Diameter > FillsHole && rocket.Parts.All(part => part.Pose.At.Y > ClearsDeck || new Vec3d(part.Pose.At.X, 0, part.Pose.At.Z).Length < 0.1) ? Raised : Trench;

        /// <summary>How a rocket is turned on a pad, in radians. The large ship's door has to be on the side its walkway comes to.</summary>
        internal static double HeadingAt(GroundSite site) => site.Equals(Raised.Site) ? Math.PI : 0;

        /// <summary>The middle of the pad, level with the flat ground around it, in the world.</summary>
        public Vec3d Middle(CelestialBody body, double time) => body.PointAbove(Site, -Site.Height, time);

        /// <summary>How high the ground under a point is. It's 0 everywhere but on the raised pad.</summary>
        public static double GroundUnder(CelestialBody body, Vec3d position, double time)
        {
            if (!ReferenceEquals(body, CelestialBody.Earth)) return 0;
            Vec3d middle = Raised.Middle(body, time);
            double beside = (position - middle).Without(CelestialBody.Up(middle)).Length;
            // The other side of the planet is beside it too, but not over it.
            return beside < Raised.FootWidth / 2 && Vec3d.Dot(position, middle) > 0 ? Raised.HeightAt(beside) : 0;
        }

        /// <summary>How high the pad is this many meters from its middle. In the hole that's where a rocket rests.</summary>
        private double HeightAt(double beside)
        {
            if (beside < Hole) return Site.Height;
            return Deck * Math.Clamp((FootWidth / 2 - beside) / ((FootWidth - DeckWidth) / 2), 0, 1);
        }
    }
}
