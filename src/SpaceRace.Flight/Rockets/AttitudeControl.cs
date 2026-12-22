using System;

namespace SpaceRace.Flight
{
    /// <summary>
    /// Turns the rocket toward where its pilot points it, using only what its parts can do: the engine's
    /// swing while it burns, and cold-gas thrusters.
    /// </summary>
    internal static class AttitudeControl
    {
        private const double MaxTurnRate = 10 * Constants.Degree;
        private const double AngleGain = 1.5;
        private const double RateGain = 3;

        /// <param name="airTorque">What the air is doing, so it can be cancelled.</param>
        /// <returns>The engine's sideways push (body axes, newtons) and the thrusters' turning force.</returns>
        public static (Vec3d swing, Vec3d thrusters) Solve(
            FlightState state, MassProperties mass, Vec3d airTorque, double engineArm, double maxSwing, double maxThrusters)
        {
            if (state.NoseTarget.LengthSquared == 0) return (Vec3d.Zero, Vec3d.Zero);

            Vec3d target = state.Attitude.InverseRotate(state.NoseTarget.Normalized);
            double angle = Vec3d.Angle(Vec3d.UnitY, target);
            Vec3d axis = Vec3d.Cross(Vec3d.UnitY, target).Normalized;
            if (axis.LengthSquared == 0 && angle > 1) axis = Vec3d.UnitX;

            // Turn no faster than the parts can stop again.
            double strength = (maxSwing * Math.Abs(engineArm) + maxThrusters) / mass.PitchInertia;
            double rate = Math.Min(MaxTurnRate, Math.Min(AngleGain * angle, Math.Sqrt(strength * angle)));
            Vec3d wanted = axis * rate - new Vec3d(state.TurnRate.X, 0, state.TurnRate.Z);
            Vec3d pitch = wanted * (RateGain * mass.PitchInertia) - new Vec3d(airTorque.X, 0, airTorque.Z);

            Vec3d swing = Vec3d.Zero;
            if (maxSwing > 0 && engineArm != 0)
            {
                // A push (x, z) at height `arm` turns by (arm z, -arm x).
                swing = new Vec3d(-pitch.Z / engineArm, 0, pitch.X / engineArm).ClampedTo(maxSwing);
                pitch -= new Vec3d(engineArm * swing.Z, 0, -engineArm * swing.X);
            }
            Vec3d help = pitch.ClampedTo(maxThrusters);
            double roll = Math.Clamp(-state.TurnRate.Y * RateGain * mass.RollInertia, -maxThrusters, maxThrusters);
            return (swing, new Vec3d(help.X, roll, help.Z));
        }
    }
}
