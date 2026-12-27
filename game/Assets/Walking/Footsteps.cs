using System;
using System.Collections.Generic;
using SpaceRace.Flight;
using SpaceRace.Flying;
using SpaceRace.Menus;
using UnityEngine;

namespace SpaceRace.Walking
{
    /// <summary>Boots on sand, concrete and steel, and the wind off the sea.</summary>
    public sealed class Footsteps : MonoBehaviour
    {
        private const float Breeze = 0.07f, Walking = 0.16f, Running = 0.4f;
        /// <summary>No two steps sound quite the same.</summary>
        private const float Varies = 0.1f;
        /// <summary>Higher up there's more wind. This many meters up it's twice as loud.</summary>
        private const float Windier = 40;

        private readonly Dictionary<Footing, AudioClip> _steps = new Dictionary<Footing, AudioClip>();
        /// <summary>One for each foot, so a step doesn't bend the pitch of the one before.</summary>
        private AudioSource[] _feet = null!;
        private AudioSource _wind = null!;
        private int _foot;

        private void Awake()
        {
            foreach (Footing footing in Enum.GetValues(typeof(Footing))) _steps.Add(footing, Noises.Step(footing));
            _feet = new[] { Add(), Add() };
            _wind = Add();
            _wind.clip = Noises.Wind();
            _wind.loop = true;
            _wind.pitch = 0.7f;
            _wind.Play();

            AudioSource Add()
            {
                AudioSource source = gameObject.AddComponent<AudioSource>();
                source.spatialBlend = 0;
                return source;
            }
        }

        public void Blow(double height) => _wind.volume = Breeze * Mathf.Min(1 + Mathf.Max((float)height, 0) / Windier, 3) * (float)Settings.Wind.Strength;

        /// <param name="speed">How fast the person goes, in m/s.</param>
        public void Step(Footing footing, double speed) => Play(footing, Mathf.Lerp(Walking, Running, (float)((speed - Walker.WalkSpeed) / (Walker.RunSpeed - Walker.WalkSpeed))));

        /// <param name="speed">How fast they came down, in m/s.</param>
        public void Land(Footing footing, double speed)
        {
            float loud = Mathf.Clamp((float)speed / 8, 0.2f, 0.9f);
            Play(footing, loud);
            Play(footing, loud);
        }

        private void Play(Footing footing, float loud)
        {
            AudioSource foot = _feet[_foot = 1 - _foot];
            foot.pitch = UnityEngine.Random.Range(1 - Varies, 1 + Varies);
            // The left ear hears the left boot a little better.
            foot.panStereo = _foot == 0 ? -0.12f : 0.12f;
            foot.PlayOneShot(_steps[footing], loud * UnityEngine.Random.Range(1 - 2 * Varies, 1));
        }
    }
}
