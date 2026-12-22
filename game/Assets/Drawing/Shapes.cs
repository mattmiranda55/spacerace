using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceRace.Drawing
{
    /// <summary>Grey boxes, and the round ones.</summary>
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

        /// <summary>A cone 1 m wide and 1 m long that points down from its wide end.</summary>
        public static Transform AddFlame(Transform parent, Material material)
        {
            const int sides = 24;
            var points = new Vector3[sides + 1];
            var corners = new int[sides * 3];
            points[sides] = Vector3.down;
            for (int i = 0; i < sides; i++)
            {
                float turn = 2 * Mathf.PI * i / sides;
                points[i] = new Vector3(Mathf.Cos(turn) / 2, 0, Mathf.Sin(turn) / 2);
                corners[i * 3] = i;
                corners[i * 3 + 1] = (i + 1) % sides;
                corners[i * 3 + 2] = sides;
            }
            var thing = new GameObject("Flame", typeof(MeshFilter), typeof(MeshRenderer));
            var mesh = new Mesh { name = "Flame", vertices = points, triangles = corners };
            mesh.RecalculateBounds();
            thing.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = thing.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            thing.transform.SetParent(parent, false);
            return thing.transform;
        }
    }
}
