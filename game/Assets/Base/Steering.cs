using SpaceRace.Flying;
using UnityEngine;

namespace SpaceRace.Base
{
    /// <summary>Flies someone on their jets for a measuring run, the way a careful player would.</summary>
    internal static class Steering
    {
        /// <summary>How fast they turn their head, in radians a second, and how well they have to face the way before they push, in degrees.</summary>
        private const float Turns = 1.4f, Faces = 12;

        /// <summary>Turns them toward a place, and says whether to push that way now.</summary>
        /// <param name="brakes">What the jets can do, in m/s².</param>
        /// <param name="fastest">In m/s.</param>
        public static bool Toward(Afloat me, Vector3 place, float brakes, float fastest)
        {
            Vector3 there = place - me.At, way = Quaternion.Inverse(me.Stands) * there;
            // The shortest way round with a steady head.
            float turn = Mathf.Atan2(way.x, way.z), up = Mathf.Asin(way.normalized.y), fast = Turns * Time.deltaTime;
            me.Turn += Mathf.Clamp(Mathf.DeltaAngle(me.Turn * Mathf.Rad2Deg, turn * Mathf.Rad2Deg) * Mathf.Deg2Rad, -fast, fast);
            me.Up = Mathf.MoveTowards(me.Up, up, fast);
            float speed = Vector3.Dot(me.Velocity, there.normalized), most = Mathf.Min(fastest, Mathf.Sqrt(2 * 0.8f * brakes * way.magnitude));
            return Vector3.Angle(me.Looks * Vector3.forward, there) < Faces && speed < most;
        }
    }
}
