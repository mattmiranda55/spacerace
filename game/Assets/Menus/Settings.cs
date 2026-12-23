using System.Collections.Generic;
using SpaceRace.Measuring;
using UnityEngine;

namespace SpaceRace.Menus
{
    /// <summary>One choice of the player's, kept between games. Measuring runs start from the normal values and keep nothing.</summary>
    public sealed class Setting
    {
        private static readonly bool Kept = RunInfo.PathAfter("-measure") == null;

        public readonly int Normal;
        private readonly string _name;
        private int _value;

        public Setting(string name, int normal)
        {
            _name = name; Normal = normal;
            _value = Kept ? PlayerPrefs.GetInt(name, normal) : normal;
        }

        public int Value
        {
            get => _value;
            set
            {
                _value = value;
                if (Kept) PlayerPrefs.SetInt(_name, value);
            }
        }

        public bool On { get => _value == 1; set => Value = value ? 1 : 0; }
        /// <summary>From 0 to 1, for settings that go up to 100.</summary>
        public float Part => _value / 100f;
        /// <summary>1 at the normal value.</summary>
        public double Strength => _value / (double)Normal;
    }

    public static class Settings
    {
        public const int NoLimit = 0;

        public static readonly Setting Everything = new Setting("Everything", 80);
        public static readonly Setting Engines = new Setting("Engines", 100);
        public static readonly Setting Wind = new Setting("Wind", 60);
        public static readonly Setting Buttons = new Setting("Buttons", 50);
        public static readonly Setting QuietInBackground = new Setting("Quiet in background", 1);
        /// <summary>The key that turns all sound off in flight.</summary>
        public static readonly Setting Sound = new Setting("Sound", 1);

        public static readonly Setting FullScreen = new Setting("Full screen", 1);
        /// <summary>Frames a second, or <see cref="NoLimit"/>.</summary>
        public static readonly Setting FrameLimit = new Setting("Frame limit", 120);
        public static readonly Setting Shake = new Setting("Camera shake", 70);

        public static readonly Setting MouseSpeed = new Setting("Mouse speed", 50);
        public static readonly Setting InvertMouse = new Setting("Invert mouse", 0);

        public static readonly Setting Assist = new Setting("Assist", 1);
        public static readonly Setting Hints = new Setting("Hints", 1);

        /// <summary>Stages in the VAB show on a rocket pulled apart, instead of as a stack of pictures.</summary>
        public static readonly Setting SplitRocket = new Setting("Split rocket", 0);

        private static readonly IReadOnlyList<Setting> All = new[]
        {
            Everything, Engines, Wind, Buttons, QuietInBackground, Sound, FullScreen, FrameLimit, Shake, MouseSpeed, InvertMouse, Assist, Hints, SplitRocket,
        };

        /// <summary>Everything back to normal, keys too.</summary>
        public static void Reset()
        {
            foreach (Setting setting in All) setting.Value = setting.Normal;
            Controls.Reset();
        }
    }
}
