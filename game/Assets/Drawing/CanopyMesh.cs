using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceRace.Drawing
{
    /// <summary>
    /// The cloth and lines of a parachute, as art/parachutes/canopy.py has them. It stands on the point where its lines meet, with up along Y.
    /// Every point is there twice: with the canopy open, and with its mouth held shut. The cloth shader goes between the two.
    /// </summary>
    internal sealed class CanopyMesh
    {
        /// <summary>From the top to the edge, as how far out and up, in shares of half its width.</summary>
        private static readonly Vector2[] Round = { new Vector2(0.045f, 0.985f), new Vector2(0.2f, 0.965f), new Vector2(0.42f, 0.885f), new Vector2(0.65f, 0.745f), new Vector2(0.85f, 0.55f), new Vector2(0.97f, 0.335f), new Vector2(1, 0.17f), new Vector2(0.975f, 0.06f), new Vector2(0.93f, 0) },
            Bulb = { new Vector2(0.045f, 1.5f), new Vector2(0.14f, 1.47f), new Vector2(0.26f, 1.37f), new Vector2(0.36f, 1.2f), new Vector2(0.4f, 1), new Vector2(0.385f, 0.76f), new Vector2(0.33f, 0.48f), new Vector2(0.265f, 0.22f), new Vector2(0.215f, 0) },
            Cone = { new Vector2(0.06f, 0.66f), new Vector2(0.24f, 0.615f), new Vector2(0.48f, 0.49f), new Vector2(0.7f, 0.345f), new Vector2(0.88f, 0.195f), new Vector2(0.98f, 0.07f), new Vector2(1, 0) },
            Tube = { new Vector2(0.05f, 1.02f), new Vector2(0.1f, 0.99f), new Vector2(0.14f, 0.86f), new Vector2(0.16f, 0.66f), new Vector2(0.15f, 0.42f), new Vector2(0.13f, 0.2f), new Vector2(0.11f, 0) };
        /// <summary>Points across a gore and down a ring, and pieces of a line.</summary>
        private const int Across = 4, Down = 3, Pieces = 8;

        private readonly int _gores;
        /// <summary>One letter for each ring from the top, O for orange and W for white.</summary>
        private readonly string _rings;
        private readonly float _radius, _lines, _gap, _puff, _sail, _hem;
        private readonly List<Vector3> _open = new List<Vector3>(), _openOut = new List<Vector3>();
        private readonly List<Vector4> _shut = new List<Vector4>(), _shutOut = new List<Vector4>(), _place = new List<Vector4>();
        private readonly List<int> _order = new List<int>();

        private CanopyMesh(double diameter, double lines, int gores, string rings, float gap, float puff, float sail, float hem)
        {
            _radius = (float)diameter / 2; _lines = (float)lines; _gores = gores; _rings = rings; _gap = gap; _puff = puff; _sail = sail; _hem = hem;
        }

        public const int MainGores = 36, DrogueGores = 20;

        public static Mesh Main(double diameter, double lines) => new CanopyMesh(diameter, lines, MainGores, "OOWWOOWWOO", 0, 0.24f, 0.055f, 0.05f).Made(Even(Round), Even(Bulb));
        public static Mesh Drogue(double diameter, double lines) => new CanopyMesh(diameter, lines, DrogueGores, "OOOWWWOOO", 0.13f, 0.2f, 0, 0.02f).Made(Even(Cone), Even(Tube));

        /// <summary>Points along an outline, the same distance apart.</summary>
        private static Vector2[] Even(Vector2[] shape)
        {
            const int parts = 24, count = 256;
            var fine = new List<Vector2>();
            for (int i = 0; i + 1 < shape.Length; i++)
            {
                Vector2 b = shape[i], d = shape[i + 1], a = i == 0 ? b * 2 - d : shape[i - 1], e = i + 2 == shape.Length ? d * 2 - b : shape[i + 2];
                for (int k = 0; k < parts; k++)
                {
                    float t = k / (float)parts;
                    fine.Add((b * 2 + (d - a) * t + (a * 2 - b * 5 + d * 4 - e) * (t * t) + (b * 3 - a - d * 3 + e) * (t * t * t)) * 0.5f);
                }
            }
            fine.Add(shape[^1]);
            float all = 0, run = 0;
            for (int i = 1; i < fine.Count; i++) all += (fine[i] - fine[i - 1]).magnitude;
            var even = new Vector2[count + 1];
            for (int i = 0, at = 1; i <= count; i++)
            {
                float goal = all * i / count, step;
                while ((step = (fine[at] - fine[at - 1]).magnitude) + run < goal && at + 1 < fine.Count) { run += step; at++; }
                even[i] = Vector2.Lerp(fine[at - 1], fine[at], (goal - run) / step);
            }
            return even;
        }

        private static Vector2 At(Vector2[] shape, float t)
        {
            float place = Mathf.Clamp01(t) * (shape.Length - 1);
            int i = Mathf.Min((int)place, shape.Length - 2);
            return Vector2.Lerp(shape[i], shape[i + 1], place - i);
        }

        /// <param name="t">From the top to the edge.</param>
        /// <param name="gore">Which one, and how far across it.</param>
        /// <param name="sail">How far the lower end of a ring stands off, in meters.</param>
        private Vector3 Point(Vector2[] shape, float t, int gore, float across, float sail)
        {
            Vector2 p = At(shape, t), along = At(shape, t + 0.01f) - At(shape, t - 0.01f), face = new Vector2(-along.y, along.x).normalized;
            if (face.x + face.y < 0) face = -face;
            float bulge = Mathf.Sin(Mathf.PI * across), turn = 2 * Mathf.PI * (gore + across) / _gores;
            float push = Mathf.Pow(Mathf.Max(bulge, 0), 0.8f) * 2 * Mathf.PI * p.x * _radius / _gores * _puff + sail * bulge;
            // Between its lines the edge is drawn up a little.
            float low = Mathf.Max(0, (t - 0.9f) / 0.1f), up = p.y * _radius + face.y * push + bulge * _hem * _radius * 0.5f * low * low, r = p.x * _radius + face.x * push;
            return new Vector3(Mathf.Cos(turn) * r, _lines + up, Mathf.Sin(turn) * r);
        }

        private (Vector3 at, Vector3 outward) Side(Vector2[] shape, int ring, int row, int gore, int column, float full)
        {
            float top = ring / (float)_rings.Length, bottom = (ring + 1 - _gap) / _rings.Length;
            const float small = 0.02f;
            Vector3 On(float down, float across)
            {
                float t = Mathf.Lerp(top, bottom, down);
                return Point(shape, t, gore, across, _sail * _radius / _rings.Length * 1.65f * down * down * (ring > 3 ? 2.6f : 1.2f) * full);
            }
            float v = row / (float)Down, u = column / (float)Across;
            // Never past the seams, so those stay sharp.
            Vector3 downward = On(Mathf.Min(v + small, 1), u) - On(Mathf.Max(v - small, 0), u), around = On(v, Mathf.Min(u + small, 1)) - On(v, Mathf.Max(u - small, 0));
            Vector3 at = On(v, u), outward = Vector3.Cross(downward, around).normalized;
            return (at, Vector3.Dot(outward, new Vector3(at.x, Mathf.Max(at.y - _lines, 0) + 0.01f, at.z)) < 0 ? -outward : outward);
        }

        private Mesh Made(Vector2[] open, Vector2[] shut)
        {
            for (int ring = 0; ring < _rings.Length; ring++)
                for (int gore = 0; gore < _gores; gore++)
                {
                    int first = _open.Count;
                    for (int row = 0; row <= Down; row++)
                        for (int column = 0; column <= Across; column++)
                        {
                            var (at, outward) = Side(open, ring, row, gore, column, 1);
                            var (held, heldOut) = Side(shut, ring, row, gore, column, 0.22f);
                            Add(at, outward, held, heldOut, _rings[ring] == 'O' ? 0 : 1, (ring + (1 - _gap) * row / Down) / _rings.Length,
                                new Vector4(gore + column / (float)Across, 0, 0, new Vector2(at.x, at.z).magnitude));
                        }
                    for (int row = 0; row < Down; row++)
                        for (int column = 0; column < Across; column++)
                        {
                            int a = first + row * (Across + 1) + column, b = a + Across + 1;
                            _order.AddRange(new[] { a, b, b + 1, a, b + 1, a + 1 });
                        }
                }
            for (int gore = 0; gore < _gores; gore++)
            {
                Vector3 at = Point(open, 1, gore, 0, 0), held = Point(shut, 1, gore, 0, 0), outward = new Vector3(at.x, 0, at.z).normalized;
                int first = _open.Count;
                for (int i = 0; i <= Pieces; i++)
                    for (int side = -1; side <= 1; side += 2) Add(at, outward, held, outward, 3, 1, new Vector4(gore, i / (float)Pieces, side, 0));
                for (int i = 0; i < Pieces; i++)
                {
                    int a = first + 2 * i;
                    _order.AddRange(new[] { a, a + 1, a + 3, a, a + 3, a + 2 });
                }
            }
            return Finish("Canopy");
        }

        private void Add(Vector3 open, Vector3 openOut, Vector3 shut, Vector3 shutOut, float what, float t, Vector4 place)
        {
            _open.Add(open); _openOut.Add(openOut);
            _shut.Add(new Vector4(shut.x, shut.y, shut.z, what)); _shutOut.Add(new Vector4(shutOut.x, shutOut.y, shutOut.z, t));
            _place.Add(place);
        }

        /// <summary>A flat strap 1 m long and 1 m wide and thick, from 0 up along Y.</summary>
        public static Mesh Strap()
        {
            var strap = new CanopyMesh(1, 1, 1, "O", 0, 0, 0, 0);
            foreach (Vector3 out1 in new[] { Vector3.right, Vector3.forward, Vector3.left, Vector3.back })
            {
                Vector3 aside = Vector3.Cross(Vector3.up, out1);
                int first = strap._open.Count;
                for (int up = 0; up <= 1; up++)
                    for (int side = -1; side <= 1; side += 2) strap.Add(out1 * 0.5f + aside * (side * 0.5f) + Vector3.up * up, out1, Vector3.zero, out1, 4, 0, Vector4.zero);
                strap._order.AddRange(new[] { first, first + 1, first + 3, first, first + 3, first + 2 });
            }
            return strap.Finish("Strap");
        }

        private Mesh Finish(string name)
        {
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(_open);
            mesh.SetNormals(_openOut);
            mesh.SetUVs(0, _shut);
            mesh.SetUVs(1, _shutOut);
            mesh.SetUVs(2, _place);
            mesh.SetTriangles(_order, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * (name == "Strap" ? 2 : 150));
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
