using System;
using System.Collections.Generic;
using SpaceRace.Flight;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceRace.Drawing
{
    /// <summary>The glowing air round one thing that falls into it from orbit, and the light it throws on it. The shader explains how it works.</summary>
    public sealed class Plasma
    {
        /// <summary>The picture of the thing as the wind sees it is this many points on a side, and as many seconds old at most.</summary>
        private const int Points = 256;
        private const double NewEvery = 0.1;
        /// <summary>A new picture is made when it has turned this many degrees in the wind.</summary>
        private const float TurnsBy = 0.2f;
        /// <summary>In halves of the width: how sharply the hot skin and the shock bend, how far they stand off, and how far behind the thing they're followed. The air this hot is squeezed so much that they stay close.</summary>
        private const float SkinBends = 0.05f, ShockBends = 0.26f, SkinStands = 0.03f, ShockStands = 0.12f, Trails = 6;
        private const float LightPower = 240;

        private static readonly int Flat = Shader.PropertyToID("_Flat"), Box = Shader.PropertyToID("_Box"), Curve = Shader.PropertyToID("_Curve"), Map = Shader.PropertyToID("_Map"),
            From = Shader.PropertyToID("_From"), Shocks = Shader.PropertyToID("_Shocks"), Front = Shader.PropertyToID("_Front"), Heats = Shader.PropertyToID("_Heats"), Streaks = Shader.PropertyToID("_Streaks"), Hot = Shader.PropertyToID("_Hot"),
            Near = Shader.PropertyToID("_Near"), Edge = Shader.PropertyToID("_Edge"), Far = Shader.PropertyToID("_Far"), Clock = Shader.PropertyToID("_Time2");

        /// <summary>Shared by all of them.</summary>
        private static Texture3D? _streaks;

        private readonly Transform _root;
        private readonly Paints _paints;
        private readonly MeshRenderer _air;
        private readonly Light _light;
        private readonly RenderTexture _front, _across, _down, _shocks, _heats;
        private readonly CommandBuffer _orders = new CommandBuffer { name = "Plasma" };
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        private readonly List<MeshRenderer> _parts = new List<MeshRenderer>();
        private Vector3 _wind;
        private Vector4 _box, _curve;
        private double _made = double.NegativeInfinity;
        /// <summary>Frames left to draw it far too faint to see. The graphics chip needs a moment the first time.</summary>
        private int _toWarm = 3;

        public Plasma(Transform root, Paints paints)
        {
            _root = root;
            _paints = paints;
            Transform air = Shapes.Add(PrimitiveType.Cube, "Glowing air", root, Vector3.zero, Vector3.one, paints.Plasma);
            _air = air.GetComponent<MeshRenderer>();
            _air.shadowCastingMode = ShadowCastingMode.Off;
            _light = new GameObject("Glowing air light").AddComponent<Light>();
            _light.transform.SetParent(root, false);
            _light.type = LightType.Point;
            _light.shadows = LightShadows.None;
            _light.enabled = false;
            // Slopes come from differences between neighbors, which half precision would round into rings.
            _front = Picture(RenderTextureFormat.ARGBFloat);
            _across = Picture(RenderTextureFormat.ARGBFloat);
            _down = Picture(RenderTextureFormat.ARGBFloat);
            // These two are only looked at, and half precision is much faster to look at.
            _shocks = Picture(RenderTextureFormat.ARGBHalf);
            _heats = Picture(RenderTextureFormat.ARGBHalf);
        }

        private static RenderTexture Picture(RenderTextureFormat format) => new RenderTexture(Points, Points, 0, format, RenderTextureReadWrite.Linear)
            { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, useMipMap = false };

        /// <summary>Soft lumps of two sizes that repeat without a seam. The shader pulls them out into streaks.</summary>
        private static Texture3D Noise()
        {
            const int size = 32;
            var some = new System.Random(7);
            float[] Lumps(int across)
            {
                var spots = new float[across * across * across];
                for (int i = 0; i < spots.Length; i++) spots[i] = (float)some.NextDouble();
                return spots;
            }
            float[] large = Lumps(8), small = Lumps(16);
            float At(float[] spots, int across, float x, float y, float z)
            {
                float Spot(int a, int b, int c) => spots[a % across + across * (b % across + across * (c % across))];
                int i = (int)x, j = (int)y, k = (int)z;
                float u = Mathf.SmoothStep(0, 1, x - i), v = Mathf.SmoothStep(0, 1, y - j), w = Mathf.SmoothStep(0, 1, z - k);
                float Row(int b, int c) => Mathf.Lerp(Spot(i, b, c), Spot(i + 1, b, c), u);
                return Mathf.Lerp(Mathf.Lerp(Row(j, k), Row(j + 1, k), v), Mathf.Lerp(Row(j, k + 1), Row(j + 1, k + 1), v), w);
            }
            var bytes = new byte[size * size * size];
            for (int i = 0; i < bytes.Length; i++)
            {
                float x = i % size / (float)size, y = i / size % size / (float)size, z = i / size / size / (float)size;
                bytes[i] = (byte)(255 * (0.6f * At(large, 8, x * 8, y * 8, z * 8) + 0.4f * At(small, 16, x * 16, y * 16, z * 16)));
            }
            var noise = new Texture3D(size, size, size, TextureFormat.R8, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, name = "Streaks" };
            noise.SetPixelData(bytes, 0);
            noise.Apply(false, true);
            return noise;
        }

        /// <param name="into">The way it goes through the air, in Unity's world.</param>
        /// <param name="width">How wide the thing is, in meters.</param>
        /// <param name="dark">Leaves out the light it throws, which would shine through the walls round someone inside.</param>
        /// <returns>Whether there's anything to see.</returns>
        public bool Show(Reentry air, Vector3 into, double width, double time, bool dark)
        {
            bool shows = air.Glow > 0.0005 || _toWarm > 0;
            if (_air.gameObject.activeSelf != shows) _air.gameObject.SetActive(shows);
            _light.enabled = shows && !dark && air.Glow > 0;
            if (!shows) return false;
            if (_toWarm > 0) _toWarm--;
            if (into.sqrMagnitude < 1) into = _root.up;

            Vector3 wind = _root.InverseTransformDirection(into.normalized);
            float half = (float)width / 2;
            if (Vector3.Angle(wind, _wind) > TurnsBy || Math.Abs(time - _made) > NewEvery) Look(wind, half, time);

            // Our eyes and cameras get used to the dark, so a faint glow shows better than its share of the light.
            float glow = Mathf.Pow((float)air.Glow, 0.65f);
            // Pink in the thinnest air, then violet, then orange as it slows down.
            float thick = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.05f, 0.45f, (float)air.Glow)), slow = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(6_900, 5_300, (float)air.Speed));
            Color Mixed(Color pink, Color violet, Color orange) => Color.Lerp(Color.Lerp(pink, violet, thick), orange, slow);
            Color hot = Mixed(new Color(1, 0.42f, 0.45f), new Color(1, 0.6f, 0.76f), new Color(1, 0.7f, 0.58f)), near = Mixed(new Color(1, 0.12f, 0.17f), new Color(1, 0.06f, 0.32f), new Color(0.95f, 0.2f, 0.2f)),
                edge = Mixed(new Color(1, 0.13f, 0.12f), new Color(1, 0.2f, 0.12f), new Color(1, 0.38f, 0.1f)), far = Mixed(new Color(0.8f, 0.12f, 0.2f), new Color(0.42f, 0.09f, 0.42f), new Color(0.5f, 0.2f, 0.07f));
            _block.SetVector(Box, _box);
            _block.SetVector(Curve, _curve);
            _block.SetTexture(Shocks, _shocks);
            _block.SetTexture(Streaks, _streaks ??= Noise());
            _block.SetTexture(Heats, _heats);
            _block.SetVector(Hot, Strong(hot, 13 * glow * (0.35f + 0.65f * thick), 0.4f * glow));
            _block.SetVector(Near, Strong(near, 0.8f * glow, 0));
            _block.SetVector(Edge, Strong(edge, 0.65f * glow, 0));
            _block.SetVector(Far, Strong(far, 0.08f * glow, 0.35f));
            _block.SetVector(Clock, new Vector4((float)(time % 1000), 0.05f, 0, 0));
            _air.SetPropertyBlock(_block);

            _light.color = Color.Lerp(near, hot, 0.45f);
            _light.intensity = LightPower * glow * half * half / 23;
            return true;
        }

        private static Vector4 Strong(Color color, float by, float w) => new Vector4(color.r * by, color.g * by, color.b * by, w);

        /// <summary>Fits a box round the thing with room for the shock, makes the picture, and works out the shock from it.</summary>
        private void Look(Vector3 wind, float half, double time)
        {
            _wind = wind;
            _made = time;
            _parts.Clear();
            _root.GetComponentsInChildren(false, _parts);
            _parts.RemoveAll(part => part == _air || !part.enabled || part.sharedMaterial == _paints.Stream || part.sharedMaterial == _paints.Flame);
            Quaternion turn = Quaternion.LookRotation(wind, Mathf.Abs(wind.y) > 0.98f ? Vector3.right : Vector3.up), back = Quaternion.Inverse(turn);
            Matrix4x4 fromWorld = Matrix4x4.Rotate(back) * _root.worldToLocalMatrix;
            Vector3 least = Vector3.one * 1e6f, most = -least;
            foreach (MeshRenderer part in _parts)
            {
                Matrix4x4 own = fromWorld * part.transform.localToWorldMatrix;
                Bounds bounds = part.localBounds;
                Vector3 middle = own.MultiplyPoint3x4(bounds.center), size = bounds.extents, reach = Vector3.zero;
                for (int i = 0; i < 3; i++) reach[i] = Mathf.Abs(own[i, 0]) * size.x + Mathf.Abs(own[i, 1]) * size.y + Mathf.Abs(own[i, 2]) * size.z;
                least = Vector3.Min(least, middle - reach);
                most = Vector3.Max(most, middle + reach);
            }
            if (_parts.Count == 0) { least = -Vector3.one * half; most = -least; }
            float tail = Trails * half, aside = Mathf.Sqrt(2 * ShockBends * half * (tail * 0.6f + most.z - least.z)) + half * 0.3f;
            least -= new Vector3(aside, aside, tail);
            most += new Vector3(aside, aside, half);
            Vector3 fits = most - least;
            _air.transform.localRotation = turn;
            _air.transform.localPosition = turn * ((least + most) / 2);
            _air.transform.localScale = fits;
            _light.transform.localPosition = turn * new Vector3((least.x + most.x) / 2, (least.y + most.y) / 2, most.z + Mathf.Max(fits.x, fits.y) * 0.25f);
            _light.range = fits.magnitude * 2;
            _box = new Vector4(fits.x, fits.y, fits.z, half);
            _curve = new Vector4(SkinBends, ShockBends, SkinStands, ShockStands) * half;

            Material plasma = _paints.Plasma;
            _orders.Clear();
            _orders.SetGlobalMatrix(Flat, _air.transform.worldToLocalMatrix);
            _orders.SetGlobalVector(Box, _box);
            _orders.SetGlobalVector(Curve, _curve);
            _orders.SetGlobalVector(Map, new Vector4(Points, Points, fits.x / Points, fits.y / Points));
            _orders.SetRenderTarget(_front);
            _orders.ClearRenderTarget(false, true, new Color(-1000, -1000, 0, 0));
            foreach (MeshRenderer part in _parts)
                for (int i = 0; i < part.sharedMaterials.Length; i++) _orders.DrawRenderer(part, plasma, i, 1);
            Pass(_front, _across, 2);
            Pass(_across, _down, 3);
            Pass(_down, _shocks, 4);
            _orders.SetGlobalTexture(Front, _front);
            Pass(_down, _heats, 5);
            Graphics.ExecuteCommandBuffer(_orders);

            void Pass(RenderTexture from, RenderTexture to, int pass)
            {
                _orders.SetGlobalTexture(From, from);
                _orders.SetRenderTarget(to);
                _orders.DrawProcedural(Matrix4x4.identity, plasma, pass, MeshTopology.Triangles, 3);
            }
        }
    }
}
