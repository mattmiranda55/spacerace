using System;
using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>The engines under one part. Each is a model of its own, whose middle is the joint it swings on.</summary>
    public static class Engines
    {
        /// <summary>How far each is turned from facing away from the middle, so its pumps clear the ones next to it.</summary>
        private const float Turn = -110;

        /// <param name="copy">Makes a copy of a model from its name.</param>
        /// <param name="part">The part's model, with its bottom at 0.</param>
        public static void Hang(PartSpec spec, Func<string, Transform, Transform> copy, Transform part)
        {
            if (!(spec.Engine is EngineSpec engine) || engine.Joint == 0) return;
            foreach (var (x, z) in Bell.Places(engine))
            {
                Vector3 outward = x == 0 && z == 0 ? Vector3.right : ToUnity.Vector(new Vec3d(x, 0, z));
                copy(spec.Id + " bell", part).SetLocalPositionAndRotation(ToUnity.Vector(new Vec3d(x, engine.Joint, z)), Quaternion.LookRotation(outward, Vector3.up) * Quaternion.Euler(0, Turn, 0));
            }
        }
    }
}
