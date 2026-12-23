using System;
using Unity.Collections;
using UnityEngine;

namespace SpaceRace.JitterTest
{
    /// <summary>
    /// Reads real pictures back from the graphics chip. With the camera bolted to the rocket every picture should
    /// be the same, so any movement of the red, green and blue dots is shake.
    /// </summary>
    public sealed class PictureShake : IDisposable
    {
        private const int Colored = 8;
        private const int Changed = 26;

        private readonly int _width, _height;
        private readonly RenderTexture _target;
        private readonly Texture2D _picture;
        private readonly Vector2d[] _first = new Vector2d[3], _last = new Vector2d[3];
        private Color32[]? _before;
        private bool _found;

        private struct Vector2d { public double X, Y; }

        /// <summary>The most a dot moved from one frame to the next, in pixels.</summary>
        public double Shake { get; private set; }
        /// <summary>The farthest a dot got from where it started, in pixels.</summary>
        public double Wander { get; private set; }
        /// <summary>The most pixels that changed by a tenth or more in one frame. Flickering surfaces show up here.</summary>
        public int Flicker { get; private set; }

        public PictureShake(int width, int height)
        {
            _width = width;
            _height = height;
            _target = new RenderTexture(width, height, 32, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear) { antiAliasing = 4 };
            _picture = new Texture2D(width, height, TextureFormat.RGBA32, false, true);
        }

        private NativeArray<Color32> Take(Camera lens)
        {
            lens.targetTexture = _target;
            lens.Render();
            lens.targetTexture = null;
            RenderTexture.active = _target;
            _picture.ReadPixels(new Rect(0, 0, _width, _height), 0, 0, false);
            RenderTexture.active = null;
            return _picture.GetRawTextureData<Color32>();
        }

        /// <summary>Looks for changes since the last call. The camera should see only the rockets, because the sky and ground do move.</summary>
        public void FindFlicker(Camera lens)
        {
            NativeArray<Color32> now = Take(lens);
            bool started = _before != null;
            _before ??= new Color32[now.Length];
            int changed = 0;
            for (int i = 0; i < now.Length; i++)
            {
                Color32 c = now[i], b = _before[i];
                _before[i] = c;
                if (Math.Abs(c.r - b.r) >= Changed || Math.Abs(c.g - b.g) >= Changed || Math.Abs(c.b - b.b) >= Changed) changed++;
            }
            if (started) Flicker = Math.Max(Flicker, changed);
        }

        /// <summary>Works out where the dots are. The camera should see nothing else.</summary>
        public void FindDots(Camera lens)
        {
            NativeArray<Color32> now = Take(lens);
            var weight = new double[3];
            var sum = new Vector2d[3];
            for (int i = 0; i < now.Length; i++)
            {
                Color32 c = now[i];
                int high = Math.Max(c.r, Math.Max(c.g, c.b));
                int second = high == c.r ? Math.Max(c.g, c.b) : high == c.g ? Math.Max(c.r, c.b) : Math.Max(c.r, c.g);
                if (high - second < Colored) continue;
                int dot = high == c.r ? 0 : high == c.g ? 1 : 2;
                weight[dot] += high - second;
                sum[dot].X += (high - second) * (double)(i % _width);
                sum[dot].Y += (high - second) * (double)(i / _width);
            }

            for (int dot = 0; dot < 3; dot++)
            {
                if (weight[dot] == 0) throw new InvalidOperationException($"Dot {dot} isn't in the picture.");
                var at = new Vector2d { X = sum[dot].X / weight[dot], Y = sum[dot].Y / weight[dot] };
                if (!_found) _first[dot] = at;
                else Shake = Math.Max(Shake, Apart(at, _last[dot]));
                Wander = Math.Max(Wander, Apart(at, _first[dot]));
                _last[dot] = at;
            }
            _found = true;
        }

        public void Save(Camera lens, string path)
        {
            Take(lens);
            // Pictures are measured in linear light, which looks too dark in an image viewer.
            Color[] colors = _picture.GetPixels();
            for (int i = 0; i < colors.Length; i++) colors[i] = colors[i].gamma;
            _picture.SetPixels(colors);
            System.IO.File.WriteAllBytes(path, _picture.EncodeToPNG());
        }

        public void Dispose()
        {
            _target.Release();
            UnityEngine.Object.Destroy(_target);
            UnityEngine.Object.Destroy(_picture);
        }

        private static double Apart(Vector2d a, Vector2d b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));
    }
}
