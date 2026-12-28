using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>
    /// The one place the simulation's right-handed world becomes Unity's left-handed one, by flipping Z.
    /// A rocket's nose stays +Y. A direction that points along -Z in the simulation, such as a camera's view, is +Z here.
    /// </summary>
    public static class ToUnity
    {
        public static Vector3 Position(Vec3d point, Vec3d camera)
        {
            var (x, y, z) = CameraRelative.From(point, camera);
            return new Vector3(x, y, -z);
        }

        public static Vector3 Vector(Vec3d v) => new Vector3((float)v.X, (float)v.Y, (float)-v.Z);

        public static Vec3d Back(Vector3 v) => new Vec3d(v.x, v.y, -v.z);

        public static Quatd Back(Quaternion q) => new Quatd(q.w, -q.x, -q.y, q.z);

        public static Quaternion Rotation(Quatd q) => new Quaternion((float)-q.X, (float)-q.Y, (float)q.Z, (float)q.W);
    }
}
