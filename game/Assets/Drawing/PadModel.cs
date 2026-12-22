using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>A grey launch pad, level with the ground, and grey buildings round it to show how big things are. It moves through space with the turning planet.</summary>
    public sealed class PadModel
    {
        public const double Width = 14;
        /// <summary>Buildings go this far into the ground, which curves away from the pad.</summary>
        private const double Sunk = 1;

        public readonly Transform Root;
        private readonly CelestialBody _body;
        private readonly GroundSite _site;

        public PadModel(CelestialBody body, GroundSite site, Paints paints)
        {
            _body = body;
            _site = site;
            Root = new GameObject("Pad").transform;
            Shapes.Add(PrimitiveType.Cube, "Slab", Root, new Vector3(0, -1.5f, 0), new Vector3((float)Width, 3, (float)Width), paints.Concrete);

            Building("Hangar", -90, 70, 30, 40, 15);
            Building("Tower", 45, 45, 6, 6, 60);
            Building("Control room", 10, -110, 20, 10, 4);
            Building("Assembly hall", 150, 120, 40, 60, 50);
            for (int i = 0; i < 3; i++) Building("Container", 30 + i * 4, -30, 2.4, 6, 2.6);
            for (int i = 1; i <= 10; i++) Building("Light pole", 20, i * 50, 0.4, 0.4, 10);
            Building("Person", 12, 9, 0.5, 0.3, 1.8);

            void Building(string name, double east, double north, double width, double depth, double height) =>
                Shapes.Add(PrimitiveType.Cube, name, Root, ToUnity.Vector(new Vec3d(east, (height - Sunk) / 2, -north)),
                    new Vector3((float)width, (float)(height + Sunk), (float)depth), paints.Light);
        }

        public Placement At(double time)
        {
            Vec3d place = _body.PointAbove(_site, 0, time);
            return new Placement(time, place, CelestialBody.Upright(place));
        }
    }
}
