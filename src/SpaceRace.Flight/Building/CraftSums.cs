using System;
using System.Collections.Generic;
using System.Linq;

namespace SpaceRace.Flight
{
    /// <summary>What a rocket in the workshop weighs and costs, where it balances and where its engines push.</summary>
    public sealed class CraftSums
    {
        private const double SeaLevel = 101_325;

        /// <summary>Kilograms, with full tanks.</summary>
        public double Mass { get; private set; }
        public readonly double Price, Height;
        public Vec3d Balance { get; private set; }
        /// <summary>Newtons at sea level, from engines with nothing joined below them.</summary>
        public readonly double Thrust;
        public readonly Vec3d PushedAt, PushedTo;
        /// <summary>Where the air pushes when the rocket leans. Below <see cref="Balance"/> it flies straight on its own.</summary>
        public readonly Vec3d AirAt;

        public double ThrustToWeight => Thrust / (Mass * Constants.StandardGravity);

        public CraftSums(Craft craft)
        {
            IReadOnlyList<CraftPart> rocket = craft.Rocket;
            var free = new HashSet<(int, Vec3d)>(craft.FreeEnds().Select(end => (end.Part, end.At)));
            double low = double.PositiveInfinity, high = double.NegativeInfinity;
            foreach (CraftPart part in rocket)
            {
                PartSpec spec = part.Spec;
                Add(spec.Mass + spec.Propellant, part.Middle);
                if (spec.Shell != null) Add(spec.Shell.Mass, part.Pose.Point(new Vec3d(0, spec.Length + spec.Shell.Length / 2, 0)));
                Price += spec.Price;
                foreach (double end in new[] { part.Pose.At.Y, part.Pose.Point(new Vec3d(0, spec.Length + (spec.Shell == null ? 0 : spec.Shell.Length), 0)).Y })
                {
                    low = Math.Min(low, end);
                    high = Math.Max(high, end);
                }
                if (spec.Engine == null || !free.Contains((part.Id, part.Pose.At))) continue;
                double push = spec.Engine.FullThrust(SeaLevel);
                Thrust += push;
                PushedAt += part.Pose.At * push;
                PushedTo += part.Up * push;
            }
            if (rocket.Count == 0) return;
            Height = high - low;
            Balance /= Mass;
            var built = new BuiltRocket(craft);
            double air = new BuiltPiece(built, built.OnPad(default, 0)).SidePushHeight();
            AirAt = new Vec3d(Balance.X, air + rocket[0].Pose.At.Y - built.Parts[0].Pose.At.Y, Balance.Z);
            if (Thrust == 0) return;
            PushedAt /= Thrust;
            PushedTo = PushedTo.Normalized;

            void Add(double mass, Vec3d at)
            {
                Mass += mass;
                Balance += at * mass;
            }
        }
    }
}
