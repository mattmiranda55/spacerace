using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace SpaceRace.Flight
{
    /// <summary>A workshop as it's saved, and stock designs turned into one.</summary>
    public static class CraftFile
    {
        private sealed class Saved
        {
            [JsonProperty(Required = Required.Always)] public string Name = "";
            [JsonProperty(Required = Required.Always)] public List<SavedPart> Parts = new List<SavedPart>();
        }

        private sealed class SavedPart
        {
            [JsonProperty(Required = Required.Always)] public int Id;
            [JsonProperty(Required = Required.Always)] public string Part = "";
            [JsonProperty(Required = Required.AllowNull)] public int? On;
            [JsonProperty(Required = Required.Always)] public double[] At = { };
            [JsonProperty(Required = Required.Always)] public double[] Turn = { };
            [JsonProperty(Required = Required.Always)] public double[] Twist = { };
            [JsonProperty(Required = Required.Always)] public int Set;
            /// <summary>Left out for parts the player never moved to another stage.</summary>
            [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)] public int Stage;
        }

        public static string ToJson(Craft craft) => JsonConvert.SerializeObject(new Saved
        {
            Name = craft.Name,
            Parts = craft.Parts.Select(part => new SavedPart
            {
                Id = part.Id, Part = part.Spec.Id, On = part.On, Set = part.Set, Stage = part.Stage,
                At = new[] { part.Pose.At.X, part.Pose.At.Y, part.Pose.At.Z },
                Turn = Numbers(part.Pose.Turn), Twist = Numbers(part.Twist),
            }).ToList(),
        }, Formatting.Indented);

        public static Craft FromJson(string json, Catalog catalog)
        {
            Saved saved = JsonConvert.DeserializeObject<Saved>(json, Catalog.Strict)!;
            return new Craft(saved.Name, saved.Parts.Select(part => new CraftPart(part.Id, catalog.Part(part.Part), part.On,
                new Pose(new Vec3d(part.At[0], part.At[1], part.At[2]), Turn(part.Turn)), Turn(part.Twist), part.Set, part.Stage)));
        }

        private static double[] Numbers(Quatd turn) => new[] { turn.W, turn.X, turn.Y, turn.Z };
        private static Quatd Turn(double[] numbers) => new Quatd(numbers[0], numbers[1], numbers[2], numbers[3]);

        /// <summary>A stock design, standing with its bottom at a height.</summary>
        public static Craft FromDesign(DesignSpec design, Catalog catalog, double bottom)
        {
            var parts = new List<CraftPart>();
            double height = bottom;
            int? below = null;
            int set = 0;
            foreach (StackEntry entry in design.Stack)
                for (int i = 0; i < entry.Count; i++)
                {
                    PartSpec spec = catalog.Part(entry.Part);
                    var part = new CraftPart(parts.Count + 1, spec, below, new Pose(new Vec3d(0, height, 0), Quatd.Identity), Quatd.Identity, 0);
                    parts.Add(part);
                    below = part.Id;
                    foreach (AroundEntry side in entry.Around)
                    {
                        PartSpec own = catalog.Part(side.Part);
                        set++;
                        for (int k = 0; k < side.Count; k++)
                        {
                            double round = 2 * Math.PI * k / side.Count + Math.PI / 2 + side.Turn * Constants.Degree;
                            Quatd turn = Quatd.FromAxisAngle(Vec3d.UnitY, round);
                            Vec3d at = part.Pose.At + new Vec3d(0, side.Up, 0) + turn.Rotate(Fit.Front) * ((spec.Diameter + own.Diameter) / 2);
                            if (spec.Shape != null)
                            {
                                // It lies along a side that leans in.
                                double low = side.Up, high = side.Up + own.Length;
                                turn = (turn * Quatd.FromAxisAngle(Vec3d.UnitX, -Math.Atan2((spec.WidthAt(low) - spec.WidthAt(high)) / 2, own.Length))).Normalized;
                                Vec3d middle = part.Pose.At + new Vec3d(0, (low + high) / 2, 0) + Quatd.FromAxisAngle(Vec3d.UnitY, round).Rotate(Fit.Front) * ((spec.WidthAt(low) + spec.WidthAt(high)) / 4);
                                at = middle + turn.Rotate(Fit.Front * (own.Diameter / 2) - new Vec3d(0, own.Length / 2, 0));
                            }
                            parts.Add(new CraftPart(parts.Count + 1, own, part.Id, new Pose(at, turn), Quatd.Identity, set));
                        }
                    }
                    height += spec.Length;
                }
            return new Craft(design.Name, parts);
        }
    }
}
