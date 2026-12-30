using System;

namespace SpaceRace.Flight
{
    /// <summary>Everything someone who floats can bump into or hold on to, seen from the room they're in. They're a ball, and are where their middle is.</summary>
    public interface IRoom
    {
        /// <summary>What they touch first on the way somewhere, or null. The direction is one long.</summary>
        Touch? Sweep(Vec3d middle, Vec3d direction, double distance);
        /// <summary>The way out for someone who's inside something. Zero for anyone who isn't.</summary>
        Vec3d WayOut(Vec3d middle);
        /// <summary>Whether anything is this close to their middle.</summary>
        bool InReach(Vec3d middle, double reach);
    }

    /// <summary>Someone floating inside a ship. They pull themselves along by whatever is in reach. Away from everything they go on the way they went.</summary>
    public sealed class Floater
    {
        public const double Radius = 0.30;
        /// <summary>How far from their middle they can get hold of something.</summary>
        public const double Reach = 0.95;
        /// <summary>How fast they pull themselves along at most, in m/s, and how quickly they get there or stop, in m/s².</summary>
        public const double Speed = 1.1, Pull = 1.7;
        /// <summary>Waving arms and legs does next to nothing, but it gets anyone to a wall in the end.</summary>
        public const double Wave = 0.12;
        /// <summary>The share of their speed into a wall that they come away with.</summary>
        private const double Bounce = 0.15;
        private const double Skin = 0.01, LongestStep = 1 / 60.0, LongestFrame = 0.1;

        private readonly IRoom _room;
        public Vec3d Middle { get; private set; }
        public Vec3d Velocity { get; private set; }
        /// <summary>Something is close enough to hold on to.</summary>
        public bool Holds { get; private set; }

        public Floater(IRoom room, Vec3d middle, Vec3d velocity = default) { _room = room; Middle = middle; Velocity = velocity; }

        /// <param name="wanted">Where they want to go, up to one long.</param>
        public void Advance(double seconds, Vec3d wanted)
        {
            seconds = Math.Min(seconds, LongestFrame);
            int steps = (int)Math.Ceiling(seconds / LongestStep - 1e-9);
            for (int i = 0; i < steps; i++) Move(seconds / steps, wanted.ClampedTo(1));
        }

        private void Move(double seconds, Vec3d wanted)
        {
            Middle += _room.WayOut(Middle);
            Holds = _room.InReach(Middle, Reach);
            // Holding on also stops them. Without a hold they can only add a little, and never stop.
            if (Holds) Velocity += (wanted * Speed - Velocity).ClampedTo(Pull * seconds);
            else if (Vec3d.Dot(Velocity, wanted) < Speed * wanted.Length) Velocity += wanted * (Wave * seconds);

            Vec3d move = Velocity * seconds;
            for (int i = 0; i < 4 && move.LengthSquared > 1e-14; i++)
            {
                double far = move.Length;
                Vec3d way = move / far;
                if (!(_room.Sweep(Middle, way, far + Skin) is Touch touch))
                {
                    Middle += move;
                    return;
                }
                double free = Math.Clamp(touch.Distance - Skin, 0, far);
                Middle += way * free;
                move = (move - way * free).Without(touch.Normal);
                double into = Vec3d.Dot(Velocity, touch.Normal);
                if (into < 0) Velocity -= touch.Normal * (into * (1 + Bounce));
            }
        }
    }
}
