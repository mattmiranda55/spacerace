using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>Makes a tuft of grass that's 1 m tall, more or less. The grass shader widens each blade around its middle.</summary>
    internal sealed class GrassBlades
    {
        private readonly System.Random _random;
        private readonly List<Vector3> _middles = new List<Vector3>(), _sides = new List<Vector3>();
        /// <summary>How far along the blade, a number of its own, and 1 for a stalk or 2 for seeds.</summary>
        private readonly List<Vector4> _kinds = new List<Vector4>();
        private readonly List<int> _order = new List<int>();

        private GrassBlades(int seed) => _random = new System.Random(seed);

        private float Some(double least, double most) => (float)(least + (most - least) * _random.NextDouble());

        /// <summary>Sea oats: long blades that arch over, and a few stalks with seeds.</summary>
        /// <param name="parts">How many pieces each blade is made of.</param>
        public static Mesh SeaOats(int blades, int parts, float wide, int stalks, int seeds)
        {
            var tuft = new GrassBlades(7);
            for (int i = 0; i < blades; i++)
                tuft.Blade(tuft.Some(0.01, 0.13), tuft.Some(0.45, 1.05), tuft.Some(0.04, 0.5), tuft.Some(0.35, 1.7), wide * tuft.Some(0.7, 1.2), parts);
            for (int i = 0; i < stalks; i++) tuft.Stalk((i + 0.5f) / stalks, seeds, wide);
            return tuft.Made("Sea oats");
        }

        /// <summary>Short dry grass that lies about.</summary>
        public static Mesh Short(int blades, int parts, float wide)
        {
            var tuft = new GrassBlades(11);
            for (int i = 0; i < blades; i++)
                tuft.Blade(tuft.Some(0.02, 0.3), tuft.Some(0.18, 0.46), tuft.Some(0.15, 0.95), tuft.Some(0.2, 1.3), wide * tuft.Some(0.6, 1.1), parts);
            return tuft.Made("Short grass");
        }

        /// <param name="lean">From straight up, in radians, and how much farther the tip leans.</param>
        private void Blade(float outward, float length, float lean, float bend, float wide, int parts)
        {
            float turn = Some(0, 2 * Math.PI), own = Some(0, 1);
            var away = new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn));
            float twist = turn + Some(-0.9, 0.9) + Mathf.PI / 2;
            var side = new Vector3(Mathf.Cos(twist), 0, Mathf.Sin(twist));
            Vector3 at = away * outward - Vector3.up * 0.04f;
            int first = _middles.Count;
            for (int i = 0; i <= parts; i++)
            {
                float along = i / (float)parts;
                float half = wide / 2 * (1 - along * along);
                if (i == parts) Point(at, Vector3.zero, along, own, 0);
                else
                {
                    Point(at, -side * half, along, own, 0);
                    Point(at, side * half, along, own, 0);
                    int from = first + i * 2;
                    if (i == parts - 1) _order.AddRange(new[] { from, from + 1, from + 2 });
                    else _order.AddRange(new[] { from, from + 1, from + 2, from + 1, from + 3, from + 2 });
                }
                float now = lean + bend * (along + 0.5f / parts);
                at += (away * Mathf.Sin(now) + Vector3.up * Mathf.Cos(now)) * (length / parts);
            }
        }

        /// <param name="own">A tuft shows the stalks with a number under its own.</param>
        private void Stalk(float own, int seeds, float wide)
        {
            const int parts = 5;
            float turn = Some(-0.5, 0.5), length = Some(1.25, 1.7), lean = Some(0.03, 0.2);
            var away = new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn));
            var side = new Vector3(-away.z, 0, away.x);
            var points = new Vector3[parts + 1];
            points[0] = new Vector3(Some(-0.06, 0.06), 0, Some(-0.06, 0.06));
            for (int i = 0; i < parts; i++)
            {
                float now = lean + 1.25f * Mathf.Pow((i + 0.5f) / parts, 4);
                points[i + 1] = points[i] + (away * Mathf.Sin(now) + Vector3.up * Mathf.Cos(now)) * (length / parts);
            }
            int first = _middles.Count;
            for (int i = 0; i <= parts; i++)
            {
                Point(points[i], -side * (wide * 0.22f), i / (float)parts, own, 1);
                Point(points[i], side * (wide * 0.22f), i / (float)parts, own, 1);
                int from = first + i * 2;
                if (i < parts) _order.AddRange(new[] { from, from + 1, from + 2, from + 1, from + 3, from + 2 });
            }
            // Flat seeds that hang from the last third.
            for (int i = 0; i < seeds; i++)
            {
                float up = Mathf.Lerp(0.66f, 1, (i + 0.5f) / seeds) * parts;
                int part = Mathf.Min((int)up, parts - 1);
                Vector3 from = Vector3.Lerp(points[part], points[part + 1], up - part);
                float size = 0.17f / Mathf.Sqrt(seeds) * Some(0.75, 1.2), around = Some(0, 2 * Math.PI);
                Vector3 hang = (away * Some(0.1, 0.5) + side * (i % 2 == 0 ? 0.35f : -0.35f) + Vector3.down * Some(0.5, 0.9)).normalized * size;
                Vector3 across = new Vector3(Mathf.Cos(around), 0, Mathf.Sin(around)) * (size * 0.24f);
                int at = _middles.Count;
                Point(from, Vector3.zero, up / parts, own, 2);
                Point(from + hang * 0.45f, -across, up / parts, own, 2);
                Point(from + hang * 0.45f, across, up / parts, own, 2);
                Point(from + hang, Vector3.zero, up / parts, own, 2);
                _order.AddRange(new[] { at, at + 1, at + 2, at + 1, at + 3, at + 2 });
            }
        }

        private void Point(Vector3 middle, Vector3 side, float along, float own, float kind)
        {
            _middles.Add(middle);
            _sides.Add(side);
            _kinds.Add(new Vector4(along, own, kind, 0));
        }

        private Mesh Made(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(_middles);
            mesh.SetNormals(_sides);
            mesh.SetUVs(0, _kinds);
            mesh.SetTriangles(_order, 0);
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
