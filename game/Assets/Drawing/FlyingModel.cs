using System.Collections.Generic;
using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>Something that flies, drawn at real size. Every part is placed relative to <see cref="Root"/>.</summary>
    public abstract class FlyingModel
    {
        /// <summary>The space one drawn part stands in: a cylinder on a point of the rocket, sizes in meters.</summary>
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

        public readonly Transform Root;
        /// <summary>The parts that stay put on the rocket. Folding legs and grid fins move, so they aren't here.</summary>
        public readonly List<Box> Boxes = new List<Box>();
        public double Height { get; protected set; }
        /// <summary>How wide it is where the pad holds it.</summary>
        public double Width { get; protected set; }

        /// <summary>Seconds left of the countdown it's waiting for, or null when there's none.</summary>
        public double? ToGo;

        protected FlyingModel(string name) { Root = new GameObject(name).transform; }

        /// <summary>Halfway up what's left of the rocket.</summary>
        public abstract double Middle(Flight.Flight flight);

        /// <summary>How wide what's left of it is, without fins and legs.</summary>
        public abstract double Widest(Flight.Flight flight);

        /// <summary>Puts moving parts where they'd be by now, without swinging there.</summary>
        public abstract void Settle(Flight.Flight flight);

        /// <summary>Draws legs, grid fins and flames as they are at a moment, some seconds after the last one drawn.</summary>
        /// <param name="burning">False to leave the flames out.</param>
        public abstract void Show(Flight.Flight flight, Placement now, double seconds, bool burning);
    }
}
