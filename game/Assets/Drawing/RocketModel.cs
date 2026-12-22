using System;
using System.Collections.Generic;
using System.Linq;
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
        private const double FootWidth = 0.7, FootHeight = 0.15;

        public readonly Transform Root;
        public readonly List<Box> Boxes = new List<Box>();
        public readonly double Height;
        private readonly Rocket _rocket;
        private readonly Transform _flame;

        public RocketModel(Rocket rocket, Paints paints)
        {
            _rocket = rocket;
            Root = new GameObject(rocket.Id).transform;
            foreach (Rocket.PlacedPart part in rocket.Parts)
            {
                Material grey = Boxes.Count % 2 == 0 ? paints.Light : paints.Dark;
                for (int i = 0; i < part.Count; i++)
                {
                    double angle = 2 * Math.PI * i / part.Count;
                    var at = new Vec3d(Math.Cos(angle) * part.Offset, part.Bottom, Math.Sin(angle) * part.Offset);
                    if (part.Spec.Leg == null)
                    {
                        Add(part.Spec.Id, at, part.Spec.Diameter, part.Spec.Length, grey);
                        continue;
                    }
                    // A leg's length stops at the bottom of its part. The foot stands lower, by its reach.
                    Vec3d foot = at - new Vec3d(0, part.Spec.Leg.Reach, 0);
                    Add(part.Spec.Id + " foot", foot, FootWidth, FootHeight, grey);
                    Add(part.Spec.Id, foot + new Vec3d(0, FootHeight, 0), part.Spec.Diameter, part.Spec.Length + part.Spec.Leg.Reach - FootHeight, grey);
                }
                Height = Math.Max(Height, part.Top);
                if (part.Spec.Shell == null) continue;
                Add(part.Spec.Id + " shell", new Vec3d(0, part.Top, 0), part.Spec.Diameter + 2 * ShellRoom, part.Spec.Shell.Length, paints.Light);
                Height = Math.Max(Height, part.Top + part.Spec.Shell.Length);
            }
            _flame = Shapes.AddFlame(Root, paints.Flame);
        }

        /// <summary>Draws the running engine's flame, longer with more throttle.</summary>
        public void ShowFlame(FlightState state)
        {
            _flame.gameObject.SetActive(state.EngineOn);
            if (!state.EngineOn) return;
            Rocket.PlacedPart engine = _rocket.Parts.Single(p => p.Stage == state.Stage && p.Spec.Engine != null);
            double throttle = Math.Clamp(state.Throttle, engine.Spec.Engine!.MinThrottle, 1);
            float width = (float)engine.Spec.Diameter * 0.75f;
            _flame.localPosition = new Vector3(0, (float)engine.Bottom, 0);
            _flame.localScale = new Vector3(width, (float)(engine.Spec.Diameter * 4 * throttle), width);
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
