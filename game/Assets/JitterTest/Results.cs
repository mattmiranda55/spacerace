using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

namespace SpaceRace.JitterTest
{
    /// <summary>One run of the test, saved with what it ran on.</summary>
    public sealed class Results
    {
        public sealed class Shaking
        {
            public double MovingCameraShakePx, MovingCameraErrorPx;
            public double PictureShakePx, PictureWanderPx;
            public int PictureFlickerPixels;
        }

        public sealed class Speed
        {
            public int Width, Height, Frames;
            public double Fps, AverageMs, Slowest1PercentMs, GpuMs;
        }

        public sealed class At
        {
            public string Place = "";
            public double KmFromEarthCenter;
            public Shaking Shake = new Shaking();
            public Shaking OldWay = new Shaking();
            public Speed Timing = new Speed();
        }

        public string Date = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
        public string Version = Application.version;
        public string Machine = $"{SystemInfo.processorType}, {SystemInfo.deviceModel}, {SystemInfo.systemMemorySize / 1024.0:F0} GB";
        public string System = SystemInfo.operatingSystem;
        public string Graphics = $"{SystemInfo.graphicsDeviceName}, {SystemInfo.graphicsDeviceType}";
        public string Unity = Application.unityVersion;
        public string Power = SystemInfo.batteryStatus.ToString();
        public int ShakeFrames;
        public double MostShakeAllowedPx;
        /// <summary>What the pictures measure when the rocket really is moved by the limit.</summary>
        public double PictureReadsLimitAsPx;
        public bool Passed;
        public List<At> Places = new List<At>();

        public void Save(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
            File.WriteAllText(path, JsonConvert.SerializeObject(this, Formatting.Indented) + "\n");
        }
    }
}
