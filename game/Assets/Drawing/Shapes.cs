using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceRace.Drawing
{
    /// <summary>Plain shapes, and flames.</summary>
    public static class Shapes
    {
        public static Transform Add(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 size, Material material)
        {
            var thing = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(thing.GetComponent<Collider>());
            thing.name = name;
            thing.GetComponent<Renderer>().sharedMaterial = material;
            thing.transform.SetParent(parent, false);
            thing.transform.localPosition = position;
            // Unity's cylinder is 2 m tall.
            if (type == PrimitiveType.Cylinder) size.y /= 2;
            thing.transform.localScale = size;
            return thing.transform;
        }

        /// <summary>
        /// A closed tube for the stream shader to look into, and a square for its glow, with points and texture coordinates like a flame's.
        /// </summary>
        public static MeshRenderer AddStream(Transform parent, Material material)
        {
            const int sides = 20, rings = 14;
            var points = new List<Vector3>();
            var kinds = new List<Vector2>();
            var corners = new List<int>();
            for (int ring = 0; ring <= rings; ring++)
                for (int side = 0; side <= sides; side++)
                {
                    float turn = 2 * Mathf.PI * side / sides, down = ring / (float)rings;
                    // Most of the rings go near the bell, where it swells.
                    points.Add(new Vector3(Mathf.Cos(turn), down * down, Mathf.Sin(turn)));
                    kinds.Add(Vector2.zero);
                    if (side == sides) continue;
                    int at = ring * (sides + 1) + side, below = at + sides + 1;
                    if (ring < rings) corners.AddRange(new[] { at, at + 1, below, at + 1, below + 1, below });
                    else if (side > 0) corners.AddRange(new[] { ring * (sides + 1), at, at + 1 });
                }
            int glow = points.Count;
            foreach (var (x, y) in new[] { (-1, -1), (-1, 1), (1, 1), (1, -1) })
            {
                points.Add(new Vector3(x, y, 0));
                kinds.Add(Vector2.right);
            }
            corners.AddRange(new[] { glow, glow + 1, glow + 2, glow, glow + 2, glow + 3 });
            return AddMesh("Stream", points, kinds, corners, new Bounds(new Vector3(0, -60, 0), new Vector3(120, 200, 120)), parent, material);
        }

        /// <summary>
        /// A tube for the flame shader to shape, and a square for its glow. In the tube, X and Z go round and Y runs from 0
        /// at the nozzle to 1 at the tip. In the square, X and Y are its corners. The texture coordinate tells them apart.
        /// </summary>
        public static MeshRenderer AddFlame(Transform parent, Material material)
        {
            const int sides = 24, rings = 16;
            var points = new List<Vector3>();
            var kinds = new List<Vector2>();
            var corners = new List<int>();
            for (int ring = 0; ring <= rings; ring++)
                for (int side = 0; side <= sides; side++)
                {
                    float turn = 2 * Mathf.PI * side / sides;
                    points.Add(new Vector3(Mathf.Cos(turn), ring / (float)rings, Mathf.Sin(turn)));
                    kinds.Add(Vector2.zero);
                    if (ring == rings || side == sides) continue;
                    int at = ring * (sides + 1) + side, below = at + sides + 1;
                    corners.AddRange(new[] { at, at + 1, below, at + 1, below + 1, below });
                }
            int glow = points.Count;
            foreach (var (x, y) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) })
            {
                points.Add(new Vector3(x, y, 0));
                kinds.Add(Vector2.right);
            }
            corners.AddRange(new[] { glow, glow + 1, glow + 2, glow, glow + 2, glow + 3 });
            return AddMesh("Flame", points, kinds, corners, new Bounds(new Vector3(0, -20, 0), Vector3.one * 80), parent, material);
        }

        /// <param name="bounds">The shader makes it far bigger than its points say.</param>
        private static MeshRenderer AddMesh(string name, List<Vector3> points, List<Vector2> kinds, List<int> corners, Bounds bounds, Transform parent, Material material)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(points);
            mesh.SetUVs(0, kinds);
            mesh.SetTriangles(corners, 0);
            mesh.bounds = bounds;
            var thing = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            thing.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = thing.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            thing.transform.SetParent(parent, false);
            return renderer;
        }
    }
}
