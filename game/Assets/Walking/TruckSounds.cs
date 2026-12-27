using System;
using System.Linq;
using SpaceRace.Flight;
using SpaceRace.Flying;
using UnityEngine;

namespace SpaceRace.Walking
{
    /// <summary>The truck's engine, its tyres, its doors and what it bumps into.</summary>
    public sealed class TruckSounds : MonoBehaviour
    {
        private const float Purrs = 0.16f, Pulls = 0.2f, Rolls = 0.3f, Skids = 0.4f;

        private AudioSource _motor = null!, _tyres = null!, _once = null!;
        private AudioClip _door = null!, _bump = null!;

        private void Awake()
        {
            (_door, _bump) = (Noises.Door(), Noises.Thump());
            _motor = Add(Noises.Motor());
            _tyres = Add(Noises.Tyres());
            _once = Add(null);

            AudioSource Add(AudioClip? loop)
            {
                AudioSource source = gameObject.AddComponent<AudioSource>();
                source.spatialBlend = 0;
                source.volume = 0;
                if (loop == null) return source;
                source.clip = loop;
                source.loop = true;
                source.Play();
                return source;
            }
        }

        /// <param name="near">1 for someone in the seat, and less for someone who's getting in or out.</param>
        public void Follow(Truck truck, double pedal, float near)
        {
            // Everything changes a little at a time, or it clicks.
            float soon = 1 - Mathf.Exp(-12 * Time.deltaTime), speed = (float)Math.Abs(truck.Speed);
            _motor.pitch = Mathf.Lerp(_motor.pitch, (float)(truck.Gearbox.Revs / Noises.MotorRevs), soon);
            _motor.volume = Mathf.Lerp(_motor.volume, near * (Purrs + Pulls * (float)Math.Abs(pedal)), soon);
            int touching = truck.Wheels.Count(wheel => wheel.Touches);
            float slides = (float)truck.Wheels.Max(wheel => Math.Min(wheel.Slides, 1)) * Mathf.Clamp01(speed / 3);
            float sand = truck.Wheels.Count(wheel => wheel.Touches && wheel.Footing == Footing.Sand) / 4f;
            _tyres.pitch = Mathf.Lerp(_tyres.pitch, 0.55f + speed / 26 + 0.25f * sand, soon);
            _tyres.volume = Mathf.Lerp(_tyres.volume, near * touching / 4f * (Rolls * Mathf.Clamp01(speed / 18) * (1 + 0.5f * sand) + Skids * slides), soon);
            if (truck.Bumped > 0.8) Once(_bump, Mathf.Clamp((float)truck.Bumped / 9, 0.12f, 1));
        }

        public void Door() => Once(_door, 0.5f);

        private void Once(AudioClip clip, float loud)
        {
            _once.volume = 1;
            _once.pitch = UnityEngine.Random.Range(0.93f, 1.07f);
            _once.PlayOneShot(clip, loud);
        }
    }
}
