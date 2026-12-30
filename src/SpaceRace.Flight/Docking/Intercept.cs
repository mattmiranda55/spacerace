using System;

namespace SpaceRace.Flight
{
    /// <summary>Finds the speed that gets something from one point of space to another in a given time, with nothing but gravity on the way (Lambert's problem).</summary>
    public static class Intercept
    {
        private const double CloseEnough = 0.05, Nudge = 0.01, LongestStep = 150;

        /// <param name="guess">A speed to start from. The closer the better.</param>
        /// <returns>The speed to leave with and the one it gets there with, or null if none was found.</returns>
        public static (Vec3d leaves, Vec3d arrives)? Find(Vec3d from, Vec3d guess, Vec3d to, double seconds, double mu)
        {
            Vec3d v = guess;
            for (int i = 0; i < 20; i++)
            {
                var (there, arrives) = Kepler.Propagate(from, v, mu, seconds);
                Vec3d miss = to - there;
                if (miss.Length < CloseEnough) return (v, arrives);
                // How the end moves with each part of the speed at the start.
                Vec3d x = (Kepler.Propagate(from, v + Vec3d.UnitX * Nudge, mu, seconds).position - there) / Nudge;
                Vec3d y = (Kepler.Propagate(from, v + Vec3d.UnitY * Nudge, mu, seconds).position - there) / Nudge;
                Vec3d z = (Kepler.Propagate(from, v + Vec3d.UnitZ * Nudge, mu, seconds).position - there) / Nudge;
                double all = Vec3d.Dot(x, Vec3d.Cross(y, z));
                if (Math.Abs(all) < 1e-3) return null;
                v += (new Vec3d(Vec3d.Dot(miss, Vec3d.Cross(y, z)), Vec3d.Dot(miss, Vec3d.Cross(z, x)), Vec3d.Dot(miss, Vec3d.Cross(x, y))) / all).ClampedTo(LongestStep);
            }
            return null;
        }
    }
}
