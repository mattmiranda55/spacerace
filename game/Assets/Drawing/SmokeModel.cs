using System;
using System.Runtime.InteropServices;
using SpaceRace.Flight;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceRace.Drawing
{
    /// <summary>Draws every puff of smoke in one go, as squares the shader turns to the camera.</summary>
    public sealed class SmokeModel
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct Corner
        {
            public Vector3 Puff;
            /// <summary>Which corner, meters across, and the puff's seed.</summary>
            public Vector4 Shape;
            /// <summary>Opacity, heat, 1 for dust, and meters above the ground.</summary>
            public Vector4 Look;
        }

        private const MeshUpdateFlags NoChecks = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers;
        /// <summary>Puffs farther than this are too small to see, in meters.</summary>
        private const double Farthest = 20_000;
        private static readonly int Up = Shader.PropertyToID("_Up");

        private readonly Smoke _smoke;
        private readonly CelestialBody _body;
        private readonly Transform _root;
        private readonly Material _paint;
        private readonly Mesh _mesh = new Mesh { name = "Smoke" };
        private readonly Corner[] _corners = new Corner[Smoke.Most * 4];

        public SmokeModel(Smoke smoke, CelestialBody body, Paints paints)
        {
            _smoke = smoke;
            _body = body;
            var thing = new GameObject("Smoke", typeof(MeshFilter), typeof(MeshRenderer));
            _root = thing.transform;
            _mesh.MarkDynamic();
            _mesh.SetVertexBufferParams(_corners.Length,
                new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 4));
            _mesh.SetIndexBufferParams(Smoke.Most * 6, IndexFormat.UInt16);
            var order = new ushort[Smoke.Most * 6];
            for (int i = 0; i < Smoke.Most; i++)
            {
                int[] square = { 0, 1, 2, 0, 2, 3 };
                for (int j = 0; j < 6; j++) order[i * 6 + j] = (ushort)(i * 4 + square[j]);
            }
            _mesh.SetIndexBufferData(order, 0, 0, order.Length, NoChecks);
            _mesh.subMeshCount = 1;
            _mesh.bounds = new Bounds(Vector3.zero, Vector3.one * (float)(4 * Farthest));
            thing.GetComponent<MeshFilter>().sharedMesh = _mesh;
            var renderer = thing.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            _paint = new Material(paints.Smoke) { mainTexture = Cloud() };
            renderer.sharedMaterial = _paint;
        }

        public void Draw(Vec3d camera, double time)
        {
            Quatd ground = _smoke.Ground(time);
            // Taken from the camera in 64-bit first, so smoke is as steady as everything else.
            Vec3d eye = ground.InverseRotate(camera);
            _root.rotation = ToUnity.Rotation(ground);
            _paint.SetVector(Up, ToUnity.Vector(CelestialBody.Up(camera)));
            int drawn = 0;
            for (int i = 0; i < _smoke.Count; i++)
            {
                ref Smoke.Puff puff = ref _smoke.Puffs[i];
                Vec3d seen = puff.At - eye;
                if (seen.LengthSquared > Farthest * Farthest) continue;
                Vector3 at = ToUnity.Vector(seen);
                var look = new Vector4((float)puff.Opacity, (float)puff.Heat, puff.Dust ? 1 : 0, (float)_body.Altitude(puff.At));
                float size = (float)puff.Size, seed = (float)puff.Seed;
                for (int corner = 0; corner < 4; corner++)
                    _corners[drawn * 4 + corner] = new Corner
                    {
                        Puff = at, Shape = new Vector4(corner == 1 || corner == 2 ? 1 : -1, corner >= 2 ? 1 : -1, size, seed), Look = look,
                    };
                drawn++;
            }
            _mesh.SetVertexBufferData(_corners, 0, 0, drawn * 4, 0, NoChecks);
            _mesh.SetSubMesh(0, new SubMeshDescriptor(0, drawn * 6), NoChecks);
        }

        /// <summary>One lumpy puff: how thick it is in red, and lumps to shade it by in green.</summary>
        private static Texture2D Cloud()
        {
            const int size = 256;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float lumps = 0, strength = 0.5f, scale = 4f / size;
                    for (int octave = 0; octave < 5; octave++, strength /= 2, scale *= 2)
                        lumps += strength * Mathf.PerlinNoise(x * scale + octave * 17.3f, y * scale + octave * 31.7f);
                    float out01 = new Vector2(x + 0.5f - size / 2f, y + 0.5f - size / 2f).magnitude / (size / 2f);
                    // The edge is eaten into by the lumps, and gone before the square ends.
                    float thick = Mathf.SmoothStep(0, 1, Mathf.Clamp01((1 - out01) * 1.7f - (1 - lumps) * 0.6f));
                    pixels[y * size + x] = new Color32((byte)(255 * thick), (byte)(255 * Mathf.Clamp01(lumps)), 0, 255);
                }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }
    }
}
