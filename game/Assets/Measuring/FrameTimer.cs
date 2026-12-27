using System;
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
            /// <summary>Frames that missed 60 fps.</summary>
            public int TooSlow;
            public double Fps, AverageMs, Slowest1PercentMs, SlowestMs;
            /// <summary>Null when the graphics chip reported no times.</summary>
            public double? GpuMs;
            /// <summary>Seconds into the timing that each slow frame came.</summary>
            public List<double> SlowAt = new List<double>();
        }

        /// <summary>One frame at 60 fps, plus 5% because frames that keep up with a 60 Hz screen still vary a little.</summary>
        private const double Limit = 1000 / 60.0 * 1.05;

        private readonly List<double> _frames = new List<double>(), _gpu = new List<double>(), _slowAt = new List<double>();
        private double _seconds;
        /// <summary>How long it has been timing.</summary>
        public double Seconds => _seconds;
        private readonly FrameTiming[] _latest = new FrameTiming[1];

        public void Tick()
        {
            double took = Time.unscaledDeltaTime * 1000.0;
            _frames.Add(took);
            _seconds += took / 1000;
            if (took > Limit) _slowAt.Add(Math.Round(_seconds, 2));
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
                SlowAt = _slowAt,
                GpuMs = _gpu.Count == 0 ? (double?)null : _gpu.Average(),
            };
        }
    }
}
