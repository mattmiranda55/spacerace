using System;
using System.Collections.Generic;
using SpaceRace.Flight;
using UnityEngine.InputSystem;

namespace SpaceRace.Flying
{
    /// <summary>Picks which keys a player bringing the booster home would hold, going by the readouts.</summary>
    public sealed class BoosterPlayer
    {
        private readonly GroundSite _pad;
        private bool _burning;

        public BoosterPlayer(GroundSite? pad = null) { _pad = pad ?? GroundSite.LandingPad; }

        public Key[] Keys(Flight.Flight f, BoosterHandPilot pilot, double yaw)
        {
            Vec3d position = f.State.Position, up = CelestialBody.Up(position), want = pilot.Miss(f);
            double close = 40;
            if (!pilot.ComingDown) _burning = want.Length > 2_000;
            else
            {
                if (!f.State.EngineOn) _burning = f.Altitude < 10_000 && f.HeightLeft < pilot.BurnHeight(f) * 1.1;
                if (_burning)
                {
                    want = ToPad(f, _pad) - f.SurfaceVelocity.Without(up) * 2;
                    close = 4;
                }
            }
            var keys = new List<Key> { _burning ? Key.Space : Key.T };
            if (pilot.ComingDown && f.Altitude < 25_000)
            {
                Quatd view = CelestialBody.Upright(position) * Quatd.FromAxisAngle(Vec3d.UnitY, yaw);
                Vec3d seen = view.InverseRotate(want);
                if (Math.Abs(seen.X) > close) keys.Add(seen.X > 0 ? Key.D : Key.A);
                if (Math.Abs(seen.Z) > close) keys.Add(seen.Z > 0 ? Key.S : Key.W);
            }
            return keys.ToArray();
        }

        public static Vec3d ToPad(Flight.Flight f, GroundSite? pad = null) => (f.Body.PointAbove(pad ?? GroundSite.LandingPad, 0, f.State.Time) - f.State.Position)
            .Without(CelestialBody.Up(f.State.Position));
    }
}
