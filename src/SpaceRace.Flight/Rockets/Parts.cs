using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace SpaceRace.Flight
{
    [JsonConverter(typeof(StringEnumConverter))]
    public enum PartKind { Engine, Tank, Decoupler, Guidance, Nose, Fairing, Leg, Fin, Thrusters, Satellite, Adapter, Station }

    [JsonConverter(typeof(StringEnumConverter))]
    public enum RatedAt { SeaLevel, Vacuum }

    /// <summary>One kind of part, as written in data/parts.json. Meters, kilograms, newtons, seconds, degrees, dollars.</summary>
    public sealed class PartSpec
    {
        [JsonProperty(Required = Required.Always)] public string Id { get; set; } = "";
        [JsonProperty(Required = Required.Always)] public string Name { get; set; } = "";
        [JsonProperty(Required = Required.Always)] public PartKind Kind { get; set; }
        /// <summary>At the bottom, if it isn't the same width all the way up.</summary>
        [JsonProperty(Required = Required.Always)] public double Diameter { get; set; }
        [JsonProperty(Required = Required.Always)] public double Length { get; set; }
        /// <summary>For a part that changes width: heights above its bottom and the diameter at each, from the bottom up.</summary>
        public double[][]? Shape { get; set; }
        /// <summary>Empty mass.</summary>
        [JsonProperty(Required = Required.Always)] public double Mass { get; set; }
        [JsonProperty(Required = Required.Always)] public double Price { get; set; }
        public double Propellant { get; set; }
        /// <summary>Kilograms of that which are burned last, together with what the others keep, so what's left for a landing is spread along the ship.</summary>
        public double Kept { get; set; }
        /// <summary>How many people it carries.</summary>
        public int Seats { get; set; }
        /// <summary>Turning force of built-in cold-gas thrusters, about any axis. Their gas isn't counted yet.</summary>
        public double ThrusterTorque { get; set; }
        /// <summary>Push of one jet on a block of thrusters on the side. How well it turns the rocket depends on where it sits.</summary>
        public double ThrusterForce { get; set; }
        /// <summary>Small engines all round that push it any way without turning it.</summary>
        public JetSpec? Jets { get; set; }
        /// <summary>It's made to be joined to a space station.</summary>
        public ModuleSpec? Module { get; set; }
        /// <summary>Drag of a nose at low speed, on its own cross-section.</summary>
        public double? DragCoefficient { get; set; }
        /// <summary>A decoupler that goes on the side of something and holds a booster by its side.</summary>
        public bool Sideways { get; set; }
        /// <summary>A decoupler that's an open ring, so the engine above can light before it lets go.</summary>
        public bool HotStaging { get; set; }
        /// <summary>Drag of one part stuck on the side, or of a skirt, as coefficient times area.</summary>
        public double DragArea { get; set; }
        public EngineSpec? Engine { get; set; }
        public LegSpec? Leg { get; set; }
        public FinSpec? Fin { get; set; }
        public GridFinSpec? GridFin { get; set; }
        public ShellSpec? Shell { get; set; }
        public SkirtSpec? Skirt { get; set; }
        /// <summary>The bottom is a heat shield, to fall on.</summary>
        public ShieldSpec? Shield { get; set; }
        public ChuteSpec? Parachutes { get; set; }
        /// <summary>Two pins that a tower can catch it by, along the part's own x. This is how high their undersides are above its bottom.</summary>
        public double? CatchPins { get; set; }

        /// <summary>The diameter at a height above the bottom.</summary>
        public double WidthAt(double height)
        {
            if (Shape == null) return Diameter;
            int i = 1;
            while (i < Shape.Length - 1 && Shape[i][0] < height) i++;
            double part = Math.Clamp((height - Shape[i - 1][0]) / (Shape[i][0] - Shape[i - 1][0]), 0, 1);
            return Shape[i - 1][1] + (Shape[i][1] - Shape[i - 1][1]) * part;
        }

        /// <summary>The diameter of a cylinder that holds as much.</summary>
        public double MeanWidth => Shape == null ? Diameter : Math.Sqrt((Diameter * Diameter + Diameter * WidthAt(Length) + WidthAt(Length) * WidthAt(Length)) / 3);
    }

    public sealed class JetSpec
    {
        /// <summary>What all that point one way push with, in newtons.</summary>
        [JsonProperty(Required = Required.Always)] public double Push { get; set; }
        [JsonProperty(Required = Required.Always)] public double Isp { get; set; }
    }

    public sealed class EngineSpec
    {
        [JsonProperty(Required = Required.Always)] public double Thrust { get; set; }
        [JsonProperty(Required = Required.Always)] public RatedAt RatedAt { get; set; }
        [JsonProperty(Required = Required.Always)] public double IspSeaLevel { get; set; }
        [JsonProperty(Required = Required.Always)] public double IspVacuum { get; set; }
        [JsonProperty(Required = Required.Always)] public double MinThrottle { get; set; }
        /// <summary>Degrees the bell can swing.</summary>
        [JsonProperty(Required = Required.Always)] public double Gimbal { get; set; }

        /// <summary>How many engines are in it, all alike. Thrust is for all of them.</summary>
        public int Engines { get; set; } = 1;
        /// <summary>Burns its own propellant, flat out from the moment it lights until there's none left.</summary>
        public bool Solid { get; set; }
        /// <summary>How many stay lit for landing.</summary>
        public int LandingEngines { get; set; } = 1;
        /// <summary>Where they sit, for a part that doesn't have one in the middle and the rest in one ring. The ones for landing come first.</summary>
        public List<RingSpec>? Rings { get; set; }
        /// <summary>Radius of one bell's mouth. Only goes with <see cref="Rings"/>.</summary>
        public double Mouth { get; set; }
        /// <summary>How far the mouths are above the bottom of the part.</summary>
        public double MouthUp { get; set; }
        /// <summary>Height of the joints the engines hang from and swing on, above the bottom of the part. 0 when the engines are part of its model.</summary>
        public double Joint { get; set; }

        /// <summary>Propellant per second at full throttle. It stays the same at every altitude; thrust follows Isp.</summary>
        public double MassFlow =>
            Thrust / ((RatedAt == RatedAt.Vacuum ? IspVacuum : IspSeaLevel) * Constants.StandardGravity);

        public double Isp(double pressure) => IspVacuum - (IspVacuum - IspSeaLevel) * Math.Min(pressure / 101_325, 1);

        public double FullThrust(double pressure) => MassFlow * Isp(pressure) * Constants.StandardGravity;
    }

    /// <summary>Engines spaced evenly round the middle.</summary>
    public sealed class RingSpec
    {
        [JsonProperty(Required = Required.Always)] public int Count { get; set; }
        /// <summary>Meters from the middle.</summary>
        [JsonProperty(Required = Required.Always)] public double Out { get; set; }
        /// <summary>Degrees that the first one is turned.</summary>
        public double Turn { get; set; }
    }

    public sealed class LegSpec
    {
        [JsonProperty(Required = Required.Always)] public double MaxDescentSpeed { get; set; }
        /// <summary>How far the foot stands below the bottom of the part it's on.</summary>
        [JsonProperty(Required = Required.Always)] public double Reach { get; set; }
        /// <summary>Seconds to swing down. 0 means it's fixed and always down.</summary>
        public double UnfoldTime { get; set; }
        /// <summary>Only for a leg that swings down. The part's length is from the hinge to the foot.</summary>
        public HingeSpec? Hinge { get; set; }
    }

    /// <summary>How a folding leg is hung, for drawing it. Meters, in the part's own frame while the leg is folded up.</summary>
    public sealed class HingeSpec
    {
        /// <summary>How high the hinge is above the part's bottom, and how far in from its axis toward the rocket.</summary>
        [JsonProperty(Required = Required.Always)] public double Up { get; set; }
        [JsonProperty(Required = Required.Always)] public double In { get; set; }
        /// <summary>How far the foot stands out from the line up through the hinge.</summary>
        [JsonProperty(Required = Required.Always)] public double FootOut { get; set; }
        [JsonProperty(Required = Required.Always)] public double FootHeight { get; set; }
        /// <summary>For a leg with a strut: its height on the rocket, and how far along the leg it holds. 0 for none.</summary>
        public double StrutUp { get; set; }
        public double StrutAlong { get; set; }
    }

    /// <summary>One flat fin.</summary>
    public sealed class FinSpec
    {
        [JsonProperty(Required = Required.Always)] public double Span { get; set; }
        [JsonProperty(Required = Required.Always)] public double RootChord { get; set; }
        [JsonProperty(Required = Required.Always)] public double TipChord { get; set; }
        /// <summary>How far the tip's front edge sits behind the root's.</summary>
        [JsonProperty(Required = Required.Always)] public double Sweep { get; set; }
        /// <summary>Degrees it can fold back along its root, away from the belly, to steer something that falls belly first. 0 for a fin that's fixed.</summary>
        public double Folds { get; set; }

        /// <summary>One side of it, in square meters.</summary>
        public double Area => (RootChord + TipChord) / 2 * Span;
        /// <summary>How far behind the front of its root the air pushes, for small angles.</summary>
        public double PushBehindFront => Sweep / 3 * (RootChord + 2 * TipChord) / (RootChord + TipChord)
            + (RootChord + TipChord - RootChord * TipChord / (RootChord + TipChord)) / 6;
        /// <summary>How far out from its root the air pushes.</summary>
        public double PushOut => Span / 3 * (RootChord + 2 * TipChord) / (RootChord + TipChord);

        /// <summary>Push square to the fin for each radian the air leans on it and each pascal of dynamic pressure, by Barrowman's method.</summary>
        /// <param name="bodyRadius">Of what it's on, which adds to the push.</param>
        public double Slope(double bodyRadius)
        {
            double midSweep = Sweep + TipChord / 2 - RootChord / 2, mid = Math.Sqrt(Span * Span + midSweep * midSweep);
            return (1 + bodyRadius / (Span + bodyRadius)) * 2 * Math.PI * Span * Span / (1 + Math.Sqrt(1 + Math.Pow(2 * mid / (RootChord + TipChord), 2)));
        }
    }

    /// <summary>One steering fin that folds out to guide a falling stage.</summary>
    public sealed class GridFinSpec
    {
        [JsonProperty(Required = Required.Always)] public double Area { get; set; }
        /// <summary>Sideways push per radian, on that area.</summary>
        [JsonProperty(Required = Required.Always)] public double Slope { get; set; }
        /// <summary>Degrees it can turn.</summary>
        [JsonProperty(Required = Required.Always)] public double MaxAngle { get; set; }
        /// <summary>Drag when it's out, as coefficient times area.</summary>
        [JsonProperty(Required = Required.Always)] public double DragArea { get; set; }
        /// <summary>For panels that are built into a part and open like petals. The numbers above are for all of them.</summary>
        public PetalSpec? Petals { get; set; }
    }

    /// <summary>Brake panels in the side of a part, each hinged along its bottom.</summary>
    public sealed class PetalSpec
    {
        [JsonProperty(Required = Required.Always)] public int Count { get; set; }
        /// <summary>Degrees that the first one is turned.</summary>
        [JsonProperty(Required = Required.Always)] public double Turn { get; set; }
        /// <summary>Height of the hinge above the part's bottom.</summary>
        [JsonProperty(Required = Required.Always)] public double Hinge { get; set; }
        /// <summary>Degrees they open.</summary>
        [JsonProperty(Required = Required.Always)] public double Opens { get; set; }
    }

    /// <summary>What a fairing closes over the parts above it. It's thrown away in flight, or it opens and stays.</summary>
    public sealed class ShellSpec
    {
        [JsonProperty(Required = Required.Always)] public double Mass { get; set; }
        [JsonProperty(Required = Required.Always)] public double Length { get; set; }
        [JsonProperty(Required = Required.Always)] public double NoseLength { get; set; }
        /// <summary>For one that opens like jaws just before its part lets go, and shuts again once the stage inside has left.</summary>
        public JawsSpec? Jaws { get; set; }
    }

    /// <summary>A nose that stays on the booster. Heights are from the bottom of the shell.</summary>
    public sealed class JawsSpec
    {
        /// <summary>Where the jaws are hinged. Below it is a collar that doesn't move.</summary>
        [JsonProperty(Required = Required.Always)] public double Hinge { get; set; }
        /// <summary>How wide the nose is, and where it widens to that.</summary>
        [JsonProperty(Required = Required.Always)] public double Diameter { get; set; }
        [JsonProperty(Required = Required.Always)] public double FlareBottom { get; set; }
        [JsonProperty(Required = Required.Always)] public double FlareTop { get; set; }

        /// <summary>Seconds they take to open. The stage inside is let go after that.</summary>
        public const double Opens = 0.8;
        private const double StaysOpen = 5, Shuts = 2.5;
        /// <summary>The stage inside is thrown out this fast, in meters a second, by a push this many seconds long.</summary>
        internal const double ThrowSpeed = 6, ThrowTime = 0.6;
        /// <summary>Seconds from letting go until the bell of the stage inside is out past the hinges and can light.</summary>
        public double ClearAfter => ThrowTime / 2 + Hinge / ThrowSpeed;
        /// <summary>Seconds from when they start to open until they're shut again.</summary>
        public const double ShutAfter = Opens + StaysOpen + Shuts;

        /// <summary>How far open they are, from 0 to 1.</summary>
        /// <param name="since">Seconds since they started to open. Negative before that.</param>
        public static double Openness(double since) =>
            Math.Clamp(Math.Min(since / Opens, (ShutAfter - since) / Shuts), 0, 1);
    }

    /// <summary>
    /// A rounded heat shield. The air pushes square to it everywhere, so all of that push goes through the center of the ball it's
    /// a piece of. That's high above the balance, which holds a capsule shield first. With its weight a little to one side it hangs
    /// at an angle, and that gives it some lift.
    /// </summary>
    public sealed class ShieldSpec
    {
        /// <summary>Radius of that ball.</summary>
        [JsonProperty(Required = Required.Always)] public double Curve { get; set; }
        /// <summary>How far the weight is to one side, in meters.</summary>
        [JsonProperty(Required = Required.Always)] public double OffCenter { get; set; }
        /// <summary>Which side that is, in degrees from the part's front toward its x. The nose leans that way, and the lift pulls that way.</summary>
        [JsonProperty(Required = Required.Always)] public double LiftsToward { get; set; }

        /// <summary>That side, in the part's own axes.</summary>
        [JsonIgnore] public Vec3d Lifts => Fit.Front * Math.Cos(LiftsToward * Constants.Degree) + Vec3d.UnitX * Math.Sin(LiftsToward * Constants.Degree);

        /// <summary>The push along the part and across it, as coefficients on its cross-section, by Newton's method.</summary>
        /// <param name="lean">The sine of the angle to the wind.</param>
        public (double along, double across) Push(double lean, double diameter, double mach)
        {
            double edge = diameter / 2 / Curve, wide = edge * edge, square = lean * lean, steep = 1 - square;
            // Slower than sound, the air has time to get out of the way.
            double t = Math.Clamp((mach - 0.7) / 0.6, 0, 1), strength = 0.55 + 0.3 * t * t * (3 - 2 * t);
            return ((steep * (2 - wide) + square * wide / 2) * strength, wide * lean * Math.Sqrt(steep) * strength);
        }
    }

    /// <summary>The flared bottom of a booster. Heights are from the bottom of the part.</summary>
    public sealed class SkirtSpec
    {
        /// <summary>At its widest, which is the bottom.</summary>
        [JsonProperty(Required = Required.Always)] public double Diameter { get; set; }
        [JsonProperty(Required = Required.Always)] public double Bottom { get; set; }
        [JsonProperty(Required = Required.Always)] public double Top { get; set; }

        /// <summary>Sideways push for each radian of lean and each pascal of dynamic pressure, by Barrowman's method.</summary>
        /// <param name="body">Diameter of the part above it.</param>
        public double Slope(double body) => Math.PI / 2 * (Diameter * Diameter - body * body);
        /// <summary>The height where that push acts.</summary>
        public double PushAt(double body) => Top - (Top - Bottom) / 3 * (1 + Diameter / (Diameter + body));
    }

    public sealed class DesignSpec
    {
        [JsonProperty(Required = Required.Always)] public string Id { get; set; } = "";
        [JsonProperty(Required = Required.Always)] public string Name { get; set; } = "";
        /// <summary>From the bottom up.</summary>
        [JsonProperty(Required = Required.Always)] public List<StackEntry> Stack { get; set; } = new List<StackEntry>();
    }

    public sealed class StackEntry
    {
        [JsonProperty(Required = Required.Always)] public string Part { get; set; } = "";
        public int Count { get; set; } = 1;
        public List<AroundEntry> Around { get; set; } = new List<AroundEntry>();
    }

    /// <summary>Parts spaced evenly round the side of a stack part.</summary>
    public sealed class AroundEntry
    {
        [JsonProperty(Required = Required.Always)] public string Part { get; set; } = "";
        [JsonProperty(Required = Required.Always)] public int Count { get; set; }
        /// <summary>Meters above the bottom of what they're on.</summary>
        public double Up { get; set; }
        /// <summary>How far round from the side the first one is, in degrees.</summary>
        public double Turn { get; set; }
    }

    /// <summary>Every known part and stock design. A misspelled or missing field is an error, not a silent zero.</summary>
    public sealed class Catalog
    {
        private sealed class PartsFile { [JsonProperty(Required = Required.Always)] public List<PartSpec> Parts { get; set; } = new List<PartSpec>(); }
        private sealed class DesignsFile { [JsonProperty(Required = Required.Always)] public List<DesignSpec> Designs { get; set; } = new List<DesignSpec>(); }

        internal static readonly JsonSerializerSettings Strict =
            new JsonSerializerSettings { MissingMemberHandling = MissingMemberHandling.Error };

        private readonly Dictionary<string, PartSpec> _parts;
        private readonly Dictionary<string, DesignSpec> _designs;

        private Catalog(IEnumerable<PartSpec> parts, IEnumerable<DesignSpec> designs)
        {
            _parts = parts.ToDictionary(p => p.Id);
            _designs = designs.ToDictionary(d => d.Id);
        }

        /// <summary>Takes the text of the files, because where files live is the game's business.</summary>
        public static Catalog FromJson(string partsJson, string designsJson) => new Catalog(
            JsonConvert.DeserializeObject<PartsFile>(partsJson, Strict)!.Parts,
            JsonConvert.DeserializeObject<DesignsFile>(designsJson, Strict)!.Designs);

        public IEnumerable<string> DesignIds => _designs.Keys;
        /// <summary>In the order they're written in the file.</summary>
        public IEnumerable<PartSpec> Parts => _parts.Values;

        public PartSpec Part(string id) =>
            _parts.TryGetValue(id, out PartSpec? p) ? p : throw new ArgumentException($"No part called '{id}'.");

        public DesignSpec Design(string id) =>
            _designs.TryGetValue(id, out DesignSpec? d) ? d : throw new ArgumentException($"No design called '{id}'.");

        public Rocket Build(string designId) => Build(Design(designId));

        public Rocket Build(DesignSpec design) => new Rocket(design, Part);
    }
}
