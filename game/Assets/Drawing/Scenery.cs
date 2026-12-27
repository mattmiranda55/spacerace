using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>What every view of a rocket shares: the launch site, the planet, the light and the camera.</summary>
    public sealed class Scenery
    {
        public readonly PadModel Pad;
        public readonly HeavyPadModel HeavyPad;
        public readonly GroundModel Ground;
        public readonly Daylight Daylight;
        public readonly Camera Lens;

        public Scenery(Camera lens, Light sun, Paints paints)
        {
            Lens = lens;
            Pad = new PadModel(CelestialBody.Earth, GroundSite.Homebase, paints);
            HeavyPad = new HeavyPadModel(CelestialBody.Earth, paints);
            Ground = new GroundModel(CelestialBody.Earth, GroundSite.Homebase, paints);
            Daylight = new Daylight(CelestialBody.Earth, lens, sun, paints);
        }
    }
}
