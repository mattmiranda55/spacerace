using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>A grey launch pad and the ground round it. It moves through space with the turning planet.</summary>
    public sealed class PadModel
    {
        public const double Width = 14;

        public readonly Transform Root;
        private readonly CelestialBody _body;
        private readonly GroundSite _site;

        public PadModel(CelestialBody body, GroundSite site, Material pad, Material ground)
        {
            _body = body;
            _site = site;
            Root = new GameObject("Pad").transform;
            // The pad's top is ground level. It stands in ground that starts 1 m lower.
            Shapes.Add(PrimitiveType.Cube, "Slab", Root, new Vector3(0, -1.5f, 0), new Vector3((float)Width, 3, (float)Width), pad);
            Shapes.Add(PrimitiveType.Cube, "Ground", Root, new Vector3(0, -6, 0), new Vector3(2000, 10, 2000), ground);
        }

        public Placement At(double time)
        {
            Vec3d place = _body.PointAbove(_site, 0, time);
            return new Placement(time, place, CelestialBody.Upright(place));
        }
    }
}
