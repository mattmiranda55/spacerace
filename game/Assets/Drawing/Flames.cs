using System;
using System.Linq;
using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>The flames of one rocket's engines, and the light they throw on it and the ground.</summary>
    public sealed class Flames
    {
        private const double LightsIn = 0.12, DiesIn = 0.2;
        /// <summary>Seconds a chamber takes to get most of the way to another pressure, and how much longer the slowest engine takes.</summary>
        private const double BuildsIn = 0.35, Slowest = 0.5;
        /// <summary>Length at full throttle on the ground, in widths of the bell, and how much longer it gets in space.</summary>
        private const double Lengths = 26, Stretches = 0.8;
        /// <summary>How much of a solid booster's diamonds its soot hides.</summary>
        private const double Soot = 0.75;
        private const double LightPower = 60;
        /// <summary>For exhaust that leaves a hot staging ring: seconds to swell and to fade, and how far out and down it goes, in engine widths.</summary>
        private const double SwellsIn = 0.5, ThinsIn = 0.35, SwellsTo = 3.8, TrailsTo = 10;
        private const int Streaks = 12;
        private static readonly int Shape = Shader.PropertyToID("_Shape"), Look = Shader.PropertyToID("_Look"), Ring = Shader.PropertyToID("_Ring"), Shocks = Shader.PropertyToID("_Shocks"), Bend = Shader.PropertyToID("_Bend");

        private readonly MeshRenderer[] _flames;
        private EngineSpec? _placed;
        /// <summary>Where each engine stands, for clusters whose rings are written out.</summary>
        private (double x, double z)[]? _places;
        /// <summary>Frames left to draw one of each far too small to see. The graphics chip takes a fifth of a second the first time, which would freeze the game as the engines light.</summary>
        private int _toWarm = 3;
        private readonly double[] _burning;
        /// <summary>The pressure in each engine's chamber, as a share of the most there is.</summary>
        private readonly double[] _pressure;
        private readonly Light? _light;
        /// <summary>What comes out of a hot staging ring, on rockets with one.</summary>
        private readonly MeshRenderer? _outward;
        private double _swollen;
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();

        /// <param name="shines">False for engines close to one whose light does for both.</param>
        /// <param name="ring">Whether it may burn inside a hot staging ring.</param>
        public Flames(Transform rocket, int most, Paints paints, bool shines = true, bool ring = false)
        {
            _flames = new MeshRenderer[most];
            _burning = new double[most];
            _pressure = new double[most];
            for (int i = 0; i < most; i++) _flames[i] = Shapes.AddStream(rocket, paints.Stream);
            if (ring) _outward = Shapes.AddFlame(rocket, paints.Flame);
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
            Array.Clear(_pressure, 0, _pressure.Length);
            foreach (MeshRenderer flame in _flames) flame.gameObject.SetActive(false);
            _swollen = 0;
            if (_outward != null) _outward.gameObject.SetActive(false);
            if (_light != null) _light.enabled = false;
            if (_toWarm <= 0) return;
            _toWarm--;
            Warm(_flames[0]);
            if (_outward != null) Warm(_outward);
        }

        private void Warm(MeshRenderer flame)
        {
            _block.SetVector(Shape, new Vector4(0.001f, 0.001f, 1, 0.001f));
            _block.SetVector(Look, Vector4.zero);
            _block.SetVector(Ring, new Vector4(0.001f, 0.001f, Streaks, 0));
            _block.SetVector(Shocks, Vector4.one);
            flame.SetPropertyBlock(_block);
            flame.gameObject.SetActive(true);
        }

        /// <param name="engine">Null for a stage without one.</param>
        /// <param name="bells">Its bells, which the exhaust swings with, or null if they're fixed.</param>
        /// <param name="burning">Null to leave the flames out.</param>
        /// <param name="inRing">Its exhaust hits the shield of a hot staging ring and leaves sideways.</param>
        public void Show(Rocket.PlacedPart? engine, Engines? bells, Exhaust? burning, double time, double seconds, bool inRing = false)
        {
            if (engine == null || !(burning is Exhaust exhaust))
            {
                PutOut();
                return;
            }
            int engines = engine.Spec.Engine!.Engines;
            double across = engine.Spec.Diameter, width = engine.Spec.Engine.Rings != null ? engine.Spec.Engine.Mouth * 2 : across * (engines == 1 ? 0.6 : 0.24);
            if (_placed != engine.Spec.Engine)
            {
                // The old engines' last flames go with the stage they're on.
                Array.Clear(_burning, 0, _burning.Length);
                Array.Clear(_pressure, 0, _pressure.Length);
                FindPlaces(engine.Spec.Engine);
            }
            // Gas goes straight on the way its bell pointed when it left, so far from a bell that's turning the exhaust is a little
            // behind: sideways by the turning speed times the distance squared over the speed of the gas.
            Quaternion turned = bells?.Turned ?? Quaternion.identity;
            double gas = engine.Spec.Engine.Isp(exhaust.Air * 101_325) * Constants.StandardGravity;
            Vector4 bend = bells == null || inRing ? Vector4.zero : (Vector4)ToUnity.Vector(bells.Speed * (width / gas));
            var joint = new Vector3(0, (float)(engine.Bottom + engine.Spec.Engine.Joint), 0);
            // Thin air lets the flame spread out and fade.
            double air = Math.Pow(Math.Min(exhaust.Air, 1), 0.3), brightest = 0;
            if (_outward != null) ShowOutward(_outward, across, engine.Bottom, exhaust, air, time, inRing ? seconds / SwellsIn : -seconds / ThinsIn);
            for (int i = 0; i < _flames.Length; i++)
            {
                _burning[i] = i < exhaust.Lit ? Math.Min(_burning[i] + seconds / LightsIn, 1) : Math.Max(_burning[i] - seconds / DiesIn, 0);
                // No two engines are quite alike.
                double odd = i * 0.618 % 1, goal = i < exhaust.Lit ? exhaust.Throttle * (0.97 + 0.06 * odd) : 0;
                _pressure[i] += (goal - _pressure[i]) * (1 - Math.Exp(-seconds / (BuildsIn * (1 + Slowest * odd))));
                _flames[i].gameObject.SetActive(_burning[i] > 0);
                brightest = Math.Max(brightest, _burning[i]);
                if (_burning[i] == 0) continue;
                // The first is in the middle, with the rest in a ring round it.
                double turn = 2 * Math.PI * i / Math.Max(engines - 1, 1), away = i == 0 ? 0 : across * 0.33;
                var (x, z) = _places != null ? _places[i] : (Math.Cos(turn) * away, Math.Sin(turn) * away);
                Vector3 hangs = joint + ToUnity.Vector(new Vec3d(x, 0, z)), mouth = Vector3.up * (float)(engine.Spec.Engine.MouthUp - engine.Spec.Engine.Joint);
                _flames[i].transform.SetLocalPositionAndRotation(hangs + turned * mouth, turned);
                double length = Lengths * width * Math.Sqrt(Math.Max(_pressure[i], 0.1)) * (1 + Stretches * (1 - air));
                Plume plume = Plume.Of(engine.Spec.Engine, _pressure[i], exhaust.Air);
                double glow = i > 0 ? 0 : across * (exhaust.Lit > 1 ? 3 : 1.8);
                // Down to the shield and no further.
                _block.SetVector(Shape, inRing ? new Vector4((float)width, (float)across * 0.5f, 1, (float)across) : new Vector4((float)width, (float)length, (float)air, (float)glow));
                // The seconds start again now and then, because a 32-bit clock gets coarse.
                _block.SetVector(Look, new Vector4((float)_burning[i], (float)(time % 100), i * 1.7f, engine.Spec.Engine.Solid ? (float)Soot : 0));
                _block.SetVector(Shocks, new Vector4((float)plume.First, (float)plume.Apart, (float)plume.Clear, (float)plume.Spread));
                _block.SetVector(Bend, bend);
                _flames[i].SetPropertyBlock(_block);
            }
            if (_light == null) return;
            _light.enabled = brightest > 0;
            _light.range = (float)Math.Max(90, across * 25);
            _light.intensity = (float)(brightest * Math.Max(exhaust.Power, 0.3) * LightPower);
            _light.transform.localPosition = ToUnity.Vector(new Vec3d(0, engine.Bottom - across * (inRing ? 0.3 : 2.5), 0));
        }

        private void FindPlaces(EngineSpec engine)
        {
            _placed = engine;
            _places = engine.Rings == null ? null : Bell.Places(engine).ToArray();
        }

        private void ShowOutward(MeshRenderer flame, double across, double bottom, Exhaust exhaust, double air, double time, double more)
        {
            _swollen = Math.Clamp(_swollen + more, 0, 1);
            flame.gameObject.SetActive(_swollen > 0);
            if (_swollen == 0) return;
            double strong = Math.Sqrt(Math.Max(exhaust.Throttle, 0.3)) * (1 - 0.6 * air);
            flame.transform.localPosition = ToUnity.Vector(new Vec3d(0, bottom - across * 0.15, 0));
            _block.SetVector(Shape, new Vector4(0, (float)(TrailsTo * across * strong), (float)air, (float)(across * 2.5)));
            _block.SetVector(Look, new Vector4((float)_swollen, (float)(time % 100), 0, 0));
            _block.SetVector(Ring, new Vector4((float)(across * 0.47), (float)(SwellsTo * across * strong), Streaks, 0));
            flame.SetPropertyBlock(_block);
        }
    }
}
