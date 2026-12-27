using System.Collections.Generic;
using System.Linq;
using SpaceRace.Drawing;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceRace.Building
{
    /// <summary>The inside of the VAB: a tall hall with doors, work platforms and a crane. It's made of boxes until it's modeled in Blender.</summary>
    public sealed class WorkshopRoom
    {
        /// <summary>From the middle to a wall, and from the floor to the roof.</summary>
        public const float Half = 110, Height = 126;
        private const float Bay = 10;
        private const int DoorRows = 16;
        private static readonly int SkyFromWorld = Shader.PropertyToID("_SkyFromWorld"), Air = Shader.PropertyToID("_Height"), Below = Shader.PropertyToID("_Below"),
            SkyPicture = Shader.PropertyToID("_SkyPicture"), ClearSky = Shader.PropertyToID("_ClearSky"), SkyLight = Shader.PropertyToID("_SkyLight");

        private sealed class Pile
        {
            public readonly List<Vector3> Points = new List<Vector3>(), Normals = new List<Vector3>();
            public readonly List<int> Corners = new List<int>();
        }

        private readonly Dictionary<string, Pile> _piles = new Dictionary<string, Pile>();

        public WorkshopRoom(Camera lens, Light lamp, Paints paints)
        {
            LightUp(lens, lamp);
            Floor();
            foreach (int side in new[] { -1, 1 })
            {
                Wall(Quaternion.Euler(0, 90 * side, 0), false);
                Platforms(side);
            }
            Wall(Quaternion.identity, true);
            Wall(Quaternion.Euler(0, 180, 0), false);
            Roof();
            Build(paints);
        }

        /// <summary>The shaders take their light and reflections from a picture of the sky, so the room gives them pictures of a lit hall.</summary>
        private static void LightUp(Camera lens, Light lamp)
        {
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.backgroundColor = Color.black;
            lens.nearClipPlane = 0.1f;
            lens.farClipPlane = 420;
            RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.black;
            RenderSettings.reflectionIntensity = 0;
            lamp.color = new Color(1, 0.93f, 0.82f);
            lamp.intensity = 1.9f;
            lamp.transform.rotation = Quaternion.Euler(52, 28, 0);

            var up = new Matrix4x4(new Vector4(-1, 0, 0, 0), new Vector4(0, 0, 1, 0), new Vector4(0, -1, 0, 0), new Vector4(0, 0, 0, 1));
            Shader.SetGlobalMatrix(SkyFromWorld, up);
            Shader.SetGlobalVector(Air, new Vector4(0, 637_100, 5_600, 1));
            Shader.SetGlobalVector(Below, new Color(0.2f, 0.18f, 0.15f));
            Color low = new Color(0.3f, 0.33f, 0.34f), high = new Color(0.62f, 0.6f, 0.55f);
            Shader.SetGlobalTexture(SkyLight, Picture(4, 32, (around, height) => Color.Lerp(low, high, Mathf.Clamp01(height * 2 - 1))));
            Texture hall = Picture(256, 64, (around, height) =>
            {
                bool window = height > 0.35f && height < 0.6f && Mathf.Repeat(around * 16, 1) < 0.35f, lamps = height > 0.8f && Mathf.Repeat(around * 8, 1) < 0.5f;
                return lamps ? Color.white * 3 : window ? new Color(1.9f, 1.6f, 1.2f) : Color.Lerp(new Color(0.12f, 0.17f, 0.18f), new Color(0.42f, 0.4f, 0.36f), height * 1.5f);
            });
            Shader.SetGlobalTexture(SkyPicture, hall);
            Shader.SetGlobalTexture(ClearSky, hall);
        }

        private static Texture Picture(int width, int height, System.Func<float, float, Color> color)
        {
            var picture = new Texture2D(width, height, TextureFormat.RGBAHalf, true, true);
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++) picture.SetPixel(x, y, color((x + 0.5f) / width, (y + 0.5f) / height));
            picture.Apply();
            return picture;
        }

        private void Floor()
        {
            Box("Concrete", new Vector3(0, -0.5f, 0), new Vector3(Half * 2, 1, Half * 2), Quaternion.identity);
            Ring("Orange paint", 7.4f, 7.9f, 0.02f);
            Ring("Cream paint", 8.1f, 8.25f, 0.02f);
            for (int i = 0; i < 4; i++)
            {
                Quaternion turn = Quaternion.Euler(0, 90 * i, 0);
                Box("Cream paint", turn * new Vector3(0, 0.01f, 15), new Vector3(0.3f, 0.02f, 12), turn);
                // The stand the rocket would be lowered onto.
                Box("Tower paint", turn * new Vector3(0, 0.2f, 2), new Vector3(0.5f, 0.4f, 3), turn);
            }
        }

        private void Wall(Quaternion turn, bool doors)
        {
            Slab("Cream paint", 0, Height / 2, Half + 0.25f, Half * 2 + 1, Height, 0.5f);
            Slab("Teal paint", 0, 3, Half - 0.05f, Half * 2, 6, 0.1f);
            Slab("Orange paint", 0, 6.2f, Half - 0.1f, Half * 2, 0.4f, 0.2f);
            for (float x = -Half; x <= Half; x += Bay)
            {
                Slab("Tower paint", x, Height / 2, Half - 0.5f, 0.35f, Height, 1);
                Slab("Tower paint", x, Height / 2, Half - 1.05f, 1, Height, 0.12f);
            }
            for (float y = 14; y < Height - 6; y += 8) Slab("Tower paint", 0, y, Half - 0.3f, Half * 2, 0.35f, 0.4f);
            if (doors) Doors();
            else
                for (float x = -Half + Bay / 2; x < Half; x += Bay)
                    for (float y = 34; y < Height - 8; y += 8) Slab("Lantern", x, y, Half - 0.03f, 5, 5, 0.06f);

            void Doors()
            {
                for (int side = -1; side <= 1; side += 2)
                    for (int row = 0; row < DoorRows; row++)
                    {
                        Slab(row % 2 == 0 ? "Teal paint" : "Ribbed steel", side * 4.45f, 3.5f + row * 7, Half - 1.4f, 8.7f, 6.8f, 0.4f);
                        Slab("Orange paint", side * 0.35f, 3.5f + row * 7, Half - 1.7f, 0.5f, 6.8f, 0.2f);
                    }
                Slab("Orange paint", 0, DoorRows * 7 + 1, Half - 1.4f, 20, 1.6f, 1.2f);
            }

            void Slab(string paint, float x, float y, float z, float width, float height, float depth) =>
                Box(paint, turn * new Vector3(x, y, z), new Vector3(width, height, depth), turn);
        }

        private void Platforms(int side)
        {
            const float deep = 5, wide = 60;
            float middle = side * (Half - 1.2f - deep / 2), edge = side * (Half - 1.2f - deep);
            for (float y = 9; y < Height - 19; y += 9)
            {
                Box("Ribbed steel", new Vector3(middle, y, 0), new Vector3(deep, 0.3f, wide), Quaternion.identity);
                Box("Orange paint", new Vector3(edge, y, 0), new Vector3(0.25f, 0.6f, wide), Quaternion.identity);
                foreach (float rail in new[] { 0.7f, 1.2f }) Box("Orange paint", new Vector3(edge, y + rail, 0), new Vector3(0.07f, 0.07f, wide), Quaternion.identity);
                for (float z = -wide / 2; z <= wide / 2; z += 2.5f) Box("Orange paint", new Vector3(edge, y + 0.7f, z), new Vector3(0.07f, 1.1f, 0.07f), Quaternion.identity);
                for (float z = -24; z <= 24; z += 8) Box("Lantern", new Vector3(middle, y - 0.2f, z), new Vector3(3, 0.08f, 0.4f), Quaternion.identity);
            }
            foreach (float z in new[] { -wide / 2 + 0.5f, wide / 2 - 0.5f }) Box("Tower paint", new Vector3(edge + side * 0.6f, 50, z), new Vector3(0.6f, 100, 0.6f), Quaternion.identity);
        }

        private void Roof()
        {
            Box("Tower paint", new Vector3(0, Height + 0.3f, 0), new Vector3(Half * 2 + 1, 0.5f, Half * 2 + 1), Quaternion.identity);
            for (float z = -Half + Bay / 2; z < Half; z += Bay)
            {
                Box("Steel", new Vector3(0, Height - 1.6f, z), new Vector3(Half * 2, 0.4f, 0.5f), Quaternion.identity);
                for (float x = -96; x <= 96; x += 12) Box("Lantern", new Vector3(x, Height - 0.2f, z + 2.5f), new Vector3(6, 0.2f, 1.6f), Quaternion.identity);
            }
            foreach (float x in new[] { -Half + 1.8f, Half - 1.8f }) Box("Steel", new Vector3(x, Height - 9, 0), new Vector3(0.8f, 1, Half * 2), Quaternion.identity);
            foreach (float z in new[] { -2.5f, 2.5f }) Box("Orange paint", new Vector3(0, Height - 7.5f, z), new Vector3(Half * 2 - 3, 1.8f, 1), Quaternion.identity);
            Box("Cream paint", new Vector3(0, Height - 6.4f, 0), new Vector3(4, 1.6f, 7), Quaternion.identity);
            Box("Steel", new Vector3(0, Height - 10, 0), new Vector3(0.12f, 6, 0.12f), Quaternion.identity);
            Box("Orange paint", new Vector3(0, Height - 13.4f, 0), new Vector3(0.9f, 1.2f, 0.9f), Quaternion.identity);
        }

        private Pile On(string paint)
        {
            if (!_piles.TryGetValue(paint, out Pile pile)) _piles.Add(paint, pile = new Pile());
            return pile;
        }

        private void Box(string paint, Vector3 middle, Vector3 size, Quaternion turn)
        {
            Pile pile = On(paint);
            foreach (Vector3 way in new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back })
            {
                Vector3 side = Mathf.Abs(way.y) > 0.5f ? Vector3.right : Vector3.up, other = Vector3.Cross(way, side);
                int first = pile.Points.Count;
                foreach (var (a, b) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) })
                {
                    pile.Points.Add(middle + turn * Vector3.Scale(way + side * a + other * b, size / 2));
                    pile.Normals.Add(turn * way);
                }
                pile.Corners.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
            }
        }

        private void Ring(string paint, float inner, float outer, float height)
        {
            const int sides = 96;
            Pile pile = On(paint);
            int first = pile.Points.Count;
            for (int i = 0; i <= sides; i++)
            {
                Vector3 way = Quaternion.Euler(0, 360f * i / sides, 0) * Vector3.forward;
                pile.Points.Add(way * inner + Vector3.up * height);
                pile.Points.Add(way * outer + Vector3.up * height);
                pile.Normals.Add(Vector3.up);
                pile.Normals.Add(Vector3.up);
                if (i == sides) continue;
                int at = first + i * 2;
                pile.Corners.AddRange(new[] { at, at + 1, at + 3, at, at + 3, at + 2 });
            }
        }

        private void Build(Paints paints)
        {
            Dictionary<string, Material> materials = Materials(paints);
            var root = new GameObject("VAB").transform;
            foreach (KeyValuePair<string, Pile> pile in _piles)
            {
                var mesh = new Mesh { name = pile.Key, indexFormat = IndexFormat.UInt32 };
                mesh.SetVertices(pile.Value.Points);
                mesh.SetNormals(pile.Value.Normals);
                mesh.SetTriangles(pile.Value.Corners, 0);
                var thing = new GameObject(pile.Key, typeof(MeshFilter), typeof(MeshRenderer));
                thing.transform.SetParent(root, false);
                thing.GetComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = thing.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = materials[pile.Key];
                // The one lamp shines through the roof.
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        public static Dictionary<string, Material> Materials(Paints paints) =>
            new[] { paints.Site, paints.Parts }.SelectMany(model => model.GetComponentsInChildren<Renderer>(true)).SelectMany(renderer => renderer.sharedMaterials)
                .Distinct().ToDictionary(material => material.name);
    }
}
