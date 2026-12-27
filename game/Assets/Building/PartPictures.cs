using System.Collections.Generic;
using System.Linq;
using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Building
{
    /// <summary>Photographs each part once, far below the hall, for the parts list.</summary>
    public static class PartPictures
    {
        private const int Size = 256;
        private static readonly Vector3 Studio = new Vector3(0, -500, 0);

        public static Dictionary<PartSpec, RenderTexture> Take(IEnumerable<PartSpec> parts, PartShelf shelf)
        {
            var thing = new GameObject("Part camera");
            var camera = thing.AddComponent<Camera>();
            camera.enabled = false;
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.nearClipPlane = 1;
            camera.farClipPlane = 100;
            thing.transform.rotation = Quaternion.Euler(14, 215, 0);

            var pictures = new Dictionary<PartSpec, RenderTexture>();
            foreach (PartSpec spec in parts)
            {
                PartModel model = shelf.Make(spec, null!);
                model.Cap(true);
                model.Root.position = Studio;
                // Flat things would be seen edge on.
                if (spec.Fin != null || spec.Sideways) model.Root.rotation = Quaternion.Euler(0, -40, 0);
                Bounds bounds = model.Root.GetComponentsInChildren<Renderer>().Select(renderer => renderer.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
                camera.orthographicSize = Mathf.Max(bounds.extents.y * 1.1f + 0.1f, new Vector2(bounds.extents.x, bounds.extents.z).magnitude * 0.95f);
                thing.transform.position = bounds.center - thing.transform.forward * 45;
                var picture = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32) { name = spec.Id };
                camera.targetTexture = picture;
                camera.Render();
                pictures.Add(spec, picture);
                model.Root.gameObject.SetActive(false);
                Object.Destroy(model.Root.gameObject);
            }
            camera.targetTexture = null;
            Object.Destroy(thing);
            return pictures;
        }
    }
}
