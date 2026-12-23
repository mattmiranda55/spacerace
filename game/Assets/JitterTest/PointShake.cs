using System;
using System.Collections.Generic;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.JitterTest
{
    /// <summary>
    /// Follows points on the drawn models through Unity's own 32-bit matrices to the screen, and compares them with
    /// where 64-bit math says they belong. Works while the camera moves. Only points inside the picture count.
    /// </summary>
    public sealed class PointShake
    {
        private readonly struct Point
        {
            public readonly Transform Part;
            public readonly Vector3 Local;
            public readonly Vec3d Body;
            /// <summary>Which rocket it's on, or -1 for the pad.</summary>
            public readonly int Rocket;

            public Point(Transform part, Vector3 local, Vec3d body, int rocket)
            {
                Part = part; Local = local; Body = body; Rocket = rocket;
            }
        }

        private readonly FlightView _view;
        private readonly List<Point> _points = new List<Point>();
        private readonly (double x, double y)?[] _last;

        /// <summary>The most any point's error changed from one frame to the next, in pixels.</summary>
        public double Shake { get; private set; }
        /// <summary>The farthest any point was from where it belongs, in pixels.</summary>
        public double Error { get; private set; }

        public PointShake(FlightView view)
        {
            _view = view;
            for (int rocket = 0; rocket < view.Rockets.Count; rocket++)
                foreach (FlyingModel.Box box in view.Rockets[rocket].Boxes)
                    for (int end = 0; end < 2; end++)
                        for (int side = 0; side < 4; side++)
                        {
                            double turn = side * Math.PI / 2;
                            var corner = new Vec3d(Math.Cos(turn) * box.Diameter / 2, end * box.Length, Math.Sin(turn) * box.Diameter / 2);
                            _points.Add(new Point(box.Transform, Quaternion.Inverse(box.Transform.localRotation) * ToUnity.Vector(corner), box.Bottom + corner, rocket));
                        }
            if (view.Pad.Root.gameObject.activeSelf)
                foreach (int x in new[] { -1, 1 })
                    foreach (int z in new[] { -1, 1 })
                    {
                        var corner = new Vec3d(x * PadModel.Width / 2, 0, z * PadModel.Width / 2);
                        _points.Add(new Point(view.Pad.Root, ToUnity.Vector(corner), corner, -1));
                    }
            _last = new (double, double)?[_points.Count];
        }

        public void Sample(int width, int height)
        {
            Camera lens = _view.Lens;
            Matrix4x4 look = lens.projectionMatrix * lens.worldToCameraMatrix;
            double focal = height / 2.0 / Math.Tan(lens.fieldOfView * Constants.Degree / 2);
            Placement pad = _view.Pad.At(_view.Now.Time);
            for (int i = 0; i < _points.Count; i++)
            {
                Point p = _points[i];
                if (!p.Part.gameObject.activeInHierarchy)
                {
                    _last[i] = null;
                    continue;
                }
                Vector3 world = p.Part.localToWorldMatrix.MultiplyPoint3x4(p.Local);
                Vector4 clip = look * new Vector4(world.x, world.y, world.z, 1);
                if (clip.w <= 0 || Math.Abs(clip.x) > clip.w || Math.Abs(clip.y) > clip.w)
                {
                    _last[i] = null;
                    continue;
                }
                double drawnX = clip.x / (double)clip.w * width / 2, drawnY = clip.y / (double)clip.w * height / 2;

                Vec3d real = (p.Rocket < 0 ? pad : _view.NowOf(p.Rocket)).PointAt(p.Body) - _view.Chase.Position;
                Vec3d seen = _view.Chase.Attitude.InverseRotate(real);
                double x = drawnX - seen.X / -seen.Z * focal, y = drawnY - seen.Y / -seen.Z * focal;

                Error = Math.Max(Error, Math.Sqrt(x * x + y * y));
                if (_last[i] is { } last)
                {
                    double dx = x - last.x, dy = y - last.y;
                    Shake = Math.Max(Shake, Math.Sqrt(dx * dx + dy * dy));
                }
                _last[i] = (x, y);
            }
        }
    }
}
