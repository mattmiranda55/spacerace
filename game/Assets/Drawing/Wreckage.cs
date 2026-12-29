using System;
using System.Collections.Generic;
using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>What's thrown out of a blast: torn sheets of the hull in its own paint, and bells and fins that came off whole. Some burn on the way and trail smoke.</summary>
    public sealed class Wreckage
    {
        private const int Sheets = 64, Shapes = 8, Whole = 16, Burning = 14;
        /// <summary>In m/s for a fireball of 50 m, and it goes with the square root of that. Most pieces get much less.</summary>
        private const double ThrownAt = 42;
        private const double Bounces = 0.28, SlidesOn = 0.55, TrailEvery = 1 / 14.0, BurnsFor = 5;
        /// <summary>They're gone after this many seconds.</summary>
        private const double Lasts = 90;
        /// <summary>The weight over drag area of the biggest pieces of something that broke up high, in kg/m^2. They fall on the way the flight says, so the camera stays with them.</summary>
        private const float Heavy = 300;
        /// <summary>How long a trail glows behind a piece, in seconds, and the longest.</summary>
        private const double Glows = 0.035;
        private const float LongestTrail = 110;
        /// <summary>A thing this small next to the rocket's width can come off whole.</summary>
        private const float Smallest = 0.06f, Largest = 1.1f;

        private sealed class Piece
        {
            public Transform Thing = null!;
            /// <summary>In the frame that turns with the planet.</summary>
            public Vec3d At, Speed;
            public Vector3 Axis;
            public Quaternion Turn;
            /// <summary>Degrees a second, meters from its middle to the ground when it lies, and weight over drag area in kg/m^2.</summary>
            public float Spin, Thick, Weight;
            public double Due, Age;
            /// <summary>How brightly it burns from the speed it still has, up to 1.</summary>
            public float Hot;
            public bool Burns, Lies;
        }

        private readonly CelestialBody _body;
        private readonly Smoke _smoke;
        private readonly List<Piece> _pieces = new List<Piece>();
        /// <summary>Started again from each crash's own number, so the same crash throws the same pieces the same way.</summary>
        private System.Random _random = new System.Random(0);
        /// <summary>What the pieces can fall into.</summary>
        public IReadOnlyList<Crater> Craters = Array.Empty<Crater>();
        private static Mesh[]? _shapes;
        private readonly Streaks _streaks;

        public Wreckage(CelestialBody body, Smoke smoke, Paints paints)
        {
            _streaks = new Streaks(paints);
            _body = body;
            _smoke = smoke;
        }

        public void Clear()
        {
            foreach (Piece piece in _pieces) UnityEngine.Object.Destroy(piece.Thing.gameObject);
            _pieces.Clear();
        }

        /// <param name="rocket">What broke, still drawn where it was. Its own parts and paints are used.</param>
        /// <param name="foot">Where the model's own zero is, in the planet's frame.</param>
        /// <param name="at">The middle of it, and the way its nose points, in the planet's frame.</param>
        /// <param name="speed">In the planet's frame.</param>
        /// <param name="ground">From the planet's frame to Unity's world.</param>
        /// <param name="mark">Made from the crash.</param>
        public void Throw(Transform rocket, Vec3d foot, Vec3d at, Vec3d nose, double tall, double wide, Vec3d speed, double fireball, Quaternion ground, ulong mark)
        {
            Clear();
            _random = new System.Random((int)mark);
            _shapes ??= Torn();
            double hard = ThrownAt * Math.Sqrt(fireball / 50);
            Vec3d up = CelestialBody.Up(at);
            bool high = speed.Length > Reentry.SafeSpeed;
            Quaternion back = Quaternion.Inverse(ground);
            var paints = new List<Material>();
            var small = new List<(MeshRenderer part, float size)>();
            foreach (MeshRenderer part in rocket.GetComponentsInChildren<MeshRenderer>(false))
            {
                Material? paint = part.sharedMaterial;
                if (paint == null || paint.shader.name != "Space Race/Surface" || !part.enabled || !part.TryGetComponent(out MeshFilter shape) || shape.sharedMesh == null) continue;
                float size = part.bounds.size.magnitude;
                if (size > wide * Largest) paints.AddRange(part.sharedMaterials);
                else if (size > wide * Smallest) small.Add((part, size));
            }
            paints.RemoveAll(paint => paint == null || paint.shader.name != "Space Race/Surface");
            small.Sort((a, b) => b.size.CompareTo(a.size));
            for (int i = 0; i < Math.Min(small.Count, Whole); i++)
            {
                MeshRenderer part = small[i].part;
                var thing = new GameObject("Piece").transform;
                var copy = new GameObject(part.name, typeof(MeshFilter), typeof(MeshRenderer));
                copy.GetComponent<MeshFilter>().sharedMesh = part.GetComponent<MeshFilter>().sharedMesh;
                copy.GetComponent<MeshRenderer>().sharedMaterials = part.sharedMaterials;
                Vector3 middle = part.bounds.center;
                copy.transform.SetParent(thing, false);
                copy.transform.SetPositionAndRotation(part.transform.position - middle, part.transform.rotation);
                copy.transform.localScale = part.transform.lossyScale;
                Scorch.Char(copy.GetComponent<MeshRenderer>(), 0.8f, small[i].size / 2, Pattern());
                Fly(thing, foot + ToUnity.Back(back * (middle - rocket.position)), small[i].size * 0.3f, 220);
            }
            for (int i = 0; i < Sheets && paints.Count > 0; i++)
            {
                float size = (float)(wide * Between(0.05, 0.16) * (i % 9 == 0 ? 2.2 : 1));
                var thing = new GameObject("Piece", typeof(MeshFilter), typeof(MeshRenderer));
                thing.GetComponent<MeshFilter>().sharedMesh = _shapes[i % Shapes];
                var paint = thing.GetComponent<MeshRenderer>();
                paint.sharedMaterial = paints[_random.Next(paints.Count)];
                thing.transform.localScale = new Vector3(size, size, size * (float)Between(0.6, 1.5));
                Scorch.Char(paint, (float)Between(0.55, 1), 1, Pattern());
                Fly(thing.transform, at + nose * Between(-0.5, 0.5) * tall, size * 0.12f, high && i % 9 == 0 ? Heavy : 60);
            }

            void Fly(Transform thing, Vec3d from, float thick, float weight)
            {
                Vec3d way = Vec3d.Zero;
                while (way.LengthSquared < 0.01 || way.LengthSquared > 1) way = new Vec3d(Between(-1, 1), Between(-1, 1), Between(-1, 1));
                way = way.Normalized;
                // On the ground, half would go into it, so that half is thrown up.
                double height = Vec3d.Dot(way, up);
                if (height < 0 && _body.Altitude(from) < fireball) way -= up * (1.6 * height);
                double fast = hard * Math.Pow(_random.NextDouble(), 1.6) + hard * 0.12;
                _pieces.Add(new Piece
                {
                    Thing = thing, At = from + way * (wide * 0.5), Speed = speed + way * fast + up * (hard * 0.2 * _random.NextDouble()), Axis = Way(), Turn = Quaternion.AngleAxis((float)Between(0, 360), Way()),
                    Spin = (float)Between(60, 420), Thick = thick, Weight = weight * (float)Between(0.6, 2), Burns = _pieces.Count % 5 == 0 && _pieces.Count / 5 < Burning,
                });
            }
        }

        /// <summary>A few tiles come off together and burn away behind it.</summary>
        /// <param name="at">In the planet's frame, like the way out from there and the speed.</param>
        public void Shed(Material paint, Vec3d at, Vec3d way, Vec3d speed, double size, ulong mark)
        {
            _random = new System.Random((int)mark);
            _shapes ??= Torn();
            for (int i = 0; i < 5; i++)
            {
                float big = (float)(size * Between(0.2, 0.55));
                var thing = new GameObject("Piece", typeof(MeshFilter), typeof(MeshRenderer));
                thing.GetComponent<MeshFilter>().sharedMesh = _shapes[i % Shapes];
                thing.GetComponent<MeshRenderer>().sharedMaterial = paint;
                thing.transform.localScale = new Vector3(big, big, big);
                Scorch.Char(thing.GetComponent<MeshRenderer>(), 1, 1, Pattern());
                Vec3d aside = new Vec3d(Between(-1, 1), Between(-1, 1), Between(-1, 1));
                _pieces.Add(new Piece
                {
                    Thing = thing.transform, At = at + way * 0.3 + aside * size, Speed = speed + way * Between(3, 14) + aside * 4, Axis = Way(), Turn = Quaternion.AngleAxis((float)Between(0, 360), Way()),
                    Spin = (float)Between(300, 900), Thick = big * 0.3f, Weight = (float)Between(12, 40),
                });
            }
        }

        public void Advance(double seconds)
        {
            if (_pieces.Count == 0 || seconds <= 0) return;
            for (int i = _pieces.Count - 1; i >= 0; i--)
            {
                Piece piece = _pieces[i];
                if ((piece.Age += seconds) > Lasts)
                {
                    UnityEngine.Object.Destroy(piece.Thing.gameObject);
                    _pieces.RemoveAt(i);
                    continue;
                }
                if (piece.Lies) continue;
                Vec3d up = CelestialBody.Up(piece.At);
                double density = _body.Air.Density(_body.Altitude(piece.At));
                piece.Speed = piece.Speed / (1 + piece.Speed.Length * density / (2 * piece.Weight) * seconds) - up * (Constants.StandardGravity * seconds);
                piece.At += piece.Speed * seconds;
                piece.Turn = Quaternion.AngleAxis(piece.Spin * (float)seconds, piece.Axis) * piece.Turn;
                piece.Hot = piece.Speed.Length > Reentry.SafeSpeed ? (float)Reentry.Of(_body, density, piece.Speed.Length, 1).Glow : 0;
                if (piece.Burns && piece.Age < BurnsFor && piece.Speed.Length < Reentry.SafeSpeed)
                    for (piece.Due += seconds; piece.Due >= TrailEvery; piece.Due -= TrailEvery) _smoke.Soot(piece.At, piece.Speed, 0.5 + Math.Min(piece.Thick * 2, 0.9), 1 - piece.Age / BurnsFor);

                double low = _body.Altitude(piece.At) - LaunchPad.GroundUnder(_body, piece.At, 0) - piece.Thick;
                if (low < 60) foreach (Crater crater in Craters) low -= crater.HeightAt(piece.At);
                if (low > 0) continue;
                if (_body.SiteUnder(piece.At, 0).InSea)
                {
                    _smoke.Plunge(piece.At, piece.Thick * 3, 0, 14);
                    UnityEngine.Object.Destroy(piece.Thing.gameObject);
                    _pieces.RemoveAt(i);
                    continue;
                }
                piece.At -= up * low;
                double falls = -Vec3d.Dot(piece.Speed, up);
                piece.Speed = piece.Speed.Without(up) * SlidesOn + up * (Math.Max(falls, 0) * Bounces);
                piece.Spin *= 0.55f;
                if (piece.Speed.Length > 1.2) continue;
                // It ends up on a flat side.
                piece.Lies = true;
                Vector3 flat = piece.Turn * Vector3.up, stands = ToUnity.Vector(up);
                piece.Turn = Quaternion.FromToRotation(flat, Vector3.Dot(flat, stands) < 0 ? -stands : stands) * piece.Turn;
            }
        }

        /// <param name="eye">The camera, in the planet's frame.</param>
        public void Draw(Vec3d eye, Quaternion ground)
        {
            foreach (Piece piece in _pieces)
            {
                Vector3 at = ground * ToUnity.Position(piece.At, eye);
                piece.Thing.SetPositionAndRotation(at, ground * piece.Turn);
                if (piece.Hot < 0.01f) continue;
                float big = Mathf.Clamp(piece.Thick * 6, 0.25f, 2.5f), flares = 0.75f + 0.25f * Mathf.Sin((float)piece.Age * piece.Spin * 0.1f);
                Vector3 behind = ground * ToUnity.Vector(piece.Speed * -Glows);
                _streaks.Add(at, Vector3.ClampMagnitude(behind, LongestTrail) * (Mathf.Clamp01(big / 1.6f) * piece.Hot), big, piece.Hot * flares, piece.Spin);
            }
            _streaks.Draw();
        }

        private Vector3 Pattern() => new Vector3((float)_random.NextDouble(), (float)_random.NextDouble(), (float)_random.NextDouble());

        /// <summary>Every way is as likely as the next.</summary>
        private Vector3 Way()
        {
            float up = (float)Between(-1, 1), turn = (float)Between(0, 2 * Math.PI), out1 = Mathf.Sqrt(1 - up * up);
            return new Vector3(out1 * Mathf.Cos(turn), up, out1 * Mathf.Sin(turn));
        }

        private double Between(double least, double most) => least + (most - least) * _random.NextDouble();

        /// <summary>Bent plates with ragged edges, about 2 across and flat along Y.</summary>
        private static Mesh[] Torn()
        {
            var some = new System.Random(3);
            var shapes = new Mesh[Shapes];
            for (int s = 0; s < Shapes; s++)
            {
                const int across = 9;
                float bend = 0.15f + 0.6f * (float)some.NextDouble(), twist = (float)some.NextDouble() - 0.5f, from = (float)some.NextDouble() * 50;
                var points = new List<Vector3>();
                var corners = new List<int>();
                for (int side = 0; side < 2; side++)
                    for (int y = 0; y <= across; y++)
                        for (int x = 0; x <= across; x++)
                        {
                            float u = 2f * x / across - 1, v = 2f * y / across - 1;
                            // A square pulled in unevenly, so its edge is torn.
                            float turn = Mathf.Atan2(v, u), edge = Mathf.Max(Mathf.Abs(u), Mathf.Abs(v)), pulled = 1 - edge * edge * (0.1f + 0.75f * Mathf.PerlinNoise(from + Mathf.Cos(turn) * 2.1f, from + Mathf.Sin(turn) * 2.1f));
                            u *= pulled;
                            v *= pulled;
                            float crumpled = 0.28f * (Mathf.PerlinNoise(from + 9 + u * 1.7f, from + v * 1.7f) - 0.5f) + 0.14f * (Mathf.PerlinNoise(from + u * 4.5f, from + 7 + v * 4.5f) - 0.5f);
                            points.Add(new Vector3(u, -bend * u * u + twist * u * v + crumpled + (side == 0 ? 0.012f : -0.012f), v));
                        }
                int row = across + 1, back = row * row;
                for (int y = 0; y < across; y++)
                    for (int x = 0; x < across; x++)
                    {
                        int a = y * row + x, b = a + 1, c = a + row, d = c + 1;
                        corners.AddRange(new[] { a, c, b, b, c, d, back + a, back + b, back + c, back + b, back + d, back + c });
                    }
                var mesh = new Mesh { name = "Torn sheet" };
                mesh.SetVertices(points);
                mesh.SetTriangles(corners, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                shapes[s] = mesh;
            }
            return shapes;
        }
    }
}
