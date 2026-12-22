using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>A grey launch pad, level with the ground. It moves through space with the turning planet.</summary>
    public sealed class PadModel
    {
        public const double Width = 14;

        public readonly Transform Root;
        private readonly CelestialBody _body;
        private readonly GroundSite _site;

        public PadModel(CelestialBody body, GroundSite site, Paints paints)
        {
            _body = body;
            _site = site;
            Root = new GameObject("Pad").transform;
            Shapes.Add(PrimitiveType.Cube, "Slab", Root, new Vector3(0, -1.5f, 0), new Vector3((float)Width, 3, (float)Width), paints.Concrete);
        }

        public Placement At(double time)
        {
            Vec3d place = _body.PointAbove(_site, 0, time);
            return new Placement(time, place, CelestialBody.Upright(place));
        }
    }
}
