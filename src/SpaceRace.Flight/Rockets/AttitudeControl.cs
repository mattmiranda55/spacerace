using System;

namespace SpaceRace.Flight
{
    /// <summary>
    /// Turns the rocket toward where its pilot points it, using only what its parts can do: the engine's
    /// swing while it burns, grid fins in the air, and cold-gas thrusters.
    /// </summary>
    internal static class AttitudeControl
    {
        private const double MaxTurnRate = 10 * Constants.Degree;
        private const double AngleGain = 1.5;
        private const double RateGain = 3;

        /// <param name="airTorque">What the air is doing, so it can be cancelled.</param>
        /// <returns>Sideways pushes from the engine and the fins (body axes, newtons) and the thrusters' turning force.</returns>
        public static (Vec3d swing, Vec3d fins, Vec3d thrusters) Solve(
            FlightState state, MassProperties mass, Vec3d airTorque, double engineArm, double maxSwing,
            double finArm, double maxFins, (double pitch, double roll) maxThrusters)
        {
            if (state.NoseTarget.LengthSquared == 0) return (Vec3d.Zero, Vec3d.Zero, Vec3d.Zero);

            Vec3d target = state.Attitude.InverseRotate(state.NoseTarget.Normalized);
            double angle = Vec3d.Angle(Vec3d.UnitY, target);
            Vec3d axis = Vec3d.Cross(Vec3d.UnitY, target).Normalized;
            if (axis.LengthSquared == 0 && angle > 1) axis = Vec3d.UnitX;

            // Turn no faster than the parts can stop again.
            double strength = (maxSwing * Math.Abs(engineArm) + maxFins * Math.Abs(finArm) + maxThrusters.pitch) / mass.PitchInertia;
            double rate = Math.Min(MaxTurnRate, Math.Min(AngleGain * angle, Math.Sqrt(strength * angle)));
            Vec3d wanted = axis * rate - new Vec3d(state.TurnRate.X, 0, state.TurnRate.Z);
            Vec3d pitch = wanted * (RateGain * mass.PitchInertia) - new Vec3d(airTorque.X, 0, airTorque.Z);

            // The fins are free, then the engine, and the thrusters do what's left.
            Vec3d fins = Take(ref pitch, finArm, maxFins);
            Vec3d swing = Take(ref pitch, engineArm, maxSwing);
            Vec3d help = pitch.ClampedTo(maxThrusters.pitch);
            double roll = Math.Clamp(-state.TurnRate.Y * RateGain * mass.RollInertia, -maxThrusters.roll, maxThrusters.roll);
            return (swing, fins, new Vec3d(help.X, roll, help.Z));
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
