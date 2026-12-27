using System;
using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>What every view of a rocket shares: the launch site, the planet, the light and the camera.</summary>
    public sealed class Scenery
    {
        /// <summary>Hills this far past the horizon still show over it, in meters.</summary>
        private const double PastHorizon = 20_000;
        /// <summary>The camera sees this many times as far as the horizon, because the sky covers whatever is close to the farthest it sees.</summary>
        private const double RoomToSpare = 2;
        /// <summary>
        /// It sees at most this many times farther than its nearest point. Past about 3 million, Unity's shadows spread out and then disappear.
        /// </summary>
        private const double SeesTimes = 5e5;

        public readonly PadModel Pad;
        public readonly HeavyPadModel HeavyPad;
        /// <summary>Parked near the pad, until someone takes it.</summary>
        public readonly TruckModel Truck;
        public readonly GroundModel Ground;
        public readonly Daylight Daylight;
        public readonly Camera Lens;
        private readonly double _nearest;

        public Scenery(Camera lens, Light sun, Paints paints)
        {
            Lens = lens;
            _nearest = lens.nearClipPlane;
            Pad = new PadModel(CelestialBody.Earth, GroundSite.Homebase, paints);
            HeavyPad = new HeavyPadModel(CelestialBody.Earth, paints);
            Truck = new TruckModel(paints);
            Truck.Root.SetParent(Pad.Root, false);
            Truck.Root.SetLocalPositionAndRotation(TruckModel.Parked, Quaternion.Euler(0, TruckModel.ParkedTurn, 0));
            Ground = new GroundModel(CelestialBody.Earth, GroundSite.Homebase, paints);
            Daylight = new Daylight(CelestialBody.Earth, lens, sun, paints);
        }

        /// <summary>Lights the place where the camera is, and lets it see past the horizon, but no farther than it has to.</summary>
        public void Follow(Vec3d camera)
        {
            Daylight.Follow(camera);
            double height = Math.Max(CelestialBody.Earth.Altitude(camera), 0);
            double farthest = Math.Sqrt(height * (2 * CelestialBody.Earth.Radius + height)) * RoomToSpare + PastHorizon;
            Lens.farClipPlane = (float)farthest;
            Lens.nearClipPlane = (float)Math.Max(_nearest, farthest / SeesTimes);
        }
    }
}
