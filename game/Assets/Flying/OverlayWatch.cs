using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SpaceRace.Flying
{
    /// <summary>
    /// Looks for shapes on the overlay that go missing for a moment. Call <see cref="Keep"/> at the end of every frame.
    /// It counts nearly white pixels in each area, which nothing behind the dark shade can be.
    /// </summary>
    public sealed class OverlayWatch
    {
        /// <summary>An area that has fewer than this share of what it had just before and just after has blinked.</summary>
        private const double Missing = 0.7;
        /// <summary>Too few to tell.</summary>
        private const int Least = 200;

        /// <summary>The engines, both dials and the timeline, on a 1600 by 900 screen from the bottom left.</summary>
        private static readonly RectInt[] Areas = { new RectInt(20, 50, 124, 126), new RectInt(156, 40, 156, 156), new RectInt(320, 40, 156, 156), new RectInt(520, 20, 560, 180) };

        private readonly Texture2D _picture = new Texture2D(1, 1, TextureFormat.RGB24, false);
        private readonly List<int[]> _counts = new List<int[]>();
        private readonly string _path;
        private readonly Texture2D _last = new Texture2D(1, 1, TextureFormat.RGB24, false);

        /// <param name="path">Start of the names of pictures it saves of the first blink.</param>
        public OverlayWatch(string path) { _path = path; }

        public int Frames => _counts.Count;
        public int Blinks { get; private set; }
        /// <summary>One bit for each area that has blinked.</summary>
        public int BlinkedIn { get; private set; }
        public static int AreaCount => Areas.Length;

        public void Keep()
        {
            float scale = Screen.height / 900f;
            int wide = (int)(1100 * scale), tall = (int)(210 * scale);
            if (_picture.width != wide) _picture.Reinitialize(wide, tall);
            _picture.ReadPixels(new Rect(0, 0, wide, tall), 0, 0, false);
            var pixels = _picture.GetRawTextureData<byte>();
            var counts = new int[Areas.Length];
            for (int i = 0; i < Areas.Length; i++)
            {
                RectInt area = Areas[i];
                for (int y = (int)(area.yMin * scale); y < area.yMax * scale; y++)
                    for (int x = (int)(area.xMin * scale); x < area.xMax * scale; x++)
                    {
                        int at = (y * wide + x) * 3;
                        if (pixels[at] > 225 && pixels[at + 1] > 225 && pixels[at + 2] > 215) counts[i]++;
                    }
            }
            _counts.Add(counts);
            int n = _counts.Count;
            bool blinked = false;
            if (n >= 3)
                for (int i = 0; i < Areas.Length; i++)
                {
                    int before = _counts[n - 3][i], middle = _counts[n - 2][i], after = _counts[n - 1][i];
                    if (before <= Least || after <= Least || middle >= before * Missing || middle >= after * Missing) continue;
                    blinked = true;
                    BlinkedIn |= 1 << i;
                }
            if (blinked && Blinks++ == 0) File.WriteAllBytes($"{_path} blink.png", _last.EncodeToPNG());
            if (_last.width != wide) _last.Reinitialize(wide, tall);
            _last.LoadRawTextureData(pixels);
        }
    }
}
