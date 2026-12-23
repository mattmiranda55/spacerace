using System;
using SpaceRace.Measuring;
using UnityEngine;

namespace SpaceRace.Menus
{
    /// <summary>Applies the settings that belong to no one scene: volume, window and frame rate. Also the game's ears, and the sound of a button.</summary>
    public sealed class SettingsAtWork : MonoBehaviour
    {
        /// <summary>The volume in measuring runs. At 0.001, Unity plays nothing at all.</summary>
        public const float Whisper = 0.01f;
        /// <summary>Full screen draws this many lines, whatever the screen has. It's the size the speed target is set for.</summary>
        private const int Lines = 1080;
        private const int WindowWidth = 1920;

        private static readonly bool Measuring = RunInfo.PathAfter("-measure") != null;
        /// <summary>"-window" keeps the game in a window without changing the setting.</summary>
        private static readonly bool InWindow = Array.IndexOf(Environment.GetCommandLineArgs(), "-window") >= 0;

        /// <summary>Unity starts the way the last run ended, so a measuring run has to ask for its window too.</summary>
        private static bool Fills => Settings.FullScreen.On && !InWindow && !Measuring;
        private static SettingsAtWork _here = null!;

        private AudioSource _button = null!;
        private AudioClip _click = null!;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Begin()
        {
            var thing = new GameObject("Settings at work");
            DontDestroyOnLoad(thing);
            _here = thing.AddComponent<SettingsAtWork>();
        }

        private void Awake()
        {
            gameObject.AddComponent<AudioListener>();
            _button = gameObject.AddComponent<AudioSource>();
            _button.ignoreListenerPause = true;
            _click = Knock();
            Update();
            // A window the player has resized stays the size it was.
            if (Fills != Screen.fullScreen) SetWindow();
        }

        private void Update()
        {
            AudioListener.volume = Measuring ? Whisper
                : Settings.Sound.On && (Application.isFocused || !Settings.QuietInBackground.On) ? Settings.Everything.Part : 0;
            if (!Measuring) SetPace();
        }

        /// <summary>Skips refreshes to stay under the limit, because frames that miss a refresh look uneven.</summary>
        private static void SetPace()
        {
            int limit = Settings.FrameLimit.Value;
            int every = limit == Settings.NoLimit ? 0 : Math.Clamp((int)Math.Round(Screen.currentResolution.refreshRateRatio.value / limit), 1, 4);
            if (QualitySettings.vSyncCount != every) QualitySettings.vSyncCount = every;
        }

        public static void SetWindow()
        {
            DisplayInfo screen = Screen.mainWindowDisplayInfo;
            if (Fills) Screen.SetResolution(Lines * screen.width / screen.height, Lines, FullScreenMode.FullScreenWindow);
            else Screen.SetResolution(WindowWidth, Lines, FullScreenMode.Windowed);
        }

        public static void Click() => _here._button.PlayOneShot(_here._click, Settings.Buttons.Part);

        /// <summary>A soft knock on wood.</summary>
        private static AudioClip Knock()
        {
            const int rate = 44_100;
            var samples = new float[rate / 12];
            for (int i = 0; i < samples.Length; i++)
            {
                double t = i / (double)rate;
                double ring = Math.Sin(2 * Math.PI * 420 * t) * Math.Exp(-t / 0.012) + 0.5 * Math.Sin(2 * Math.PI * 930 * t) * Math.Exp(-t / 0.006);
                samples[i] = (float)(ring * 0.6 * Math.Min(t / 0.001, 1));
            }
            var clip = AudioClip.Create("Knock", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
