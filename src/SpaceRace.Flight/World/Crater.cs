using System;
using System.Linq;

namespace SpaceRace.Flight
{
    /// <summary>
    /// The hole a crash leaves in sand, worked out from what hit it: how heavy, how fast, at what slant, and how much propellant was left to blow up.
    /// It's there to look at. Nothing lands in it.
    /// </summary>
    public readonly struct Crater
    {
        /// <summary>Of dry sand, in kg/m^3.</summary>
        private const double Sand = 1_600;
        /// <summary>Holsapple, "The scaling of impact processes in planetary sciences" (1993), for dry sand where weight holds the hole back.</summary>
        private const double Dug = 0.132, DugPower = 3 * 0.41 / (2 + 0.41);
        /// <summary>Half the width and the depth of a hole, for the cube root of what's missing from it.</summary>
        private const double Wide = 1.25, Deep = 0.5;
        /// <summary>Kinney and Graham, "Explosive shocks in air": a kilogram of TNT on the ground leaves a hole this many meters wide, and the width goes with the cube root.</summary>
        private const double Blown = 0.8;
        /// <summary>
        /// How much TNT a kilogram of propellant is worth. It's little when a tank just tears open, and more the harder it hits, because that mixes it. Large amounts never
        /// mix all through. In the range NASA and the Air Force found in Project Pyro, but the curve is a guess.
        /// </summary>
        private const double LeastWorth = 0.03, MostWorth = 0.2, MixesAt = 60, MixesUpTo = 1e6;
        /// <summary>A hole in thick concrete with steel in it is this wide next to one in sand. It's a guess.</summary>
        private const double InConcrete = 0.4;
        /// <summary>A hole in the sand is gone this close to concrete, in meters.</summary>
        private const double Holds = 2.5;
        /// <summary>The smallest hole there is to see, in meters from its middle.</summary>
        private const double Smallest = 0.4;
        /// <summary>The rim is this high for the depth, and past this many times the hole's size the ground is as it was.</summary>
        private const double RimShare = 0.22;
        public const double Ends = 1.9;

        /// <summary>Its middle, level with the ground, and the way it's longest, or the way what hit it was going. In the planet's own frame.</summary>
        public readonly Vec3d At, Along;
        public Vec3d Across => Vec3d.Cross(CelestialBody.Up(At), Along);
        /// <summary>From its middle to the rim, along and across, and how deep it is, in meters.</summary>
        public readonly double HalfLong, HalfWide, Depth;
        /// <summary>How far round it the ground is burnt, in meters.</summary>
        public readonly double Burnt;
        /// <summary>From 0 to 1, how much more of the sand was thrown forward than back.</summary>
        public readonly double Skew;
        /// <summary>Its own shape comes from this.</summary>
        public readonly ulong Mark;
        /// <summary>Slabs near a hole in the sand, which it stops at: their middles along it and across, and half their widths.</summary>
        private readonly (double along, double across, double half)[] _slabs;

        private Crater(Vec3d at, Vec3d along, double halfLong, double halfWide, double depth, double burnt, double skew, ulong mark, (double, double, double)[] slabs)
        {
            _slabs = slabs; At = at; Along = along; HalfLong = halfLong; HalfWide = halfWide; Depth = depth; Burnt = burnt; Skew = skew; Mark = mark;
        }

        /// <summary>What kind of thing it was that hit the ground.</summary>
        public readonly struct Hit
        {
            /// <summary>Kilograms, with the propellant in it.</summary>
            public readonly double Mass, Propellant;
            /// <summary>Meters.</summary>
            public readonly double Width, Length;
            /// <summary>In the planet's own frame, like the way its nose points.</summary>
            public readonly Vec3d Speed, Nose;

            public Hit(double mass, double propellant, double width, double length, Vec3d speed, Vec3d nose) { Mass = mass; Propellant = propellant; Width = width; Length = length; Speed = speed; Nose = nose; }
        }

        /// <param name="at">On the ground, in the planet's own frame.</param>
        /// <returns>Null when it only scratches the sand.</returns>
        public static Crater? Of(Hit hit, Vec3d at, double gravity, ulong mark)
        {
            Vec3d up = CelestialBody.Up(at);
            double down = Math.Max(-Vec3d.Dot(hit.Speed, up), 0), speed = hit.Speed.Length;
            double missing = 0;
            if (down > 0.5)
            {
                double radius = Math.Cbrt(3 / (4 * Math.PI) * Math.PI / 4 * hit.Width * hit.Width * hit.Length);
                missing = hit.Mass / Sand * Dug * Math.Pow(gravity * radius / (down * down), -DugPower);
            }
            double worth = (LeastWorth + (MostWorth - LeastWorth) * (1 - Math.Exp(-speed * speed / (MixesAt * MixesAt)))) / Math.Sqrt(1 + hit.Propellant / MixesUpTo);
            double blown = Blown / 2 * Math.Cbrt(hit.Propellant * worth) / Wide;
            missing += blown * blown * blown;
            bool concrete = LaunchPad.OnConcrete(at);
            double gives = concrete ? InConcrete : 1, size = Wide * Math.Cbrt(missing) * gives;
            if (size < Smallest) return null;

            // Something long that lies down digs a long hole. Something that comes in at a low slant plows on.
            Vec3d nose = hit.Nose.Without(up), slides = hit.Speed.Without(up);
            double lies = nose.Length * hit.Length * 0.3 * gives, flat = speed > 1 ? slides.Length / speed : 0, plows = size * 0.9 * Math.Max(flat - 0.5, 0) / 0.5;
            Vec3d along = lies > plows ? nose : slides;
            along = along.Length > 1e-6 ? along.Normalized : CelestialBody.East(at);
            if (Vec3d.Dot(along, slides) < 0) along = -along;
            double longer = size + Math.Max(lies, plows), less = Math.Sqrt(size / longer);
            double forward = speed > 1 ? Vec3d.Dot(slides, along) / speed : 0;
            Vec3d across = Vec3d.Cross(up, along);
            (double, double, double)[] slabs = concrete ? Array.Empty<(double, double, double)>() : LaunchPad.Slabs.Select(slab => (slab.at - at, slab.half))
                .Where(slab => slab.Item1.Length < longer * Ends + slab.half + Holds).Select(slab => (Vec3d.Dot(slab.Item1, along), Vec3d.Dot(slab.Item1, across), slab.half)).ToArray();
            return new Crater(at, along, longer, size * less, Deep / Wide * size * less, 0.35 * Fireball.Of(hit.Propellant, 1.225).Width, Math.Clamp(forward * 0.6, 0, 0.45), mark, slabs);
        }

        /// <summary>How much higher or lower than before the ground is at a spot, in meters.</summary>
        /// <param name="along">Meters from the middle, along the hole and across it.</param>
        public double HeightAt(double along, double across)
        {
            double x = along / HalfLong, y = across / HalfWide, away = Math.Sqrt(x * x + y * y);
            if (away >= Ends) return 0;
            double left = 1;
            foreach (var slab in _slabs) left *= Smooth((Beside(slab, along, across) - 0.2) / Holds);
            if (left <= 0) return 0;
            double from = From(x, y, away), rim = Depth * RimShare, over = Math.Clamp((away - 1.35) / (Ends - 1.35), 0, 1);
            double height = from < 1 ? -Depth + (Depth + rim) * Math.Pow(from, 2.3) : rim / (from * from * from);
            // Sand slides back in here and there, and big lumps lie about.
            double lumps = 0;
            for (int k = 0; k < 6; k++)
            {
                double way = 2 * Math.PI * Marks.Share(Mark, k + 40), fine = 2.2 * Math.Pow(1.6, k);
                lumps += Math.Sin((x * Math.Cos(way) + y * Math.Sin(way)) * fine + 2 * Math.PI * Marks.Share(Mark, k + 60)) / (k + 1.5);
            }
            return (height + lumps * Depth * 0.055) * (1 - Smooth(over)) * left;
        }

        /// <summary>Whether something hard that lay here is gone. It breaks off a little past the rim.</summary>
        public bool Breaks(double along, double across)
        {
            foreach (var slab in _slabs) if (Beside(slab, along, across) < 0.2) return false;
            double x = along / HalfLong, y = across / HalfWide, away = Math.Sqrt(x * x + y * y);
            return away < Ends && From(x, y, away) < 1.12;
        }

        private static double Beside((double along, double across, double half) slab, double along, double across) =>
            Math.Sqrt((along - slab.along) * (along - slab.along) + (across - slab.across) * (across - slab.across)) - slab.half;

        private static double Smooth(double x)
        {
            x = Math.Clamp(x, 0, 1);
            return x * x * (3 - 2 * x);
        }

        /// <summary>How far out a spot is, with 1 at the rim. No hole in the ground is round: its edge goes in and out.</summary>
        private double From(double x, double y, double away)
        {
            double turn = Math.Atan2(y, x), ragged = 0;
            for (int k = 2; k < 14; k++) ragged += Math.Cos(k * turn + 2 * Math.PI * Marks.Share(Mark, k)) * (0.4 + Marks.Share(Mark, k + 20)) * 0.16 / k;
            return away / (1 + ragged * Math.Min(away * 1.5, 1));
        }

        /// <summary>The same for a spot in the planet's own frame.</summary>
        public double HeightAt(Vec3d spot)
        {
            Vec3d from = spot - At;
            return HeightAt(Vec3d.Dot(from, Along), Vec3d.Dot(from, Across));
        }
    }
}
