using System;
using System.Collections.Generic;
using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>The engines under one part. Each is a model of its own, whose middle is the joint it swings on. They all swing together.</summary>
    public sealed class Engines
    {
        /// <summary>How far each is turned from facing away from the middle, so its pumps clear the ones next to it.</summary>
        private const float Turn = -110;

        private readonly EngineSpec _spec;
        private readonly List<(Transform bell, Quaternion hangs)> _bells = new List<(Transform, Quaternion)>();
        private readonly EngineSwing _swing = new EngineSwing();

        /// <summary>How the bells and their exhaust are turned now.</summary>
        public Quaternion Turned { get; private set; } = Quaternion.identity;
        /// <summary>How fast they turn, in radians a second along the part's own axes. The gas that left a moment ago went the way they pointed then.</summary>
        public Vec3d Speed => _swing.Speed;

        private Engines(EngineSpec spec) { _spec = spec; }

        /// <summary>Null for a part without any, or with its engines built into its model.</summary>
        /// <param name="copy">Makes a copy of a model from its name.</param>
        /// <param name="part">The part's model, with its bottom at 0.</param>
        public static Engines? Hang(PartSpec spec, Func<string, Transform, Transform> copy, Transform part)
        {
            if (!(spec.Engine is EngineSpec engine) || engine.Joint == 0) return null;
            var engines = new Engines(engine);
            foreach (var (x, z) in Bell.Places(engine))
            {
                Vector3 outward = x == 0 && z == 0 ? Vector3.right : ToUnity.Vector(new Vec3d(x, 0, z));
                Transform bell = copy(spec.Id + " bell", part);
                Quaternion hangs = Quaternion.LookRotation(outward, Vector3.up) * Quaternion.Euler(0, Turn, 0);
                bell.SetLocalPositionAndRotation(ToUnity.Vector(new Vec3d(x, engine.Joint, z)), hangs);
                engines._bells.Add((bell, hangs));
            }
            return engines;
        }

        /// <summary>Hangs them straight down, at once.</summary>
        public void Center()
        {
            _swing.Center();
            Point();
        }

        /// <summary>Swings them on toward where the flight steers them, or through the check on the pad.</summary>
        /// <param name="sideways">The sideways share of their push, along the part's own axes.</param>
        /// <param name="toGo">Seconds left of a countdown it's waiting for, if there is one.</param>
        public void Swing(Vec3d sideways, double? toGo, double seconds)
        {
            _swing.Follow(toGo is double left ? SteeringCheck.At(left) * Math.Sin(_spec.Gimbal * Constants.Degree) : sideways, seconds);
            Point();
        }

        private void Point()
        {
            Turned = ToUnity.Rotation(Quatd.Between(Vec3d.UnitY, _swing.Push));
            foreach (var (bell, hangs) in _bells) bell.localRotation = Turned * hangs;
        }
    }
}
