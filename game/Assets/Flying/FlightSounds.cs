using System;
using System.Collections.Generic;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using SpaceRace.Measuring;
using UnityEngine;

namespace SpaceRace.Flying
{
    /// <summary>Engines, wind and bangs, as loud as they'd be where the camera is. In space all that's left is a dull rumble through the hull.</summary>
    public sealed class FlightSounds : MonoBehaviour
    {
        private const string Setting = "Sound";
        private const double HardWind = 22_000, ThroughTheHull = 0.2;
        /// <summary>The volume in measuring runs. At 0.001, Unity plays nothing at all.</summary>
        public const float Whisper = 0.01f;
        /// <summary>Low-pass cutoffs in hertz, in space and in thick air.</summary>
        private const float Dull = 250, Clear = 9_000;
        /// <summary>How much of the way to a new loudness it goes in a second.</summary>
        private const float Follows = 12;

        private sealed class Voice
        {
            public readonly AudioSource Source;
            public readonly AudioLowPassFilter Filter;

            public Voice(Transform parent, AudioClip clip)
            {
                var thing = new GameObject(clip.name);
                thing.transform.SetParent(parent, false);
                Source = thing.AddComponent<AudioSource>();
                Source.clip = clip;
                Source.loop = true;
                Source.volume = 0;
                Source.spatialBlend = 0;
                Filter = thing.AddComponent<AudioLowPassFilter>();
                Source.Play();
            }

            public void Turn(double loudness, double air, double pitch)
            {
                Source.volume = Mathf.Lerp(Source.volume, (float)loudness, 1 - Mathf.Exp(-Follows * Time.unscaledDeltaTime));
                Source.pitch = (float)pitch;
                Filter.cutoffFrequency = Mathf.Lerp(Dull, Clear, (float)Math.Sqrt(Math.Min(air, 1)));
            }
        }

        private static readonly bool Measuring = RunInfo.PathAfter("-measure") != null;
        private readonly float[] _heard = new float[1024];
        private readonly List<Voice> _engines = new List<Voice>();
        private Voice _wind = null!;
        private AudioSource _bangs = null!;
        private AudioClip _engine = null!, _whoosh = null!, _clunk = null!, _thump = null!, _boom = null!;

        /// <summary>The player's choice, kept between games.</summary>
        public static bool On
        {
            get => PlayerPrefs.GetInt(Setting, 1) == 1;
            set => PlayerPrefs.SetInt(Setting, value ? 1 : 0);
        }

        private void Awake()
        {
            gameObject.AddComponent<AudioListener>();
            _engine = Noises.Engine();
            _whoosh = Noises.Whoosh();
            _clunk = Noises.Clunk();
            _thump = Noises.Thump();
            _boom = Noises.Boom();
            _wind = new Voice(transform, Noises.Wind());
            _bangs = gameObject.AddComponent<AudioSource>();
            _bangs.spatialBlend = 0;
            SetVolume();
        }

        /// <summary>Measuring runs play everything too quietly to hear, so they take as long as the real thing.</summary>
        private static void SetVolume() =>
            AudioListener.volume = Measuring ? Whisper : On && Application.isFocused ? 1 : 0;

        /// <summary>How loud the engines are just now, from 0 to 1, after the volume is applied.</summary>
        public double EngineLevel()
        {
            double most = 0;
            foreach (Voice engine in _engines)
            {
                engine.Source.GetOutputData(_heard, 0);
                double sum = 0;
                foreach (float sample in _heard) sum += sample * sample;
                most = Math.Max(most, Math.Sqrt(sum / _heard.Length));
            }
            return most;
        }

        public void Follow(FlightView view)
        {
            SetVolume();
            while (_engines.Count < view.Rockets.Count) _engines.Add(new Voice(transform, _engine));
            double wind = 0, air = 0;
            for (int i = 0; i < view.Rockets.Count; i++)
            {
                if (!(view.FlightOf(i) is Flight.Flight flight))
                {
                    _engines[i].Turn(0, 0, 1);
                    continue;
                }
                Exhaust exhaust = Exhaust.Of(flight, view.NowOf(i));
                double near = Effects.Near(view, i), heard = ThroughTheHull + (1 - ThroughTheHull) * Math.Sqrt(Math.Min(exhaust.Air, 1));
                // One engine is higher than nine.
                _engines[i].Turn(exhaust.Power * near * heard * 0.65, exhaust.Air, exhaust.Lit > 1 ? 0.8 : 1.15);
                if (flight.State.Phase != FlightPhase.Flying) continue;
                wind = Math.Max(wind, near * Math.Sqrt(Math.Min(flight.Read().DynamicPressure / HardWind, 1)));
                air = Math.Max(air, exhaust.Air);
            }
            _wind.Turn(wind * 0.4, Math.Max(air, 0.1), 0.7 + 0.6 * wind);
            foreach (var (rocket, what) in view.News) Bang(what.Kind, (float)Effects.Near(view, rocket));
        }

        private void Bang(FlightEventKind what, float near)
        {
            switch (what)
            {
                case FlightEventKind.Ignition: _bangs.PlayOneShot(_whoosh, 0.7f * near); break;
                case FlightEventKind.StageSeparation: _bangs.PlayOneShot(_clunk, 0.6f * near); break;
                case FlightEventKind.Landed: _bangs.PlayOneShot(_thump, 0.8f * near); break;
                case FlightEventKind.Crashed: _bangs.PlayOneShot(_boom, near); break;
            }
        }
    }
}
