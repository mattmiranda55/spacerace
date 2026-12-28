using System;
using Newtonsoft.Json;

namespace SpaceRace.Flight
{
    /// <summary>
    /// A capsule's parachutes: small ones that slow and steady it, then big ones that let it down. They pull at the knot where all their
    /// straps meet, so the capsule swings under that by itself.
    /// </summary>
    public sealed class ChuteSpec
    {
        /// <summary>How high the knot is above the part's bottom, and how far it is toward the cover they come out of.</summary>
        [JsonProperty(Required = Required.Always)] public double Knot { get; set; }
        [JsonProperty(Required = Required.Always)] public double KnotOut { get; set; }
        /// <summary>Which side the cover is on, in degrees from the part's front toward its x.</summary>
        [JsonProperty(Required = Required.Always)] public double OpensToward { get; set; }
        /// <summary>The fastest it can come down, in m/s.</summary>
        [JsonProperty(Required = Required.Always)] public double SafeSpeed { get; set; }
        [JsonProperty(Required = Required.Always)] public CanopySpec Drogues { get; set; } = null!;
        [JsonProperty(Required = Required.Always)] public CanopySpec Mains { get; set; } = null!;

        /// <summary>That side, in the part's own axes.</summary>
        [JsonIgnore] public Vec3d Opens => Fit.Front * Math.Cos(OpensToward * Constants.Degree) + Vec3d.UnitX * Math.Sin(OpensToward * Constants.Degree);

        /// <summary>Drag of them all, as coefficient times area. The mains let the drogues go.</summary>
        /// <param name="drogues">Seconds since the drogues went out. Negative before that.</param>
        public double DragArea(double drogues, double mains) => mains >= 0 ? Mains.DragArea(mains) : Drogues.DragArea(drogues);
    }

    /// <summary>One kind of parachute.</summary>
    public sealed class CanopySpec
    {
        [JsonProperty(Required = Required.Always)] public int Count { get; set; }
        /// <summary>Across, once it's open.</summary>
        [JsonProperty(Required = Required.Always)] public double Diameter { get; set; }
        [JsonProperty(Required = Required.Always)] public double DragCoefficient { get; set; }
        /// <summary>The fastest it can be going when it opens, in m/s.</summary>
        [JsonProperty(Required = Required.Always)] public double MostSpeed { get; set; }
        /// <summary>Seconds until its lines are tight, and seconds it then takes to fill.</summary>
        [JsonProperty(Required = Required.Always)] public double Stretch { get; set; }
        [JsonProperty(Required = Required.Always)] public double Fill { get; set; }
        /// <summary>A big one is held half shut by a line round its mouth first, so it doesn't pull too hard. This is how wide that is, as a share, and for how many seconds. 0 for none.</summary>
        public double Reefed { get; set; }
        public double ReefedFor { get; set; }
        /// <summary>Meters of strap from the knot to where its lines meet, and of lines from there to its edge.</summary>
        [JsonProperty(Required = Required.Always)] public double Riser { get; set; }
        [JsonProperty(Required = Required.Always)] public double Lines { get; set; }
        /// <summary>Degrees that each leans out, so they don't push into each other.</summary>
        [JsonProperty(Required = Required.Always)] public double Lean { get; set; }

        private const double ReefFills = 1.2;

        /// <summary>How wide it is after some seconds, as a share of all the way open.</summary>
        public double Width(double since)
        {
            double t = since - Stretch;
            if (t <= 0) return 0;
            if (Reefed <= 0) return Math.Min(t / Fill, 1);
            return t < ReefedFor ? Reefed * Math.Min(t / ReefFills, 1) : Reefed + (1 - Reefed) * Math.Min((t - ReefedFor) / Fill, 1);
        }

        public double DragArea(double since)
        {
            double wide = Width(since);
            return Count * DragCoefficient * Math.PI / 4 * Diameter * Diameter * wide * wide;
        }
    }

    /// <summary>How a capsule floats: it goes under, comes back up, and then rides the swell.</summary>
    internal static class Floating
    {
        private const double SeaDensity = 1_025, Damping = 0.28, LeanSettles = 3, LeanEvery = 3.4;

        /// <param name="since">Seconds since it hit the water.</param>
        /// <param name="speed">How fast it hit, in m/s.</param>
        /// <param name="lean">How it leaned then: a turn, with south along z and up along y.</param>
        /// <returns>How high its bottom is above the sea, and how it leans now.</returns>
        public static (double height, Vec3d lean) At(double since, double speed, Vec3d lean, double mass, double width)
        {
            // The sea pushes back like a spring, and half a ball of water has to move along with it.
            double radius = width / 2, area = Math.PI * radius * radius, draft = mass / (SeaDensity * area);
            double swing = Math.Sqrt(SeaDensity * Constants.StandardGravity * area / (mass + 4 / 3.0 * SeaDensity * radius * radius * radius));
            double turns = swing * Math.Sqrt(1 - Damping * Damping), fades = Math.Exp(-Damping * swing * since);
            double bob = fades * (draft * Math.Cos(turns * since) + (Damping * swing * draft - speed) / turns * Math.Sin(turns * since));
            double calm = 1 - Math.Exp(-since / 5);
            double swell = calm * (0.16 * Math.Sin(since * 0.9) + 0.07 * Math.Sin(since * 1.57 + 1));
            Vec3d rocks = new Vec3d(Math.Sin(since * 0.83), 0, Math.Sin(since * 1.13 + 2) * 0.7) * (calm * 3.5 * Constants.Degree);
            return (bob - draft + swell, lean * (Math.Exp(-since / LeanSettles) * Math.Cos(2 * Math.PI * since / LeanEvery)) + rocks);
        }
    }
}
