using System;
using System.Collections.Generic;
using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>A rocket in grey boxes at real size. Every part is placed relative to the rocket.</summary>
    public sealed class RocketModel
    {
        /// <summary>One drawn part: a cylinder standing on a point of the rocket, sizes in meters.</summary>
        public readonly struct Box
        {
            public readonly Transform Transform;
            public readonly Vec3d Bottom;
            public readonly double Diameter, Length;

            public Box(Transform transform, Vec3d bottom, double diameter, double length)
            {
                Transform = transform; Bottom = bottom; Diameter = diameter; Length = length;
            }
        }

        // Each end is cut back 1 cm, so two parts that touch never share a plane.
        private const double Trim = 0.01;
        // The fairing's shell is as wide as the satellite inside it, so it's drawn 2 cm bigger all round.
        private const double ShellRoom = 0.02;

        public readonly Transform Root;
        public readonly List<Box> Boxes = new List<Box>();
        public readonly double Height;

        public RocketModel(Rocket rocket, Material light, Material dark)
        {
            Root = new GameObject(rocket.Id).transform;
            foreach (Rocket.PlacedPart part in rocket.Parts)
            {
                Material grey = Boxes.Count % 2 == 0 ? light : dark;
                for (int i = 0; i < part.Count; i++)
                {
                    double angle = 2 * Math.PI * i / part.Count;
                    var at = new Vec3d(Math.Cos(angle) * part.Offset, part.Bottom, Math.Sin(angle) * part.Offset);
                    Add(part.Spec.Id, at, part.Spec.Diameter, part.Spec.Length, grey);
                }
                Height = Math.Max(Height, part.Top);
                if (part.Spec.Shell == null) continue;
                Add(part.Spec.Id + " shell", new Vec3d(0, part.Top, 0), part.Spec.Diameter + 2 * ShellRoom, part.Spec.Shell.Length, light);
                Height = Math.Max(Height, part.Top + part.Spec.Shell.Length);
            }
        }

        private void Add(string name, Vec3d bottom, double diameter, double length, Material material)
        {
            bottom += new Vec3d(0, Trim, 0);
            length -= 2 * Trim;
            Vector3 middle = ToUnity.Vector(bottom + new Vec3d(0, length / 2, 0));
            Transform box = Shapes.Add(PrimitiveType.Cylinder, name, Root, middle,
                new Vector3((float)diameter, (float)length, (float)diameter), material);
            Boxes.Add(new Box(box, bottom, diameter, length));
        }
    }
}
