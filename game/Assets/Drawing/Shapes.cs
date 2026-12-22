using UnityEngine;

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
    }
}
