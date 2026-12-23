using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SpaceRace.Measuring
{
    /// <summary>Times frames on screen. Call <see cref="Tick"/> once a frame.</summary>
    public sealed class FrameTimer
    {
        public sealed class Speed
        {
            public int Width, Height, Frames;
            /// <summary>Frames that took longer than 90 fps allows.</summary>
            public int TooSlow;
            public double Fps, AverageMs, Slowest1PercentMs, SlowestMs;
            /// <summary>Null when the graphics chip reported no times.</summary>
            public double? GpuMs;
        }

        private const double Limit = 1000 / 90.0;

        private readonly List<double> _frames = new List<double>(), _gpu = new List<double>();
        private readonly FrameTiming[] _latest = new FrameTiming[1];

        public void Tick()
        {
            _frames.Add(Time.unscaledDeltaTime * 1000.0);
            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, _latest) == 1 && _latest[0].gpuFrameTime > 0) _gpu.Add(_latest[0].gpuFrameTime);
        }

        public Speed Read()
        {
            _frames.Sort();
            double average = _frames.Average();
            return new Speed
            {
                Width = Screen.width, Height = Screen.height, Frames = _frames.Count, TooSlow = _frames.Count(ms => ms > Limit),
                Fps = 1000 / average, AverageMs = average,
                Slowest1PercentMs = _frames[(int)(_frames.Count * 0.99)], SlowestMs = _frames[_frames.Count - 1],
                GpuMs = _gpu.Count == 0 ? (double?)null : _gpu.Average(),
            };
        }
    }
}
