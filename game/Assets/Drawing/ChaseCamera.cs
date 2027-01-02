using System;
using SpaceRace.Flight;

namespace SpaceRace.Drawing
{
    /// <summary>Looks at a rocket from a distance. Its position is 64-bit, and it's the zero point for everything drawn.</summary>
    public sealed class ChaseCamera
    {
        /// <summary>Radians round the rocket, and up from level.</summary>
        public double Yaw, Pitch;
        public double Distance;
        /// <summary>Height on the rocket to look at.</summary>
        public double Focus;
        /// <summary>How much lower than that it looks, once there's only a hole left to see.</summary>
        public double Lowered;
        /// <summary>Bolted to the rocket and turning with it. Otherwise it stays upright over the ground.</summary>
        public bool Bolted;
        /// <summary>Someone's eyes inside the rocket: where they are on it, and how they're turned. They take the place of all of the above.</summary>
        public (Vec3d at, Quatd turn)? Eyes;
        /// <summary>Something else to look at than the rocket, and which way is up for that. It turns along with it. Null for the rocket.</summary>
        public Func<(Vec3d at, Quatd up)>? Other;
        /// <summary>A place on the ground at a time, for a camera that stands there and turns to look at the rocket.</summary>
        public Func<double, Vec3d>? Stand;

        public Vec3d Position { get; private set; }
        /// <summary>X is right, Y is up, and it looks along -Z.</summary>
        public Quatd Attitude { get; private set; }

        public void Follow(Placement rocket)
        {
            if (Eyes is var (at, turn))
            {
                Attitude = (rocket.Attitude * turn).Normalized;
                Position = rocket.PointAt(at);
                return;
            }
            Vec3d focus = rocket.PointAt(new Vec3d(0, Focus - Lowered, 0));
            Quatd frame = Bolted ? rocket.Attitude : CelestialBody.Upright(focus);
            if (Other != null) (focus, frame) = Other();
            else if (Stand != null)
            {
                Position = Stand(rocket.Time);
                Quatd level = CelestialBody.Upright(Position);
                Vec3d way = level.InverseRotate(focus - Position).Normalized;
                Attitude = (level * Quatd.FromAxisAngle(Vec3d.UnitY, Math.Atan2(-way.X, -way.Z)) * Quatd.FromAxisAngle(Vec3d.UnitX, Math.Asin(way.Y))).Normalized;
                return;
            }
            Attitude = (frame * Quatd.FromAxisAngle(Vec3d.UnitY, Yaw) * Quatd.FromAxisAngle(Vec3d.UnitX, -Pitch)).Normalized;
            Position = focus + Attitude.Rotate(new Vec3d(0, 0, Distance));
        }
    }
}
