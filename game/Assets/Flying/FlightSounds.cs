using System;
using System.Collections.Generic;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using SpaceRace.Menus;
using UnityEngine;

namespace SpaceRace.Flying
{
    /// <summary>Engines, wind, the pad's water and bangs, as loud as they'd be where the camera is. In space all that's left is a dull rumble through the hull.</summary>
    public sealed class FlightSounds : MonoBehaviour
    {
        private const double HardWind = 22_000, ThroughTheHull = 0.2;
        /// <summary>Low-pass cutoffs in hertz, in space and in thick air.</summary>
        private const float Dull = 250, Clear = 9_000;
        /// <summary>How much of it gets into the capsule, and the cutoff there.</summary>
        private const float InsideLoud = 0.75f, InsideClear = 750;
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

            public void Turn(double loudness, double air, double pitch, bool inside)
            {
                if (inside) loudness *= InsideLoud;
                Source.volume = Mathf.Lerp(Source.volume, (float)loudness, 1 - Mathf.Exp(-Follows * Time.unscaledDeltaTime));
                Source.pitch = (float)pitch;
                Filter.cutoffFrequency = Mathf.Lerp(Dull, Clear, (float)Math.Sqrt(Math.Min(air, 1)));
                if (inside) Filter.cutoffFrequency = Mathf.Min(Filter.cutoffFrequency, InsideClear);
            }
        }

        private readonly float[] _heard = new float[1024];
        private readonly List<Voice?> _engines = new List<Voice?>();
        private Voice _wind = null!, _water = null!;
        private AudioSource _bangs = null!;
        /// <summary>In m/s, and the meters after which a blast is half as loud.</summary>
        private const double SpeedOfSound = 343, BlastHeard = 400;
        private readonly List<(double wait, float loud)> _blasts = new List<(double, float)>();
        private AudioClip _engine = null!, _whoosh = null!, _clunk = null!, _thump = null!, _boom = null!;

        private void Awake()
        {
            _engine = Noises.Engine();
            _whoosh = Noises.Whoosh();
            _clunk = Noises.Clunk();
            _thump = Noises.Thump();
            _boom = Noises.Boom();
            _wind = new Voice(transform, Noises.Wind());
            _water = new Voice(transform, Noises.Water());
            _bangs = gameObject.AddComponent<AudioSource>();
            _bangs.spatialBlend = 0;
        }

        /// <summary>How loud the engines are just now, from 0 to 1, after the volume is applied.</summary>
        public double EngineLevel()
        {
            double most = 0;
            foreach (Voice? engine in _engines)
            {
                if (engine == null) continue;
                engine.Source.GetOutputData(_heard, 0);
                double sum = 0;
                foreach (float sample in _heard) sum += sample * sample;
                most = Math.Max(most, Math.Sqrt(sum / _heard.Length));
            }
            return most;
        }

        public void Follow(FlightView view)
        {
            bool inside = view.Inside;
            while (_engines.Count < view.Rockets.Count) _engines.Add(null);
            double wind = 0, air = 0;
            for (int i = 0; i < view.Rockets.Count; i++)
            {
                if (!(view.FlightOf(i) is Flight.Flight flight))
                {
                    _engines[i]?.Turn(0, 0, 1, inside);
                    continue;
                }
                Exhaust exhaust = Exhaust.Of(flight, view.NowOf(i));
                double near = Effects.Near(view, i), heard = ThroughTheHull + (1 - ThroughTheHull) * Math.Sqrt(Math.Min(exhaust.Air, 1));
                // One engine is higher than nine.
                // Most pieces of a rocket never light an engine, so they don't need a voice.
                if (exhaust.Lit > 0) _engines[i] ??= new Voice(transform, _engine);
                _engines[i]?.Turn(exhaust.Power * near * heard * 0.9 * Settings.Engines.Part, exhaust.Air, exhaust.Lit > 1 ? 0.8 : 1.15, inside);
                if (flight.State.Phase != FlightPhase.Flying) continue;
                wind = Math.Max(wind, near * Math.Sqrt(Math.Min(flight.Read().DynamicPressure / HardWind, 1)));
                air = Math.Max(air, exhaust.Air);
            }
            _wind.Turn(wind * 0.4 * Settings.Wind.Strength, Math.Max(air, 0.1), 0.7 + 0.6 * wind, inside);
            _water.Turn((view.Effects!.Deluge.Front - view.Effects.Deluge.Tail) / Deluge.Fall * Effects.Near(view, view.StartedFrom.Middle(CelestialBody.Earth, view.Now.Time)) * 0.3 * Settings.Engines.Part, 1, 1, inside);
            foreach (var (rocket, what) in view.News)
            {
                Bang(what.Kind, (float)Effects.Near(view, rocket) * Settings.Engines.Part);
                if (what.Kind != FlightEventKind.Exploded) continue;
                double away = (view.NowOf(rocket).Base - view.Chase.Position).Length, carries = Math.Min(CelestialBody.Earth.Air.Density(view.Flight.Altitude) / 1.2, 1);
                _blasts.Add((away / SpeedOfSound, (float)(Math.Sqrt(carries) / (1 + away / BlastHeard)) * Settings.Engines.Part));
            }
            // A blast is seen first and heard later.
            for (int i = _blasts.Count - 1; i >= 0; i--)
            {
                _blasts[i] = (_blasts[i].wait - Time.deltaTime, _blasts[i].loud);
                if (_blasts[i].wait > 0) continue;
                _bangs.PlayOneShot(_boom, _blasts[i].loud);
                _blasts.RemoveAt(i);
            }
        }

        private void Bang(FlightEventKind what, float near)
        {
            switch (what)
            {
                case FlightEventKind.Ignition: _bangs.PlayOneShot(_whoosh, 0.7f * near); break;
                case FlightEventKind.StageSeparation: _bangs.PlayOneShot(_clunk, 0.6f * near); break;
                case FlightEventKind.DroguesOut: _bangs.PlayOneShot(_clunk, 0.7f * near); _bangs.PlayOneShot(_whoosh, 0.6f * near); break;
                case FlightEventKind.MainsOut: _bangs.PlayOneShot(_whoosh, near); break;
                case FlightEventKind.Landed: _bangs.PlayOneShot(_thump, 0.8f * near); break;
                case FlightEventKind.Crashed: _bangs.PlayOneShot(_thump, near); break;
            }
        }
    }
}
