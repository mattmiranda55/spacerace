using System;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

namespace SpaceRace.Measuring
{
    /// <summary>What a saved measurement ran on.</summary>
    public abstract class RunInfo
    {
        [JsonProperty(Order = -2)] public string Date = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
        [JsonProperty(Order = -2)] public string Version = Application.version;
        [JsonProperty(Order = -2)] public string Machine = $"{SystemInfo.processorType}, {SystemInfo.deviceModel}, {SystemInfo.systemMemorySize / 1024.0:F0} GB";
        [JsonProperty(Order = -2)] public string OperatingSystem = SystemInfo.operatingSystem;
        [JsonProperty(Order = -2)] public string Graphics = $"{SystemInfo.graphicsDeviceName}, {SystemInfo.graphicsDeviceType}";
        [JsonProperty(Order = -2)] public string Unity = Application.unityVersion;
        [JsonProperty(Order = -2)] public string Power = SystemInfo.batteryStatus.ToString();

        public void Save(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
            File.WriteAllText(path, JsonConvert.SerializeObject(this, Formatting.Indented) + "\n");
        }

        /// <summary>The file named after an argument such as -measure, or null without it.</summary>
        public static string? PathAfter(string argument)
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, argument);
            return at < 0 ? null : args[at + 1];
        }

        /// <summary>
        /// Draws one frame each time the screen refreshes, as in play. Flat out, frames overlap on the graphics chip
        /// and the average hides the ones a player would see stutter.
        /// </summary>
        public static void PaceToScreen(bool on) => QualitySettings.vSyncCount = on ? 1 : 0;

        public static void RunFlatOut()
        {
            QualitySettings.vSyncCount = 0;
            // More than this only makes the laptop hot.
            Application.targetFrameRate = 60;
            Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
        }
    }
}
