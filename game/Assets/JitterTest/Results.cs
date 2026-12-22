using System.Collections.Generic;
using SpaceRace.Measuring;

namespace SpaceRace.JitterTest
{
    /// <summary>One run of the test, saved with what it ran on.</summary>
    public sealed class Results : RunInfo
    {
        public sealed class Shaking
        {
            public double MovingCameraShakePx, MovingCameraErrorPx;
            public double PictureShakePx, PictureWanderPx;
            public int PictureFlickerPixels;
        }

        public sealed class At
        {
            public string Place = "";
            public bool EngineOn;
            public double KmFromEarthCenter, MetersPerSecond;
            public int ShakeFrames;
            public Shaking Shake = new Shaking();
            public Shaking OldWay = new Shaking();
            public FrameTimer.Speed Timing = new FrameTimer.Speed();
        }

        public double MostShakeAllowedPx;
        /// <summary>What the pictures measure when the rocket really is moved by the limit.</summary>
        public double PictureReadsLimitAsPx;
        public bool Passed;
        public List<At> Places = new List<At>();
    }
}
