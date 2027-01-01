using System;
using System.Collections.Generic;
using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>What comes out of the small engines of a capsule or a guidance unit while they push it around. Each one that points away from the push is lit.</summary>
    public sealed class JetFlames
    {
        /// <summary>How long a flame gets, in widths of the mouth, and how quickly it's gone, in seconds.</summary>
        private const float Lengths = 26;
        private const double DiesIn = 0.07;
        /// <summary>How much of a push has to be along a jet before it's used.</summary>
        private const float Uses = 0.3f;
        /// <summary>What they burn like. Rated for space, and the figure for the ground only sets how much the gas spreads.</summary>
        private static readonly EngineSpec Kind = new EngineSpec { Thrust = 400, RatedAt = RatedAt.Vacuum, IspVacuum = 290, IspSeaLevel = 120, MinThrottle = 1 };
        private static readonly int Shape = Shader.PropertyToID("_Shape"), Look = Shader.PropertyToID("_Look"), Shocks = Shader.PropertyToID("_Shocks"), Bend = Shader.PropertyToID("_Bend");

        /// <summary>One jet: which way its gas goes, and how brightly it burns.</summary>
        private sealed class Jet
        {
            public readonly MeshRenderer Flame;
            public readonly Vector3 Out;
            public double Burns;
            public Jet(MeshRenderer flame, Vector3 out_) { (Flame, Out) = (flame, out_); }
        }

        private readonly Transform _on;
        private readonly float _mouth;
        private readonly List<Jet> _jets = new List<Jet>();
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        private int _toWarm = 3;

        /// <param name="on">What the jets are on. The places are along its axes.</param>
        private JetFlames(Transform on, Paints paints, float mouth, IEnumerable<(Vector3 at, Vector3 out_)> places)
        {
            (_on, _mouth) = (on, mouth);
            foreach (var (at, out_) in places)
            {
                MeshRenderer flame = Shapes.AddStream(on, paints.Stream);
                flame.transform.SetLocalPositionAndRotation(at, Quaternion.FromToRotation(Vector3.down, out_));
                flame.gameObject.SetActive(false);
                _jets.Add(new Jet(flame, out_.normalized));
            }
        }

        private static Vector3 Way(float degrees) => new Vector3(Mathf.Cos(degrees * Mathf.Deg2Rad), 0, Mathf.Sin(degrees * Mathf.Deg2Rad));

        /// <summary>The small capsule's. They're where art/crew-cabin/outside.py and docking.py put them.</summary>
        public static JetFlames OfCapsule(Transform cabin, Paints paints)
        {
            var places = new List<(Vector3, Vector3)>();
            foreach (int pod in new[] { 45, 135, 225, 315 })
            {
                places.Add((Way(pod) * 0.925f + Vector3.up * 3.55f, Vector3.up + Way(pod) * 0.27f));
                foreach (float side in new[] { -24.5f, 24.5f })
                {
                    places.Add((Way(pod + side) * 2.02f + Vector3.up * 1.13f, Way(pod + side)));
                    places.Add((Way(pod + side) * 2.09f + Vector3.up * 0.92f, Vector3.down + Way(pod + side) * 0.45f));
                }
            }
            return new JetFlames(cabin, paints, 0.1f, places);
        }

        /// <summary>Those of a guidance unit that has some. art/outer-banks/wide_parts.py has the same numbers.</summary>
        public static JetFlames OfGuidance(Transform part, PartSpec spec, Paints paints)
        {
            var places = new List<(Vector3, Vector3)>();
            for (int i = 0; i < 4; i++)
            {
                float at = 22.5f + 90 * i;
                Vector3 pod = Way(at) * ((float)spec.Diameter / 2 + 0.1f) + Vector3.up * ((float)spec.Length / 2), lean = Way(at) * 0.3f;
                foreach (int side in new[] { -1, 1 })
                {
                    places.Add((pod + Way(at + 90) * (0.25f * side), Way(at + 90) * side + lean));
                    places.Add((pod + Vector3.up * (0.22f * side), Vector3.up * side + lean));
                }
            }
            return new JetFlames(part, paints, 0.12f, places);
        }

        public void PutOut()
        {
            foreach (Jet jet in _jets)
            {
                jet.Burns = 0;
                jet.Flame.gameObject.SetActive(false);
            }
        }

        /// <param name="rocket">The model that what they're on belongs to now.</param>
        public void Show(Transform rocket, Flight.Flight flight, double time, double seconds, bool burning)
        {
            Vec3d asked = burning ? flight.JetPush : Vec3d.Zero;
            // The first frames draw one that's far too small to see, so the graphics chip has it ready.
            bool warms = _toWarm > 0 && _toWarm-- > 0;
            Vector3 push = asked.LengthSquared > 0 ? _on.InverseTransformDirection(rocket.TransformDirection(ToUnity.Vector(asked))) / (float)flight.Jets!.Push : Vector3.zero;
            double air = Math.Min(flight.Body.Air.Density(flight.Altitude) / 1.225, 1);
            Plume plume = Plume.Of(Kind, 1, air);
            for (int i = 0; i < _jets.Count; i++)
            {
                Jet jet = _jets[i];
                float along = -Vector3.Dot(push, jet.Out);
                jet.Burns = push != Vector3.zero && along > Uses * push.magnitude ? Mathf.Clamp01(along * 1.5f) : Math.Max(jet.Burns - seconds / DiesIn, 0);
                bool shows = jet.Burns > 0.01 || warms && i == 0;
                if (jet.Flame.gameObject.activeSelf != shows) jet.Flame.gameObject.SetActive(shows);
                if (!shows) continue;
                float width = jet.Burns > 0.01 ? _mouth : 0.001f;
                _block.SetVector(Shape, new Vector4(width, width * Lengths, (float)Math.Pow(air, 0.3), 0));
                _block.SetVector(Look, new Vector4((float)jet.Burns, (float)(time % 100), i * 1.7f, 0));
                _block.SetVector(Shocks, new Vector4((float)plume.First, (float)plume.Apart, (float)plume.Clear, (float)plume.Spread));
                _block.SetVector(Bend, Vector4.zero);
                jet.Flame.SetPropertyBlock(_block);
            }
        }
    }
}
