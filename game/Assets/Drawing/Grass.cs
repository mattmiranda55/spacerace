using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceRace.Drawing
{
    /// <summary>
    /// The grass on the launch site's dunes, wherever the camera is. It grows in squares, which are filled the first time the camera comes
    /// near. Far squares have fewer tufts with fewer, wider blades. Places are in meters on the site's model.
    /// </summary>
    public sealed class Grass : MonoBehaviour
    {
        /// <summary>How far away the last grass is, and the last that throws a shadow.</summary>
        private const float Last = 190, Shaded = 45;
        /// <summary>A square's side, and the tufts in a square meter where the most grows.</summary>
        private const float Square = 24, Thick = 7;
        /// <summary>The map's whole width, and how far out the model takes the planet's place.</summary>
        private const float MapSize = 900, HalfSize = 425;
        private const int Kinds = 2, FillsPerFrame = 3;
        /// <summary>How far away squares start to be drawn with the second and the third set of blades.</summary>
        private static readonly float[] Farther = { 13, 48 };

        private static readonly int Meadow = Shader.PropertyToID("_Meadow"), MeadowEye = Shader.PropertyToID("_MeadowEye"), Feet = Shader.PropertyToID("_Trodden"),
            Truck = Shader.PropertyToID("_Truck"), TruckAlong = Shader.PropertyToID("_TruckAlong"),
            PixelWide = Shader.PropertyToID("_PixelWide"), Tufts = Shader.PropertyToID("_Tufts");

        /// <summary>The same as in the shader, 32 bytes.</summary>
        private struct Tuft
        {
            public Vector3 Place;
            public float Turn, Size, Rank, Dry, Bloom;
        }

        private sealed class Patch
        {
            public readonly GraphicsBuffer?[] Buffers = new GraphicsBuffer?[Kinds];
            public readonly MaterialPropertyBlock[] Blocks = { new MaterialPropertyBlock(), new MaterialPropertyBlock() };
            public Bounds Room;
        }

        private readonly Dictionary<(int, int), Patch> _patches = new Dictionary<(int, int), Patch>();
        private readonly List<Tuft>[] _growing = { new List<Tuft>(), new List<Tuft>() };
        /// <summary>For each kind, from near to far.</summary>
        private Mesh[][] _blades = { };
        private Material _paint = null!;
        private Transform _model = null!;
        private Color32[] _map = { };
        private int _points;
        private bool _grown;

        /// <summary>Where someone stands in the grass, in the drawn world. Null for nobody.</summary>
        public Vector3? Trodden;
        /// <summary>The truck that stands in the grass, or null.</summary>
        public Transform? Under;

        public static Grass On(Transform model, Paints paints)
        {
            var grass = model.gameObject.AddComponent<Grass>();
            grass._model = model;
            grass._paint = paints.Grass;
            grass._map = paints.GrassMap.GetPixels32();
            grass._points = paints.GrassMap.width;
            grass._blades = new[]
            {
                new[] { GrassBlades.SeaOats(34, 4, 0.011f, 4, 28), GrassBlades.SeaOats(15, 2, 0.018f, 4, 7), GrassBlades.SeaOats(6, 1, 0.034f, 4, 1) },
                new[] { GrassBlades.Short(26, 2, 0.0085f), GrassBlades.Short(11, 1, 0.015f), GrassBlades.Short(5, 1, 0.028f) },
            };
            return grass;
        }

        private void OnDestroy()
        {
            foreach (Patch patch in _patches.Values)
                foreach (GraphicsBuffer? buffer in patch.Buffers) buffer?.Dispose();
            foreach (Mesh[] kind in _blades)
                foreach (Mesh mesh in kind) Destroy(mesh);
        }

        /// <summary>Draws it for this frame. The model has to be where it belongs already.</summary>
        public void Draw(Camera lens)
        {
            Vector3 eye = _model.InverseTransformPoint(lens.transform.position);
            if (!isActiveAndEnabled || eye.y > Last || Math.Max(Math.Abs(eye.x), Math.Abs(eye.z)) > HalfSize + Last) return;
            Shader.SetGlobalMatrix(Meadow, _model.localToWorldMatrix);
            Shader.SetGlobalVector(MeadowEye, new Vector4(eye.x, eye.y, eye.z, Last));
            Shader.SetGlobalFloat(PixelWide, 2 * Mathf.Tan(lens.fieldOfView * Mathf.Deg2Rad / 2) / lens.pixelHeight);
            Vector3 feet = Trodden is Vector3 stand ? _model.InverseTransformPoint(stand) : Vector3.zero;
            Shader.SetGlobalVector(Feet, new Vector4(feet.x, feet.y, feet.z, Trodden == null ? 0 : 0.55f));
            Vector4 middle = Vector4.zero, along = Vector4.zero;
            if (Under != null)
            {
                middle = _model.InverseTransformPoint(Under.TransformPoint(0, 0, TruckModel.Middle));
                middle.w = TruckModel.HalfWide;
                along = _model.InverseTransformDirection(Under.forward) * (TruckModel.HalfLong - TruckModel.HalfWide);
            }
            Shader.SetGlobalVector(Truck, middle);
            Shader.SetGlobalVector(TruckAlong, along);

            int fills = _grown ? FillsPerFrame : int.MaxValue, reach = Mathf.CeilToInt(Last / Square), half = Mathf.CeilToInt(HalfSize / Square);
            int x = Mathf.FloorToInt(eye.x / Square), z = Mathf.FloorToInt(eye.z / Square);
            // From the middle out, so the nearest are filled first.
            for (int ring = 0; ring <= reach; ring++)
                for (int i = -ring; i <= ring; i++)
                    for (int j = -ring; j <= ring; j += Math.Abs(i) == ring || ring == 0 ? 1 : 2 * ring)
                    {
                        var at = (x + i, z + j);
                        if (at.Item1 < -half || at.Item1 >= half || at.Item2 < -half || at.Item2 >= half) continue;
                        if (!_patches.TryGetValue(at, out Patch patch))
                        {
                            if (fills-- <= 0) continue;
                            _patches.Add(at, patch = Fill(at.Item1, at.Item2));
                        }
                        Draw(patch, eye, lens);
                    }
            _grown = true;
        }

        private void Draw(Patch patch, Vector3 eye, Camera lens)
        {
            float away = Mathf.Sqrt(patch.Room.SqrDistance(eye));
            int set = away < Farther[0] ? 0 : away < Farther[1] ? 1 : 2;
            float share = Share(away);
            if (share <= 0) return;
            for (int kind = 0; kind < Kinds; kind++)
            {
                GraphicsBuffer? buffer = patch.Buffers[kind];
                if (buffer == null) continue;
                int count = Mathf.Min(Mathf.CeilToInt(buffer.count * share), buffer.count);
                var look = new RenderParams(_paint)
                {
                    camera = lens, matProps = patch.Blocks[kind], worldBounds = Turned(patch.Room), shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true,
                };
                Graphics.RenderMeshPrimitives(look, _blades[kind][set], 0, count);
                if (away > Shaded || kind == 1 && away > Farther[0]) continue;
                look.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                Graphics.RenderMeshPrimitives(look, _blades[kind][1], 0, count);
            }
        }

        /// <summary>How many of the tufts are left this far away. The same as in the shader.</summary>
        private static float Share(float away) => (away < 22 ? 1 : Mathf.Pow(22 / away, 1.15f)) * Mathf.Clamp01((Last - away) / (Last * 0.25f));

        private Bounds Turned(Bounds room)
        {
            Vector3 half = room.extents;
            Vector3 right = _model.TransformVector(half.x, 0, 0), up = _model.TransformVector(0, half.y, 0), ahead = _model.TransformVector(0, 0, half.z);
            var size = new Vector3(Math.Abs(right.x) + Math.Abs(up.x) + Math.Abs(ahead.x), Math.Abs(right.y) + Math.Abs(up.y) + Math.Abs(ahead.y), Math.Abs(right.z) + Math.Abs(up.z) + Math.Abs(ahead.z));
            return new Bounds(_model.TransformPoint(room.center), size * 2);
        }

        private Patch Fill(int column, int row)
        {
            var random = new System.Random(column * 7919 + row);
            float Some() => (float)random.NextDouble();
            foreach (List<Tuft> kind in _growing) kind.Clear();
            float low = float.MaxValue, high = float.MinValue;
            for (int i = 0; i < Square * Square * Thick; i++)
            {
                float x = (column + Some()) * Square, z = (row + Some()) * Square, luck = Some(), which = Some();
                var tuft = new Tuft { Turn = Some() * 2 * Mathf.PI, Size = Some(), Dry = Some(), Bloom = Some() };
                if (Math.Max(Math.Abs(x), Math.Abs(z)) > HalfSize) continue;
                var (grows, height) = At(x, z);
                // Big clumps stand together, with short grass between them.
                float clump = Mathf.PerlinNoise(x * 0.31f + 300, z * 0.31f + 300);
                bool oats = which < Mathf.Lerp(0.05f, 0.6f, Mathf.InverseLerp(0.38f, 0.62f, clump));
                if (grows <= 0.02f || luck > (oats ? grows : Mathf.Sqrt(grows) * grows)) continue;
                tuft.Place = new Vector3(x, height, z);
                tuft.Size = oats ? Mathf.Lerp(0.6f, 1.15f, tuft.Size) * Mathf.Lerp(0.75f, 1.1f, grows) : Mathf.Lerp(0.6f, 1.3f, tuft.Size);
                tuft.Dry = Mathf.Lerp(0.05f, 0.8f, tuft.Dry * 0.45f + 0.7f * Mathf.PerlinNoise(x * 0.06f + 100, z * 0.06f + 100) - 0.1f) + (oats ? 0 : 0.2f);
                tuft.Bloom = tuft.Bloom * 1.5f - 0.85f;
                low = Math.Min(low, height);
                high = Math.Max(high, height);
                _growing[oats ? 0 : 1].Add(tuft);
            }

            var patch = new Patch();
            if (low > high) low = high = 0;
            patch.Room.SetMinMax(new Vector3(column * Square - 1, low - 0.2f, row * Square - 1), new Vector3((column + 1) * Square + 1, high + 2, (row + 1) * Square + 1));
            for (int kind = 0; kind < Kinds; kind++)
            {
                List<Tuft> tufts = _growing[kind];
                if (tufts.Count == 0) continue;
                for (int i = 0; i < tufts.Count; i++)
                {
                    Tuft tuft = tufts[i];
                    tuft.Rank = i / (float)tufts.Count;
                    tufts[i] = tuft;
                }
                var buffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, tufts.Count, 32);
                buffer.SetData(tufts);
                patch.Buffers[kind] = buffer;
                patch.Blocks[kind].SetBuffer(Tufts, buffer);
            }
            return patch;
        }

        /// <summary>How much grows at a spot, from 0 to 1, and how high the ground is.</summary>
        private (float grows, float height) At(float x, float z)
        {
            float column = Mathf.Clamp((x / MapSize + 0.5f) * _points - 0.5f, 0, _points - 1.001f), row = Mathf.Clamp((z / MapSize + 0.5f) * _points - 0.5f, 0, _points - 1.001f);
            int i = (int)column, j = (int)row;
            var (a, b, c, d) = (Point(i, j), Point(i + 1, j), Point(i, j + 1), Point(i + 1, j + 1));
            Vector2 mixed = Vector2.Lerp(Vector2.Lerp(a, b, column - i), Vector2.Lerp(c, d, column - i), row - j);
            // Nothing next to a road or a wall.
            return (a.x == 0 || b.x == 0 || c.x == 0 || d.x == 0 ? 0 : mixed.x, mixed.y);

            Vector2 Point(int across, int up)
            {
                Color32 color = _map[up * _points + across];
                return new Vector2(color.r / 255f, (color.g * 256 + color.b) / 65535f * 32 - 8);
            }
        }
    }
}
