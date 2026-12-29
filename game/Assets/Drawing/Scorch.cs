using System;
using System.Collections.Generic;
using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>Burns the paint of one thing that comes home from orbit, and makes it red hot on the way. Scorch.hlsl draws it.</summary>
    public sealed class Scorch
    {
        /// <summary>After this much heat, in J/m^2, it's about two thirds as burnt as it can get.</summary>
        private const double Burns = 24e6;
        /// <summary>It's drawn again when it's burnt this much more, or this many degrees hotter or colder.</summary>
        private const double Step = 0.005, Degrees = 8;
        /// <summary>How much of its heat a dark skin shines away, and in W/m^2/K^4 how much that is.</summary>
        private const double Dark = 0.85, StefanBoltzmann = 5.670374e-8;
        /// <summary>What a square meter of skin needs to get a degree warmer, in joules.</summary>
        private const double Holds = 6_000;
        private const double Cool = 290;

        private static readonly int Burnt = Shader.PropertyToID("_Burnt"), Shape = Shader.PropertyToID("_BurntShape"),
            Mark = Shader.PropertyToID("_BurntMark"), Bare = Shader.PropertyToID("_BurntBare"), BareSpots = Shader.PropertyToID("_BareSpots"),
            X = Shader.PropertyToID("_OnRocketX"), Y = Shader.PropertyToID("_OnRocketY"), Z = Shader.PropertyToID("_OnRocketZ");
        private static readonly MaterialPropertyBlock Paint = new MaterialPropertyBlock();
        private static Shader? _surface;

        /// <summary>The holes in all heat shields, with room for so many rockets.</summary>
        private const int Rockets = 10;
        private static readonly Vector4[] Holes = new Vector4[128];

        private readonly Transform _root;
        private readonly int _first;
        private int _lost;
        /// <summary>Where each part was the first time. A wing that folds keeps its burns where they are.</summary>
        private readonly Dictionary<Renderer, Matrix4x4> _parts = new Dictionary<Renderer, Matrix4x4>();
        private readonly List<MeshRenderer> _found = new List<MeshRenderer>();
        private double _shown, _shownHot = Cool, _hot = Cool;

        /// <param name="number">Which rocket of the flight it is.</param>
        public Scorch(Transform root, int number = 0)
        {
            _root = root;
            _first = number % Rockets * HeatShield.Weak;
        }

        /// <summary>The pieces of its shield that flew off since the last picture.</summary>
        public readonly List<(int which, HeatShield.Spot spot)> Shed = new List<(int, HeatShield.Spot)>();

        /// <param name="heat">What the air gives its front now, in W/m^2.</param>
        public void Show(Flight.Flight flight, double width, double heat, double seconds)
        {
            FlightState state = flight.State;
            Shed.Clear();
            double burnt = 1 - Math.Exp(-state.Heated / Burns);
            if (burnt <= 0 && _shown <= 0)
            {
                _hot = Cool;
                _lost = 0;
                return;
            }
            // It gets as much from the air as it can shine away, or it's still warming up or cooling down.
            for (double left = Math.Min(seconds, 2); left > 0; left -= 0.05)
                _hot = Math.Max(_hot + ((state.Heated > 0 ? heat : 0) - Dark * StefanBoltzmann * Math.Pow(_hot, 4)) / Holds * Math.Min(left, 0.05), Cool);
            bool holed = LookForHoles(flight);
            if (!holed && Math.Abs(burnt - _shown) < Step && Math.Abs(_hot - _shownHot) < Degrees) return;
            (_shown, _shownHot) = (burnt, _hot);
            Draw(state, width, burnt);
        }

        private bool LookForHoles(Flight.Flight flight)
        {
            int lost = 0;
            foreach (double worn in flight.State.Worn) if (worn >= 1) lost++;
            if (lost == _lost) return false;
            int seen = 0;
            for (int i = 0; i < HeatShield.Weak; i++)
            {
                if (flight.State.Worn[i] < 1 || !(flight.WeakSpot(i) is HeatShield.Spot spot)) continue;
                Vector3 at = ToUnity.Vector(spot.At);
                var hole = new Vector4(at.x, at.y, at.z, (float)spot.Size);
                bool known = false;
                for (int k = 0; k < _lost; k++) known |= Holes[_first + HeatShield.Weak - 1 - k] == hole;
                if (!known) Shed.Add((i, spot));
                Found[seen++] = hole;
            }
            _lost = seen;
            // From the back, so a new one doesn't move the rest.
            for (int k = 0; k < seen; k++) Holes[_first + HeatShield.Weak - 1 - k] = Found[k];
            Shader.SetGlobalVectorArray(BareSpots, Holes);
            return true;
        }

        private static readonly Vector4[] Found = new Vector4[HeatShield.Weak];

        /// <summary>Burns it all at once, for something that's in pieces.</summary>
        /// <param name="mark">Its own pattern: three numbers from 0 to 1.</param>
        public static void Char(Renderer part, float amount, float size, Vector3 mark)
        {
            Paint.Clear();
            Paint.SetVector(Burnt, new Vector4(0.6f, 0, 0.8f, amount));
            Paint.SetVector(Shape, new Vector4(size, -size, size, 0));
            Paint.SetVector(Mark, mark);
            part.SetPropertyBlock(Paint);
        }

        private void Draw(FlightState state, double width, double burnt)
        {
            if (_surface == null) _surface = Shader.Find("Space Race/Surface");
            Vec3d from = state.Heated > 0 ? state.HeatedFrom / state.Heated : Vec3d.UnitY;
            Vector3 wind = ToUnity.Vector(from.LengthSquared > 0.01 ? from.Normalized : Vec3d.UnitY);
            // One that turned over and over is burnt all round.
            float tumbled = 1 - Mathf.InverseLerp(0.35f, 0.9f, (float)from.Length);
            var mark = new Vector4((float)Marks.Share(state.BurnMark, 1_000), (float)Marks.Share(state.BurnMark, 1_001), (float)Marks.Share(state.BurnMark, 1_002), tumbled);
            _root.GetComponentsInChildren(false, _found);
            float low = float.PositiveInfinity, high = float.NegativeInfinity;
            foreach (MeshRenderer part in _found)
            {
                // What the lamps in a cabin shine on is inside, where nothing burns.
                if (part.sharedMaterial == null || part.sharedMaterial.shader != _surface || part.sharedMaterial.IsKeywordEnabled("_LAMPS")) continue;
                if (!_parts.TryGetValue(part, out Matrix4x4 own)) _parts.Add(part, own = _root.worldToLocalMatrix * part.transform.localToWorldMatrix);
                Bounds bounds = part.localBounds;
                float middle = own.MultiplyPoint3x4(bounds.center).y, reach = Mathf.Abs(own.m10) * bounds.extents.x + Mathf.Abs(own.m11) * bounds.extents.y + Mathf.Abs(own.m12) * bounds.extents.z;
                low = Mathf.Min(low, middle - reach);
                high = Mathf.Max(high, middle + reach);
            }
            foreach (MeshRenderer part in _found)
            {
                if (!_parts.TryGetValue(part, out Matrix4x4 own)) continue;
                if (burnt <= 0)
                {
                    part.SetPropertyBlock(null);
                    continue;
                }
                Paint.Clear();
                Paint.SetVector(Burnt, new Vector4(wind.x, wind.y, wind.z, (float)burnt));
                Paint.SetVector(Shape, new Vector4((float)width / 2, low, high, (float)_hot));
                Paint.SetVector(Mark, mark);
                Paint.SetVector(Bare, new Vector4(_first + HeatShield.Weak - _lost, _lost, 0, 0));
                Paint.SetVector(X, own.GetRow(0));
                Paint.SetVector(Y, own.GetRow(1));
                Paint.SetVector(Z, own.GetRow(2));
                part.SetPropertyBlock(Paint);
            }
        }
    }
}
