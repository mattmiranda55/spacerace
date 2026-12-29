using System;
using SpaceRace.Flight;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceRace.Drawing
{
    /// <summary>One fireball and its smoke, worked out as a gas by the graphics chip while it goes on. Blast.compute says how.</summary>
    public sealed class Blast
    {
        private static readonly Vector3Int Cells = new Vector3Int(96, 128, 96), Few = new Vector3Int(24, 32, 24);
        /// <summary>One step of the gas takes the work of two pictures, so each is as quick to draw as the next.</summary>
        private const float Half = 1 / 60f, Step = 2 * Half;
        /// <summary>A slow computer lets the fire run slower, instead of getting slower and slower itself.</summary>
        private const int MostHalves = 2;
        private const int CoarseRounds = 40, FineRounds = 12;
        /// <summary>How many times its volume grows as it burns, the share of the glow it takes to, and the air it's blown away with, in m/s.</summary>
        private const float Swells = 30, BurnsFor = 0.2f, Wind = 3;
        /// <summary>In widths of the fireball: its box at first, and how much more it gets.</summary>
        private const float Room = 1.35f, MoreRoom = 1.9f;
        /// <summary>How many times as long as the glow the smoke stays, in the air and over a wreck, and the least of that in seconds.</summary>
        private const float Lingers = 4, LeastSmoke = 25, MostSmoke = 80, WreckBurns = 0.7f;
        private const float LightPower = 2_800;

        private static Texture3D? _lumps;

        private readonly ComputeShader _maths;
        private readonly MeshRenderer _cloud;
        private readonly Light _light;
        private readonly RenderTexture[] _speed = new RenderTexture[2], _gas = new RenderTexture[2], _pressure = new RenderTexture[2], _small = new RenderTexture[2], _lit = new RenderTexture[2];
        private readonly RenderTexture _swells, _smallSwells;
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        private readonly CelestialBody _body;
        private Vec3d _at, _drift;
        private double _slows;
        private float _wide, _lasts, _age, _due, _smokeFor;
        private bool _ground, _solves;
        /// <summary>How much of the cloud there is to see. In thin air it spreads out until there's next to nothing.</summary>
        private float _dense;
        private Vector3 _box;

        public Blast(CelestialBody body, Paints paints)
        {
            _body = body;
            _maths = paints.BlastMaths;
            Transform cloud = Shapes.Add(PrimitiveType.Cube, "Fireball", null!, Vector3.zero, Vector3.one, paints.Blast);
            _cloud = cloud.GetComponent<MeshRenderer>();
            _cloud.shadowCastingMode = ShadowCastingMode.Off;
            _light = new GameObject("Fireball light").AddComponent<Light>();
            _light.transform.SetParent(cloud, false);
            _light.type = LightType.Point;
            _light.shadows = LightShadows.None;
            for (int i = 0; i < 2; i++)
            {
                _speed[i] = Grid(Cells, RenderTextureFormat.ARGBHalf);
                _gas[i] = Grid(Cells, RenderTextureFormat.ARGBHalf);
                _pressure[i] = Grid(Cells, RenderTextureFormat.RFloat);
                _small[i] = Grid(Few, RenderTextureFormat.RFloat);
                _lit[i] = Grid(Few, RenderTextureFormat.ARGBHalf);
            }
            _swells = Grid(Cells, RenderTextureFormat.RFloat);
            _smallSwells = Grid(Few, RenderTextureFormat.RFloat);
            if (_lumps == null) _lumps = Lumps();
            Clear();
        }

        public bool Going { get; private set; }
        public Vec3d At => _at;
        public float Age => _age;
        /// <summary>How brightly it lights what's round it, up to 1.</summary>
        public float Glow { get; private set; }

        public void Clear()
        {
            Going = false;
            Glow = 0;
            _cloud.gameObject.SetActive(false);
        }

        /// <param name="at">In the frame that turns with the planet.</param>
        /// <param name="air">How thick the air is, next to the ground's.</param>
        /// <param name="along">Half of the line the propellant lies on, in Unity's axes for a frame with up as Y and north as Z.</param>
        /// <param name="speed">How fast it goes on, in the planet's frame.</param>
        /// <param name="ground">It's on the ground, which it burns on and spreads over.</param>
        /// <param name="sand">The ground is loose.</param>
        /// <param name="mark">Made from the crash. The shape of the fire comes from it.</param>
        public void Start(Vec3d at, Fireball size, double air, Vector3 along, Vec3d speed, bool ground, bool sand, ulong mark)
        {
            _own = new Vector3((float)Marks.Share(mark, 0), (float)Marks.Share(mark, 1), (float)Marks.Share(mark, 2));
            Going = true;
            _at = at;
            _drift = speed;
            // Air stops a cloud after a few of its own widths.
            _slows = 1.5 * size.Width / Math.Max(speed.Length, 1);
            _ground = ground;
            _solves = false;
            _dense = Mathf.Lerp(0.2f, 1, Mathf.Sqrt(Mathf.Clamp01((float)air) * 2));
            _wide = (float)size.Width;
            _lasts = (float)size.Lasts;
            _age = _due = 0;
            _smokeFor = Mathf.Clamp(_lasts * Lingers, LeastSmoke, MostSmoke) * (ground ? 1 : 0.6f) * _dense;
            along = Vector3.ClampMagnitude(along, 0.35f * _wide);
            // A round end and a straight middle with the volume that swells to the size it should get.
            double volume = Math.PI / 6 * Math.Pow(_wide, 3) / Swells * (ground ? 0.6 : 1), radius = 0.02 * _wide, line = 2 * along.magnitude;
            while (Math.PI * radius * radius * (line + 4 / 3.0 * radius) < volume) radius *= 1.02;

            _box = BoxAt(0);
            _maths.SetVector("_Fuel", new Vector4((float)radius, Mathf.Log(Swells), _lasts * BurnsFor, 0));
            _maths.SetVector("_Along", along);
            _maths.SetFloat("_Dusty", sand ? 1 : 0);
            Common();
            int start = _maths.FindKernel("Start");
            _maths.SetTexture(start, "_GasTo", _gas[0]);
            _maths.SetTexture(start, "_SpeedTo", _speed[0]);
            Run(start, Cells);
            foreach (RenderTexture grid in new[] { _pressure[0], _small[0], _lit[0] }) Empty(grid);
            _fuel = new Vector4((float)radius, Mathf.Log(Swells), _lasts * BurnsFor, 0);
            _along = along;
            _sand = sand;
        }

        private Vector4 _fuel;
        private Vector3 _along;
        private bool _sand;
        /// <summary>Where in the lumps this one's own are.</summary>
        private Vector3 _own;

        /// <param name="sun">The way to the sun, in Unity's world.</param>
        public void Advance(double seconds, Vector3 sun, Quaternion turned)
        {
            if (!Going) return;
            _at += _drift * (_slows * (1 - Math.Exp(-seconds / _slows)));
            _drift *= Math.Exp(-seconds / _slows);
            _due = Mathf.Min(_due + (float)seconds, MostHalves * Half);
            while (_due >= Half)
            {
                _due -= Half;
                _age += Half;
                if (_solves) Solve(Quaternion.Inverse(turned) * sun);
                else Move();
                _solves = !_solves;
            }
            if (_age > _smokeFor) Clear();
        }

        private Vector3 BoxAt(float age)
        {
            float across = _wide * (Room + MoreRoom * (1 - Mathf.Exp(-age / (1.6f * _lasts))));
            return new Vector3(across, across * Cells.y / Cells.x, across);
        }

        private void Common()
        {
            _maths.SetInts("_Size", Cells.x, Cells.y, Cells.z);
            _maths.SetInts("_SmallSize", Few.x, Few.y, Few.z);
            _maths.SetVector("_Box", _box);
            _maths.SetFloat("_Floor", _ground ? 1 : 0);
            _maths.SetFloat("_Step", Step);
            _maths.SetFloat("_Clock", _age);
            _maths.SetFloat("_Lasts", _lasts);
            _maths.SetFloat("_Wide", _wide);
            _maths.SetFloat("_Gravity", 9.8f);
            _maths.SetVector("_Wind", new Vector3(Wind, 0, 0));
            _maths.SetFloat("_Thick", Thick);
            _maths.SetVector("_Own", _own);
        }

        private float Thick => 26 / _wide * _dense;

        /// <summary>The first half: the gas moves, burns and rises.</summary>
        private void Move()
        {
            Vector3 was = _box;
            _box = BoxAt(_age);
            Common();
            _maths.SetVector("_BoxWas", was);
            float left = Mathf.Clamp01(1 - _age / (_smokeFor * WreckBurns));
            _maths.SetVector("_Fuel", new Vector4(_fuel.x, _fuel.y, _fuel.z, _ground ? Mathf.Sqrt(left) * Mathf.Clamp01(_age / _lasts) : 0));
            _maths.SetVector("_Along", _along);
            _maths.SetFloat("_Dusty", _sand ? 1 : 0);
            int move = Kernel("Move");
            _maths.SetTexture(move, "_Speed", _speed[0]);
            _maths.SetTexture(move, "_Gas", _gas[0]);
            _maths.SetTexture(move, "_SpeedTo", _speed[1]);
            _maths.SetTexture(move, "_GasTo", _gas[1]);
            Run(move, Cells);
            Swap(_speed);
            Swap(_gas);

            int push = Kernel("Push");
            _maths.SetTexture(push, "_Speed", _speed[0]);
            _maths.SetTexture(push, "_Gas", _gas[0]);
            _maths.SetTexture(push, "_SpeedTo", _speed[1]);
            Run(push, Cells);
            Swap(_speed);

            int spread = Kernel("Spread");
            _maths.SetTexture(spread, "_Speed", _speed[0]);
            _maths.SetTexture(spread, "_SwellsTo", _swells);
            Run(spread, Cells);

            int coarse = Kernel("Coarse");
            _maths.SetTexture(coarse, "_Swells", _swells);
            _maths.SetTexture(coarse, "_SwellsTo", _smallSwells);
            Run(coarse, Few);
            Rounds("CoarseSolve", _small, _smallSwells, Few, CoarseRounds);
        }

        /// <summary>The second: it pushes itself apart where it's squeezed, and is lit.</summary>
        private void Solve(Vector3 sun)
        {
            Common();
            _maths.SetVector("_Sunward", sun);
            int fine = Kernel("Fine");
            _maths.SetTexture(fine, "_Pressure", _small[0]);
            _maths.SetTexture(fine, "_PressureTo", _pressure[0]);
            Run(fine, Cells);
            Rounds("Solve", _pressure, _swells, Cells, FineRounds);

            int settle = Kernel("Settle");
            _maths.SetTexture(settle, "_Speed", _speed[0]);
            _maths.SetTexture(settle, "_Pressure", _pressure[0]);
            _maths.SetTexture(settle, "_SpeedTo", _speed[1]);
            Run(settle, Cells);
            Swap(_speed);

            int shade = Kernel("Shade");
            for (int i = 0; i < 2; i++)
            {
                _maths.SetTexture(shade, "_Gas", _gas[0]);
                _maths.SetTexture(shade, "_LitWas", _lit[0]);
                _maths.SetTexture(shade, "_LitTo", _lit[1]);
                Run(shade, Few);
                Swap(_lit);
            }
        }

        private int Kernel(string name)
        {
            int kernel = _maths.FindKernel(name);
            if (name == "Move") _maths.SetTexture(kernel, "_Lumps", _lumps!);
            return kernel;
        }

        private void Rounds(string name, RenderTexture[] pressure, RenderTexture swells, Vector3Int size, int rounds)
        {
            int kernel = Kernel(name);
            for (int i = 0; i < rounds; i++)
            {
                _maths.SetTexture(kernel, "_Swells", swells);
                _maths.SetTexture(kernel, "_Pressure", pressure[0]);
                _maths.SetTexture(kernel, "_PressureTo", pressure[1]);
                Run(kernel, size);
                Swap(pressure);
            }
        }

        private void Run(int kernel, Vector3Int size)
        {
            if (kernel == 0) _maths.SetTexture(kernel, "_Lumps", _lumps!);
            _maths.Dispatch(kernel, size.x / 4, size.y / 4, size.z / 4);
        }

        private static void Swap(RenderTexture[] two) => (two[0], two[1]) = (two[1], two[0]);

        /// <param name="where">In Unity's world.</param>
        /// <param name="turned">From up as Y and north as Z to Unity's world.</param>
        public void Draw(Vector3 where, Quaternion turned)
        {
            _cloud.gameObject.SetActive(Going);
            if (!Going) return;
            _cloud.transform.SetPositionAndRotation(where + turned * Vector3.up * (_ground ? _box.y / 2 : 0), turned);
            _cloud.transform.localScale = _box;
            float whole = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(_smokeFor * 0.55f, _smokeFor, _age));
            _block.SetTexture("_Gas", _gas[0]);
            _block.SetTexture("_Lit", _lit[0]);
            _block.SetTexture("_Lumps", _lumps!);
            _block.SetVector("_Own", _own);
            _block.SetVector("_Size2", new Vector4(_box.x, _box.y, _box.z, Thick));
            _block.SetVector("_Look2", new Vector4(_age, whole, _wide, _lasts));
            _cloud.SetPropertyBlock(_block);

            // The first flash is much brighter than the fire after it.
            float flash = Mathf.Exp(-_age / (0.05f * _lasts)), fire = Mathf.Exp(-_age / (0.45f * _lasts)), wreck = _ground ? 0.03f * whole * (0.8f + 0.4f * Mathf.PerlinNoise(_age * 7, 0)) : 0;
            Glow = Mathf.Clamp01(flash + 0.55f * fire + wreck);
            _light.enabled = Glow > 0.005f;
            _light.transform.position = where + turned * Vector3.up * (_wide * (_ground ? 0.3f + 0.25f * Mathf.Clamp01(_age / _lasts) : 0));
            _light.color = Color.Lerp(new Color(1, 0.66f, 0.27f), new Color(1, 0.88f, 0.68f), flash);
            _light.range = _wide * 7;
            _light.intensity = LightPower * Glow * _wide * _wide / 2_500;
        }

        private static RenderTexture Grid(Vector3Int size, RenderTextureFormat format)
        {
            var grid = new RenderTexture(size.x, size.y, 0, format, RenderTextureReadWrite.Linear)
            {
                dimension = TextureDimension.Tex3D, volumeDepth = size.z, enableRandomWrite = true, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, useMipMap = false,
            };
            grid.Create();
            return grid;
        }

        private static void Empty(RenderTexture grid)
        {
            RenderTexture was = RenderTexture.active;
            Graphics.SetRenderTarget(grid, 0, CubemapFace.Unknown, -1);
            GL.Clear(false, true, Color.clear);
            RenderTexture.active = was;
        }

        /// <summary>Soft lumps of four sizes that repeat without a seam.</summary>
        private static Texture3D Lumps()
        {
            const int size = 64;
            var some = new System.Random(11);
            var sum = new float[size * size * size];
            foreach (var (across, strong) in new[] { (4, 0.5f), (8, 0.27f), (16, 0.15f), (32, 0.08f) })
            {
                var spots = new float[across * across * across];
                for (int i = 0; i < spots.Length; i++) spots[i] = (float)some.NextDouble();
                float each = across / (float)size;
                for (int i = 0; i < sum.Length; i++)
                {
                    float x = i % size * each, y = i / size % size * each, z = i / size / size * each;
                    int a = (int)x, b = (int)y, c = (int)z;
                    float u = Smooth(x - a), v = Smooth(y - b), w = Smooth(z - c);
                    float Spot(int p, int q, int r) => spots[p % across + across * (q % across + across * (r % across))];
                    float Row(int q, int r) => Spot(a, q, r) + (Spot(a + 1, q, r) - Spot(a, q, r)) * u;
                    float near = Row(b, c) + (Row(b + 1, c) - Row(b, c)) * v, far = Row(b, c + 1) + (Row(b + 1, c + 1) - Row(b, c + 1)) * v;
                    sum[i] += strong * (near + (far - near) * w);
                }
            }
            var bytes = new byte[sum.Length];
            // Averages crowd round a half, so they're pulled apart.
            for (int i = 0; i < bytes.Length; i++) bytes[i] = (byte)(255 * Mathf.Clamp01((sum[i] - 0.5f) * 1.7f + 0.5f));
            var lumps = new Texture3D(size, size, size, TextureFormat.R8, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, name = "Lumps" };
            lumps.SetPixelData(bytes, 0);
            lumps.Apply(false, true);
            return lumps;

            static float Smooth(float t) => t * t * (3 - 2 * t);
        }
    }
}
