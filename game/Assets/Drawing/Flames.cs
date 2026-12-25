using System;
using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>The flames of one rocket's engines, and the light they throw on it and the ground.</summary>
    public sealed class Flames
    {
        private const double LightsIn = 0.12, DiesIn = 0.2;
        /// <summary>Length at full throttle, in engine widths.</summary>
        private const double Lengths = 8;
        private const double LightPower = 60;
        private static readonly int Shape = Shader.PropertyToID("_Shape"), Look = Shader.PropertyToID("_Look");

        private readonly MeshRenderer[] _flames;
        private readonly double[] _burning;
        private readonly Light? _light;
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();

        /// <param name="shines">False for engines close to one whose light does for both.</param>
        public Flames(Transform rocket, int most, Paints paints, bool shines = true)
        {
            _flames = new MeshRenderer[most];
            _burning = new double[most];
            for (int i = 0; i < most; i++) _flames[i] = Shapes.AddFlame(rocket, paints.Flame);
            PutOut();
            if (!shines) return;
            _light = new GameObject("Flame light").AddComponent<Light>();
            _light.enabled = false;
            _light.transform.SetParent(rocket, false);
            _light.type = LightType.Point;
            _light.shadows = LightShadows.None;
            _light.color = new Color(1, 0.62f, 0.3f);
        }

        public void PutOut()
        {
            Array.Clear(_burning, 0, _burning.Length);
            foreach (MeshRenderer flame in _flames) flame.gameObject.SetActive(false);
            if (_light != null) _light.enabled = false;
        }

        /// <param name="engine">Null for a stage without one.</param>
        /// <param name="burning">Null to leave the flames out.</param>
        public void Show(Rocket.PlacedPart? engine, Exhaust? burning, double time, double seconds)
        {
            if (engine == null || !(burning is Exhaust exhaust))
            {
                PutOut();
                return;
            }
            int engines = engine.Spec.Engine!.Engines;
            double across = engine.Spec.Diameter, width = across * (engines == 1 ? 0.6 : 0.24);
            // Thin air lets the flame spread out and fade.
            double air = Math.Pow(Math.Min(exhaust.Air, 1), 0.3), brightest = 0;
            for (int i = 0; i < _flames.Length; i++)
            {
                _burning[i] = i < exhaust.Lit ? Math.Min(_burning[i] + seconds / LightsIn, 1) : Math.Max(_burning[i] - seconds / DiesIn, 0);
                _flames[i].gameObject.SetActive(_burning[i] > 0);
                brightest = Math.Max(brightest, _burning[i]);
                if (_burning[i] == 0) continue;
                // The first is in the middle, with the rest in a ring round it.
                double turn = 2 * Math.PI * i / Math.Max(engines - 1, 1), away = i == 0 ? 0 : across * 0.33;
                _flames[i].transform.localPosition = ToUnity.Vector(new Vec3d(Math.Cos(turn) * away, engine.Bottom, Math.Sin(turn) * away));
                double throttle = exhaust.Lit > 0 ? exhaust.Throttle : engine.Spec.Engine.MinThrottle;
                double length = Lengths * across * Math.Sqrt(throttle) * (engine.Spec.Engine.Solid ? 1.5 : engines == 1 || exhaust.Lit <= 1 ? 0.7 : 1);
                double glow = i > 0 ? 0 : across * (exhaust.Lit > 1 ? 3 : 1.8);
                _block.SetVector(Shape, new Vector4((float)width, (float)length, (float)air, (float)glow));
                // The seconds start again now and then, because a 32-bit clock gets coarse.
                _block.SetVector(Look, new Vector4((float)_burning[i], (float)(time % 100), i * 1.7f, 0));
                _flames[i].SetPropertyBlock(_block);
            }
            if (_light == null) return;
            _light.enabled = brightest > 0;
            _light.range = (float)Math.Max(90, across * 25);
            _light.intensity = (float)(brightest * Math.Max(exhaust.Power, 0.3) * LightPower);
            _light.transform.localPosition = ToUnity.Vector(new Vec3d(0, engine.Bottom - across * 2.5, 0));
        }
    }
}
