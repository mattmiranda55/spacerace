using System;
using System.Collections.Generic;
using System.IO;
using SpaceRace.Menus;
using UnityEngine;

namespace SpaceRace.Base
{
    /// <summary>
    /// Keeps small copies of frames and finds the ones where something shows for only a frame or two. The copies stay on the
    /// graphics chip until the end, because reading one back makes it wait, and that can hide flicker.
    /// </summary>
    public sealed class BlinkWatch
    {
        private const int Width = 480, Height = 270;
        /// <summary>How different two colors have to be, out of 255 for each of red, green and blue.</summary>
        private const int Different = 40, Same = 12;
        /// <summary>Fewer pixels than this is only an edge moving.</summary>
        private const int FewestPixels = 60;
        private const int MostPictures = 4;

        private readonly List<RenderTexture> _frames = new List<RenderTexture>();
        private readonly List<RenderTexture> _closeUps = new List<RenderTexture>();
        private readonly List<Vector2> _rockets = new List<Vector2>();
        private const int CloseUp = 300;
        private const float MostOff = 0.1f, FarthestJump = 4;

        public int Frames => _frames.Count;

        /// <summary>Call at the end of a frame.</summary>
        /// <param name="rocket">Where the rocket is, or null once the poster is fading.</param>
        public void Keep(Vector2? rocket)
        {
            RenderTexture whole = RenderTexture.GetTemporary(Screen.width, Screen.height, 0), small = new RenderTexture(Width, Height, 0);
            ScreenCapture.CaptureScreenshotIntoRenderTexture(whole);
            // Halving it twice mixes every pixel in. In one step, thin edges come and go.
            RenderTexture half = RenderTexture.GetTemporary(Width * 2, Height * 2, 0);
            Graphics.Blit(whole, half);
            Graphics.Blit(half, small);
            RenderTexture.ReleaseTemporary(half);
            if (rocket is Vector2 at)
            {
                var near = new RenderTexture(CloseUp, CloseUp, 0);
                var part = new Vector2((float)CloseUp / Screen.width, (float)CloseUp / Screen.height);
                Graphics.Blit(whole, near, part, at - part / 2);
                _closeUps.Add(near);
                _rockets.Add(at);
            }
            RenderTexture.ReleaseTemporary(whole);
            _frames.Add(small);
        }

        /// <summary>How many frames had something in them that wasn't there just before or just after, away from the rocket. Saves pictures of the first few.</summary>
        public int Count(string path)
        {
            var pictures = new List<Color32[]>();
            var reader = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            foreach (RenderTexture frame in _frames)
            {
                Read(frame, reader);
                pictures.Add(reader.GetPixels32());
            }
            int blinks = 0;
            for (int i = 1; i + 1 < pictures.Count; i++)
            {
                int pixels = Math.Max(Blinking(pictures, i, i + 1), i + 2 < pictures.Count ? Blinking(pictures, i, i + 2) : 0);
                if (pixels < FewestPixels) continue;
                Debug.Log($"Frame {i} of {pictures.Count} blinks, {pixels} pixels: {path}");
                if (blinks++ < MostPictures)
                    for (int near = i - 1; near <= i + 1; near++)
                    {
                        Read(_frames[near], reader);
                        File.WriteAllBytes($"{path} blink {i}, frame {near}.png", reader.EncodeToPNG());
                    }
            }
            foreach (RenderTexture frame in _frames) frame.Release();
            UnityEngine.Object.Destroy(reader);
            return blinks;
        }

        /// <summary>
        /// How many frames had a rocket with parts missing, or in a different place than the frame before. It should always
        /// have the same amount of orange, in about the same part of the close-up.
        /// </summary>
        public int CountBrokenRockets(string path)
        {
            var reader = new Texture2D(CloseUp, CloseUp, TextureFormat.RGB24, false);
            int broken = 0, usual = 0;
            Vector2 last = Vector2.zero;
            for (int i = 0; i < _closeUps.Count; i++)
            {
                RenderTexture.active = _closeUps[i];
                reader.ReadPixels(new Rect(0, 0, CloseUp, CloseUp), 0, 0);
                RenderTexture.active = null;
                Color32[] pixels = reader.GetPixels32();
                int orange = 0;
                Vector2 middle = Vector2.zero;
                for (int p = 0; p < pixels.Length; p++)
                {
                    if (Apart(pixels[p], MenuLook.Orange) > Different) continue;
                    orange++;
                    middle += new Vector2(p % CloseUp, p / CloseUp);
                }
                middle /= Mathf.Max(orange, 1);
                if (i == 0) (usual, last) = (orange, middle);
                bool wrong = Mathf.Abs(orange - usual) > usual * MostOff || (middle - last).magnitude > FarthestJump;
                last = middle;
                if (!wrong) continue;
                Debug.Log($"Frame {i} of {_closeUps.Count} has a broken rocket, {orange} orange pixels where {usual} are usual: {path}");
                if (broken++ < MostPictures) File.WriteAllBytes($"{path} broken rocket {i}.png", reader.EncodeToPNG());
            }
            foreach (RenderTexture closeUp in _closeUps) closeUp.Release();
            UnityEngine.Object.Destroy(reader);
            return broken;
        }

        /// <summary>How many pixels change at one frame and are back by another.</summary>
        private int Blinking(List<Color32[]> pictures, int at, int back)
        {
            int pixels = 0;
            for (int p = 0; p < pictures[at].Length; p++)
                if (!NearRocket(p, at) && Apart(pictures[at - 1][p], pictures[back][p]) < Same && Apart(pictures[at][p], pictures[at - 1][p]) > Different) pixels++;
            return pixels;
        }

        /// <summary>The stripes of a moving rocket look like blinks. CountBrokenRockets looks after that part.</summary>
        private bool NearRocket(int pixel, int frame)
        {
            if (frame >= _rockets.Count) return false;
            var from = new Vector2(pixel % Width, pixel / Width) - _rockets[frame] * new Vector2(Width, Height);
            return Mathf.Max(Mathf.Abs(from.x), Mathf.Abs(from.y)) < CloseUp / 2 * Width / 1920;
        }

        private static void Read(RenderTexture frame, Texture2D into)
        {
            RenderTexture.active = frame;
            into.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            RenderTexture.active = null;
        }

        private static int Apart(Color32 a, Color32 b) => Math.Abs(a.r - b.r) + Math.Abs(a.g - b.g) + Math.Abs(a.b - b.b);
    }
}
