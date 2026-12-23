using System;

namespace SpaceRace.Flight
{
    /// <summary>Turns the camera a little: a steady rumble, and kicks that die away. The camera never moves off its spot.</summary>
    public sealed class CameraShake
    {
        private const double KickLasts = 0.35, RumbleBuilds = 0.2;
        /// <summary>However much goes on at once, it never turns farther than this from side to side, in degrees.</summary>
        public const double Most = 1.5;

        private double _rumble, _kick, _time;

        /// <summary>Turn the camera's attitude by this.</summary>
        public Quatd Turn { get; private set; } = Quatd.Identity;

        /// <param name="degrees">How far it turns at first.</param>
        public void Kick(double degrees) => _kick = Math.Min(_kick + degrees, Most);

        public void Clear()
        {
            _rumble = _kick = 0;
            Turn = Quatd.Identity;
        }

        /// <param name="rumble">How far the camera should be turning by now, in degrees.</param>
        public void Advance(double rumble, double seconds)
        {
            _time += seconds;
            _kick *= Math.Exp(-seconds / KickLasts);
            _rumble += (rumble - _rumble) * (1 - Math.Exp(-seconds / RumbleBuilds));
            double degrees = Math.Min(_rumble + _kick, Most);
            // Waves that never line up, so it doesn't look like swinging.
            double pitch = Wave(8.3, 0) * 0.6 + Wave(13.7, 1) * 0.4, yaw = Wave(7.1, 2) * 0.6 + Wave(12.1, 3) * 0.4, roll = Wave(5.9, 4) * 0.5;
            Turn = Quatd.FromAxisAngle(Vec3d.UnitX, pitch * degrees * Constants.Degree)
                * Quatd.FromAxisAngle(Vec3d.UnitY, yaw * degrees * Constants.Degree)
                * Quatd.FromAxisAngle(Vec3d.UnitZ, roll * degrees * Constants.Degree);
        }

        private double Wave(double perSecond, double from) => Math.Sin(2 * Math.PI * perSecond * _time + from);
    }
}
