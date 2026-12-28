using SpaceRace.Flight;
using SpaceRace.Flying;
using UnityEngine;

namespace SpaceRace.Walking
{
    /// <summary>The crew tower's lift with its doors and chime, and the capsule's hatch.</summary>
    public sealed class TowerSounds : MonoBehaviour
    {
        private const float Hums = 0.22f, Slides = 0.35f, Chimes = 0.3f, Bangs = 0.8f;

        private AudioSource _hum = null!, _once = null!;
        private AudioClip _slide = null!, _chime = null!, _hatch = null!;

        private void Awake()
        {
            (_slide, _chime, _hatch) = (Noises.Slide(), Noises.Chime(), Noises.Clunk());
            _hum = gameObject.AddComponent<AudioSource>();
            (_hum.clip, _hum.loop, _hum.volume) = (Noises.Hum(), true, 0);
            _hum.Play();
            _once = gameObject.AddComponent<AudioSource>();
        }

        /// <param name="wasOpen">How far open the doors were a frame ago.</param>
        public void Follow(Lift lift, double wasOpen, float near)
        {
            float part = Mathf.Clamp01((float)(System.Math.Abs(lift.Speed) / Lift.TopSpeed)), soon = 1 - Mathf.Exp(-10 * Time.deltaTime);
            _hum.volume = Mathf.Lerp(_hum.volume, near * Hums * Mathf.Sqrt(part), soon);
            _hum.pitch = Mathf.Lerp(_hum.pitch, 0.6f + 0.5f * part, soon);
            bool starts = lift.Open != wasOpen && (wasOpen == 0 || wasOpen == 1);
            if (starts) _once.PlayOneShot(_slide, near * Slides);
            if (starts && wasOpen == 0) _once.PlayOneShot(_chime, near * Chimes);
        }

        public void Hatch() => _once.PlayOneShot(_hatch, Bangs);
    }
}
