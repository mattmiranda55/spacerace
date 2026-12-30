using System;

namespace SpaceRace.Flight
{
    /// <summary>
    /// Turns the rocket toward where its pilot points it, using only what its parts can do: the engine's
    /// swing while it burns, grid fins in the air, and cold-gas thrusters.
    /// </summary>
    internal static class AttitudeControl
    {
        private const double MaxTurnRate = 10 * Constants.Degree, FastTurnRate = 35 * Constants.Degree;
        private const double AngleGain = 1.5;
        private const double MaxRollRate = 6 * Constants.Degree, RollGain = 0.5;
        private const double RateGain = 3;
        /// <summary>Seconds the nose stays behind a direction that keeps moving.</summary>
        public const double Lag = 1 / AngleGain;

        /// <param name="others">Turning force from the air, and from engines that push off center, so it can be cancelled.</param>
        /// <param name="maxEngineRoll">What engines away from the center can do by swinging opposite ways.</param>
        /// <returns>Sideways pushes from the engines and the fins (body axes, newtons), the thrusters' turning force, and the engines' roll.</returns>
        public static (Vec3d swing, Vec3d fins, Vec3d thrusters, double engineRoll) Solve(
            FlightState state, MassProperties mass, Vec3d others, double engineArm, double maxSwing,
            double finArm, double maxFins, (double pitch, double roll) maxThrusters, double maxEngineRoll = 0, (double pitch, double roll) wings = default)
        {
            if (state.NoseTarget.LengthSquared == 0) return (Vec3d.Zero, Vec3d.Zero, Vec3d.Zero, 0);

            Vec3d wanted = Wanted(state, mass, (maxSwing * Math.Abs(engineArm) + maxFins * Math.Abs(finArm) + maxThrusters.pitch + wings.pitch, maxEngineRoll + maxThrusters.roll + wings.roll)) - others;
            var pitch = new Vec3d(wanted.X, 0, wanted.Z);

            // The fins are free, then the engine, and the thrusters do what's left.
            Vec3d fins = Take(ref pitch, finArm, maxFins);
            Vec3d swing = Take(ref pitch, engineArm, maxSwing);
            Vec3d help = pitch.ClampedTo(maxThrusters.pitch);
            double engineRoll = Math.Clamp(wanted.Y, -maxEngineRoll, maxEngineRoll);
            double roll = Math.Clamp(wanted.Y - engineRoll, -maxThrusters.roll, maxThrusters.roll);
            return (swing, fins, new Vec3d(help.X, roll, help.Z), engineRoll);
        }

        /// <summary>The turning force it should feel in all, to turn toward where it's wanted and stop there.</summary>
        /// <param name="most">The most it can steer with, so it turns no faster than it can stop again.</param>
        public static Vec3d Wanted(FlightState state, MassProperties mass, (double pitch, double roll) most)
        {
            Vec3d target = state.Attitude.InverseRotate(state.NoseTarget.Normalized);
            double angle = Vec3d.Angle(Vec3d.UnitY, target);
            Vec3d axis = Vec3d.Cross(Vec3d.UnitY, target).Normalized;
            if (axis.LengthSquared == 0 && angle > 1) axis = Vec3d.UnitX;
            double rate = Math.Min(state.TurnsFast ? FastTurnRate : MaxTurnRate, Math.Min(AngleGain * angle, Math.Sqrt(most.pitch / Math.Max(mass.Inertia.XX, mass.Inertia.ZZ) * angle)));
            return mass.Inertia.Times(axis * rate + Vec3d.UnitY * RollRate(state, most.roll / mass.Inertia.YY) - state.TurnRate) * RateGain;
        }

        /// <summary>How fast to roll so the rocket's own x lines up with where it's wanted, whichever end is nearer.</summary>
        private static double RollRate(FlightState state, double strength)
        {
            Vec3d side = state.Attitude.InverseRotate(state.SideTarget.Normalized).Without(Vec3d.UnitY);
            // Nearly along the rocket, it says nothing about which way to roll.
            if (side.Length < 0.3) return 0;
            if (side.X < 0 && !state.BellyFirst && !state.SideCounts) side = -side;
            double angle = Math.Atan2(-side.Z, side.X), size = Math.Abs(angle);
            // Falling belly first, a roll is how it steers, so it can't be slow.
            var (gain, most) = state.BellyFirst ? (AngleGain, MaxTurnRate) : (RollGain, MaxRollRate);
            return Math.Sign(angle) * Math.Min(most, Math.Min(gain * size, Math.Sqrt(strength * size)));
        }

        /// <summary>The sideways push at an arm that does as much of a turning force as it can, which is taken off what's left.</summary>
        private static Vec3d Take(ref Vec3d pitch, double arm, double most)
        {
            if (most <= 0 || arm == 0) return Vec3d.Zero;
            // A push (x, z) at height `arm` turns by (arm z, -arm x).
            Vec3d push = new Vec3d(-pitch.Z / arm, 0, pitch.X / arm).ClampedTo(most);
            pitch -= new Vec3d(arm * push.Z, 0, -arm * push.X);
            return push;
        }
    }
}
