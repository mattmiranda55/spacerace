using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using SpaceRace.Flight;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceRace.Drawing
{
    /// <summary>
    /// The craters of this flight. On the launch site they're cut into the site's own sand, and anything hard that lay there breaks off. The ground under a building stays, and so does the building. Anywhere else the round ground
    /// leaves room for a patch with the hole in it. Each is made once, away from the main thread, and then costs no more than the ground did. Crater.hlsl colors them.
    /// </summary>
    public sealed class CraterModel
    {
        /// <summary>The same as in Crater.hlsl.</summary>
        private const int Most = 4;
        private static readonly string[] Soft = { "Dunes", "Dunes near" }, Hard = { "Landing pad", "Landing pad 2", "Pad", "Pines", "Sand fence", "People" },
            Kept = { "Buildings", "Lighthouse", "Water tanks", "Water stacks", "Tower" };
        /// <summary>How many pieces of ground there are from a crater's middle to where it ends, and the smallest, in meters.</summary>
        private const int Fine = 36;
        private const float Finest = 0.05f;
        /// <summary>The pieces that concrete breaks into, next to those.</summary>
        private const float Coarse = 2;
        /// <summary>What's higher than this doesn't stand on the ground right there, in meters.</summary>
        private const float KeptBelow = 4;
        private static readonly int Count = Shader.PropertyToID("_Craters"), From = Shader.PropertyToID("_CraterFrom"), Size = Shader.PropertyToID("_CraterSize"),
            Own = Shader.PropertyToID("_CraterOwn"), OnMap = Shader.PropertyToID("_CraterMap"), AcrossMap = Shader.PropertyToID("_CraterAcross"), Dug = Shader.PropertyToID("_Dug");

        /// <summary>A mesh of the site, read once.</summary>
        private sealed class Piece
        {
            public MeshFilter Filter = null!;
            public Mesh Whole = null!;
            public Material[] Paints = null!;
            public bool Soft;
            /// <summary>To the site's model, and how it turns.</summary>
            public Matrix4x4 ToSite, Back;
            public Shape Shape = null!;
            public Mesh? Left, Added;
            public GameObject? Extra;
        }

        private sealed class Shape
        {
            public List<Vector3> Points = new List<Vector3>(), Normals = new List<Vector3>();
            public List<Color> Colors = new List<Color>();
            public List<Vector2> Lit = new List<Vector2>();
            public List<int>[] Corners = Array.Empty<List<int>>();

            /// <summary>Adds a mix of three of another's points.</summary>
            public int Add(Shape of, int a, int b, int c, float u, float v)
            {
                float w = 1 - u - v;
                Points.Add(of.Points[a] * w + of.Points[b] * u + of.Points[c] * v);
                if (of.Normals.Count > 0) Normals.Add((of.Normals[a] * w + of.Normals[b] * u + of.Normals[c] * v).normalized);
                if (of.Colors.Count > 0) Colors.Add(of.Colors[a] * w + of.Colors[b] * u + of.Colors[c] * v);
                if (of.Lit.Count > 0) Lit.Add(of.Lit[a] * w + of.Lit[b] * u + of.Lit[c] * v);
                return Points.Count - 1;
            }

            public Mesh Made(string name)
            {
                var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
                mesh.SetVertices(Points);
                if (Normals.Count > 0) mesh.SetNormals(Normals);
                if (Colors.Count > 0) mesh.SetColors(Colors);
                if (Lit.Count > 0) mesh.SetUVs(0, Lit);
                mesh.subMeshCount = Corners.Length;
                for (int i = 0; i < Corners.Length; i++) mesh.SetTriangles(Corners[i], i);
                return mesh;
            }
        }

        /// <summary>A crater on the site's model.</summary>
        private readonly struct Here
        {
            public readonly Crater Crater;
            public readonly Vector2 At, Along, Across;
            public readonly float Reach;
            private readonly Room _room;

            public Here(Crater crater, Vector3 at, Vector3 along, Vector3 across, List<Vector3[]> kept)
            {
                Crater = crater; At = new Vector2(at.x, at.z); Along = new Vector2(along.x, along.z).normalized; Across = new Vector2(across.x, across.z).normalized;
                Reach = (float)(crater.HalfLong * Crater.Ends);
                _room = new Room(kept, At, Reach);
            }

            public float Height(float x, float z)
            {
                float left = _room.At(x, z);
                return left <= 0 ? 0 : left * (float)Crater.HeightAt(Vector2.Dot(new Vector2(x, z) - At, Along), Vector2.Dot(new Vector2(x, z) - At, Across));
            }

            public bool Breaks(float x, float z) => _room.At(x, z) > 0.3f && Crater.Breaks(Vector2.Dot(new Vector2(x, z) - At, Along), Vector2.Dot(new Vector2(x, z) - At, Across));
        }

        /// <summary>How much of a hole there's room for beside what's kept: 0 under a building, and 1 from a few meters away.</summary>
        private readonly struct Room
        {
            private const float Cell = 0.5f, Clear = 0.6f, Whole = 5;
            private readonly float[]? _away;
            private readonly int _side;
            private readonly Vector2 _corner;

            public Room(List<Vector3[]> kept, Vector2 middle, float reach)
            {
                float half = reach + Whole;
                _side = Mathf.CeilToInt(2 * half / Cell) + 1;
                _corner = middle - Vector2.one * half;
                _away = null;
                var taken = new bool[_side * _side];
                bool any = false;
                foreach (Vector3[] corners in kept)
                    for (int k = 0; k < corners.Length; k += 3)
                    {
                        Vector3 a = corners[k], b = corners[k + 1], c = corners[k + 2];
                        if (!Touches(a, b, c, middle, half * 1.5f)) continue;
                        int n = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max((a - b).magnitude, (b - c).magnitude, (c - a).magnitude) / Cell), 1, 200);
                        for (int i = 0; i <= n; i++)
                            for (int j = 0; j <= n - i; j++)
                            {
                                Vector3 at = a + (b - a) * (i / (float)n) + (c - a) * (j / (float)n);
                                int x = Mathf.RoundToInt((at.x - _corner.x) / Cell), z = Mathf.RoundToInt((at.z - _corner.y) / Cell);
                                if (x >= 0 && z >= 0 && x < _side && z < _side) any = taken[z * _side + x] = true;
                            }
                    }
                if (!any) return;
                // Twice over the grid, there and back, passing on the way to the nearest taken cell.
                var away = new float[taken.Length];
                for (int i = 0; i < taken.Length; i++) away[i] = taken[i] ? 0 : 1e6f;
                _away = away;
                int side = _side;
                const float slant = Cell * 1.4142f;
                for (int z = 0; z < _side; z++) for (int x = 0; x < _side; x++) Pass(x, z, -1);
                for (int z = _side - 1; z >= 0; z--) for (int x = _side - 1; x >= 0; x--) Pass(x, z, 1);
                void Pass(int x, int z, int way)
                {
                    From(x, z, x + way, z, Cell);
                    From(x, z, x, z + way, Cell);
                    From(x, z, x + way, z + way, slant);
                    From(x, z, x - way, z + way, slant);
                }
                void From(int x, int z, int nextX, int nextZ, float step)
                {
                    if (nextX < 0 || nextZ < 0 || nextX >= side || nextZ >= side) return;
                    away[z * side + x] = Mathf.Min(away[z * side + x], away[nextZ * side + nextX] + step);
                }
            }

            public float At(float x, float z)
            {
                if (_away == null) return 1;
                float across = Mathf.Clamp((x - _corner.x) / Cell, 0, _side - 1.001f), up = Mathf.Clamp((z - _corner.y) / Cell, 0, _side - 1.001f);
                int i = (int)across, j = (int)up, k = j * _side + i;
                float away = Mathf.Lerp(Mathf.Lerp(_away[k], _away[k + 1], across - i), Mathf.Lerp(_away[k + _side], _away[k + _side + 1], across - i), up - j);
                return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Clear, Whole, away));
            }
        }

        private readonly CelestialBody _body;
        /// <summary>The corners of everything that's kept and comes near the ground, on the site's model.</summary>
        private readonly List<Vector3[]> _kept = new List<Vector3[]>();
        private readonly GroundModel _ground;
        private readonly Transform _site;
        private readonly Matrix4x4 _toSite;
        private readonly GroundSite _home;
        private readonly List<Piece> _pieces = new List<Piece>();
        private readonly Material[] _paints = new Material[Most];
        private readonly GameObject?[] _patches = new GameObject?[Most];
        private readonly Material _planet;
        private List<Crater> _wanted = new List<Crater>(), _shown = new List<Crater>();
        private Task<Action>? _work;
        private readonly Matrix4x4[] _from = new Matrix4x4[Most];
        private readonly Vector4[] _size = new Vector4[Most], _own = new Vector4[Most], _map = new Vector4[Most], _across = new Vector4[Most];

        /// <param name="site">The site's model.</param>
        public CraterModel(CelestialBody body, GroundSite home, GroundModel ground, Transform site, Paints paints)
        {
            _body = body;
            _home = home;
            _ground = ground;
            _site = site;
            _planet = paints.Planet;
            _toSite = Matrix4x4.TRS(site.localPosition, site.localRotation, site.localScale).inverse;
            Shader.SetGlobalFloat(Count, 0);
        }

        /// <summary>Reads the site. It takes a moment, so it's done while everything else loads.</summary>
        private void Read()
        {
            foreach (string name in Soft.Concat(Hard))
            {
                Transform thing = _site.Find(name);
                if (thing == null || !thing.TryGetComponent(out MeshFilter filter)) continue;
                Mesh whole = filter.sharedMesh;
                var shape = new Shape { Corners = new List<int>[whole.subMeshCount] };
                whole.GetVertices(shape.Points);
                whole.GetNormals(shape.Normals);
                whole.GetColors(shape.Colors);
                whole.GetUVs(0, shape.Lit);
                for (int i = 0; i < whole.subMeshCount; i++) whole.GetTriangles(shape.Corners[i] = new List<int>(), i);
                Matrix4x4 to = _site.worldToLocalMatrix * thing.localToWorldMatrix;
                _pieces.Add(new Piece { Filter = filter, Whole = whole, Paints = thing.GetComponent<MeshRenderer>().sharedMaterials, Soft = Array.IndexOf(Soft, name) >= 0, ToSite = to, Back = to.inverse, Shape = shape });
            }
            foreach (string name in Kept)
            {
                Transform thing = _site.Find(name);
                if (thing == null || !thing.TryGetComponent(out MeshFilter filter)) continue;
                Matrix4x4 to = _site.worldToLocalMatrix * thing.localToWorldMatrix;
                Vector3[] points = Array.ConvertAll(filter.sharedMesh.vertices, to.MultiplyPoint3x4);
                var low = new List<Vector3>();
                int[] corners = filter.sharedMesh.triangles;
                for (int k = 0; k < corners.Length; k += 3)
                    if (Mathf.Min(points[corners[k]].y, points[corners[k + 1]].y, points[corners[k + 2]].y) < KeptBelow)
                        for (int i = 0; i < 3; i++) low.Add(points[corners[k + i]]);
                _kept.Add(low.ToArray());
            }
        }

        /// <summary>Makes whatever holes there are now. It's a few frames later that they show, which the fire hides.</summary>
        /// <param name="wait">Has them ready right away.</param>
        public void Show(IReadOnlyList<Crater> craters, bool wait = false)
        {
            if (_pieces.Count == 0) Read();
            if (_work == null && !Same(craters, _wanted))
            {
                _wanted = craters.Take(Most).ToList();
                if (_wanted.Count == 0) Whole();
                else
                {
                    List<Crater> now = _wanted;
                    _work = Task.Run(() => Make(now));
                }
            }
            if (_work == null || !wait && !_work.IsCompleted) return;
            Task<Action> done = _work;
            _work = null;
            // Something that went wrong in there comes out here.
            done.GetAwaiter().GetResult()();
        }

        private static bool Same(IReadOnlyList<Crater> one, List<Crater> other)
        {
            if (Math.Min(one.Count, Most) != other.Count) return false;
            for (int i = 0; i < other.Count; i++) if (one[i].Mark != other[i].Mark) return false;
            return true;
        }

        /// <summary>Everything is as it was before the first crash.</summary>
        private void Whole()
        {
            foreach (Piece piece in _pieces)
            {
                if (piece.Left == null) continue;
                piece.Filter.sharedMesh = piece.Whole;
                foreach (UnityEngine.Object? old in new UnityEngine.Object?[] { piece.Extra, piece.Left, piece.Added })
                    if (Application.isPlaying) UnityEngine.Object.Destroy(old);
                    else UnityEngine.Object.DestroyImmediate(old);
                piece.Left = piece.Added = null;
            }
            foreach (GameObject? patch in _patches) if (patch != null) patch.SetActive(false);
            _shown = new List<Crater>();
            Shader.SetGlobalFloat(Count, 0);
        }

        /// <summary>Works out the shapes, on any thread.</summary>
        /// <returns>What's left to do on the main one.</returns>
        private Action Make(List<Crater> craters)
        {
            Vec3d home = _body.PointAbove(_home, 0, 0);
            Quatd level = CelestialBody.Upright(home);
            Here[] here = craters.Select(crater => new Here(crater, _toSite.MultiplyPoint3x4(ToUnity.Vector(level.InverseRotate(crater.At - home))),
                _toSite.MultiplyVector(ToUnity.Vector(level.InverseRotate(crater.Along))), _toSite.MultiplyVector(ToUnity.Vector(level.InverseRotate(crater.Across))), _kept)).ToArray();
            // On the other side of the planet it isn't on the site, whatever its place says.
            here = here.Where(crater => (crater.Crater.At - home).Length < 2_000).ToArray();
            var cut = new List<(Piece piece, List<int>[] left, Shape added)>();
            if (here.Length > 0)
                foreach (Piece piece in _pieces)
                {
                    var (left, added) = Cut(piece, here);
                    if (added.Points.Count > 0 || left.Where((corners, i) => corners.Count < piece.Shape.Corners[i].Count).Any()) cut.Add((piece, left, added));
                }
            GroundModel.Patch[] patches = craters.Select(_ground.PatchFor).ToArray();

            return () =>
            {
                Whole();
                foreach (var (piece, left, added) in cut)
                {
                    piece.Left = UnityEngine.Object.Instantiate(piece.Whole);
                    for (int i = 0; i < left.Length; i++) piece.Left.SetTriangles(left[i], i);
                    piece.Filter.sharedMesh = piece.Left;
                    piece.Added = added.Made("Crater");
                    piece.Extra = new GameObject("Crater", typeof(MeshFilter), typeof(MeshRenderer));
                    piece.Extra.transform.SetParent(piece.Filter.transform, false);
                    piece.Extra.GetComponent<MeshFilter>().sharedMesh = piece.Added;
                    var (was, now) = (piece.Filter.GetComponent<MeshRenderer>(), piece.Extra.GetComponent<MeshRenderer>());
                    now.sharedMaterials = piece.Paints;
                    (now.shadowCastingMode, now.receiveShadows) = (was.shadowCastingMode, was.receiveShadows);
                }
                for (int i = 0; i < patches.Length; i++)
                {
                    if (_patches[i] == null)
                    {
                        _patches[i] = new GameObject("Crater on the planet", typeof(MeshFilter), typeof(MeshRenderer));
                        _patches[i]!.transform.SetParent(_ground.Root.parent, false);
                        _patches[i]!.GetComponent<MeshFilter>().sharedMesh = new Mesh { name = "Crater" };
                        _paints[i] = new Material(_planet);
                        _paints[i].SetFloat(Dug, i + 1);
                        var renderer = _patches[i]!.GetComponent<MeshRenderer>();
                        renderer.sharedMaterial = _paints[i];
                        renderer.shadowCastingMode = ShadowCastingMode.Off;
                    }
                    _patches[i]!.SetActive(true);
                    patches[i].Fill(_patches[i]!.GetComponent<MeshFilter>().sharedMesh);
                    (_map[i], _across[i]) = (patches[i].OnMap, patches[i].AcrossMap);
                    Crater crater = craters[i];
                    _size[i] = new Vector4((float)crater.HalfLong, (float)crater.HalfWide, (float)crater.Burnt, (float)crater.Skew);
                    _own[i] = new Vector4((float)Marks.Share(crater.Mark, 100), (float)Marks.Share(crater.Mark, 101), (float)Marks.Share(crater.Mark, 102), (float)crater.Depth);
                }
                _shown = craters;
            };
        }

        /// <summary>Takes the triangles that a crater touches out of a mesh, and makes new ones: sand sinks in, and hard things lose what lay there and are lifted by the rim.</summary>
        private static (List<int>[] left, Shape added) Cut(Piece piece, Here[] craters)
        {
            Shape from = piece.Shape;
            var added = new Shape { Corners = new List<int>[from.Corners.Length] };
            var left = new List<int>[from.Corners.Length];
            Vector3[] at = from.Points.Select(piece.ToSite.MultiplyPoint3x4).ToArray();
            for (int part = 0; part < from.Corners.Length; part++)
            {
                List<int> corners = from.Corners[part];
                left[part] = new List<int>(corners.Count);
                added.Corners[part] = new List<int>();
                for (int k = 0; k < corners.Count; k += 3)
                {
                    int a = corners[k], b = corners[k + 1], c = corners[k + 2];
                    float cell = float.MaxValue;
                    foreach (Here crater in craters)
                        if (Touches(at[a], at[b], at[c], crater.At, crater.Reach)) cell = Mathf.Min(cell, Mathf.Max(crater.Reach / Fine, Finest));
                    if (cell == float.MaxValue) left[part].AddRange(new[] { a, b, c });
                    else if (piece.Soft) Sink(piece, added, part, a, b, c, at, cell, craters);
                    else Break(piece, added, part, a, b, c, at, cell * Coarse, craters);
                }
            }
            return (left, added);
        }

        private static bool Touches(Vector3 a, Vector3 b, Vector3 c, Vector2 middle, float reach)
        {
            var (p, q, r) = (new Vector2(a.x, a.z), new Vector2(b.x, b.z), new Vector2(c.x, c.z));
            // A quick look first.
            Vector2 center = (p + q + r) / 3;
            float size = Mathf.Sqrt(Mathf.Max((p - center).sqrMagnitude, (q - center).sqrMagnitude, (r - center).sqrMagnitude));
            if ((center - middle).magnitude > size + reach) return false;
            float one = Side(p, q), two = Side(q, r), three = Side(r, p);
            if (one > 0 && two > 0 && three > 0 || one < 0 && two < 0 && three < 0) return true;
            return Mathf.Min(Away(p, q), Away(q, r), Away(r, p)) < reach;

            float Side(Vector2 from, Vector2 to) => (to.x - from.x) * (middle.y - from.y) - (to.y - from.y) * (middle.x - from.x);
            float Away(Vector2 from, Vector2 to)
            {
                Vector2 line = to - from;
                float along = Mathf.Clamp01(Vector2.Dot(middle - from, line) / Mathf.Max(line.sqrMagnitude, 1e-9f));
                return (from + line * along - middle).magnitude;
            }
        }

        /// <summary>Splits a triangle evenly, so its edges meet the next one's, and moves the points.</summary>
        private static void Sink(Piece piece, Shape added, int part, int a, int b, int c, Vector3[] at, float cell, Here[] craters)
        {
            float longest = Mathf.Max((at[a] - at[b]).magnitude, (at[b] - at[c]).magnitude, (at[c] - at[a]).magnitude);
            int n = Mathf.Clamp(Mathf.CeilToInt(longest / cell), 1, 160), first = added.Points.Count;
            for (int i = 0; i <= n; i++)
                for (int j = 0; j <= n - i; j++)
                {
                    Move(piece, added, added.Add(piece.Shape, a, b, c, i / (float)n, j / (float)n), cell * 0.5f, craters);
                }
            List<int> corners = added.Corners[part];
            for (int i = 0, row = first; i < n; row += n - i + 1, i++)
                for (int j = 0; j < n - i; j++)
                {
                    int next = row + n - i + 1;
                    corners.AddRange(new[] { row + j, next + j, row + j + 1 });
                    if (j < n - i - 1) corners.AddRange(new[] { next + j, next + j + 1, row + j + 1 });
                }
        }

        /// <summary>Puts a point as much higher or lower as the ground is now, and tilts it the same way.</summary>
        private static void Move(Piece piece, Shape added, int k, float step, Here[] craters)
        {
            Vector3 place = piece.ToSite.MultiplyPoint3x4(added.Points[k]);
            float height = 0, slopeX = 0, slopeZ = 0;
            foreach (Here crater in craters)
            {
                if ((new Vector2(place.x, place.z) - crater.At).magnitude > crater.Reach) continue;
                float here = crater.Height(place.x, place.z);
                height += here;
                slopeX += (crater.Height(place.x + step, place.z) - here) / step;
                slopeZ += (crater.Height(place.x, place.z + step) - here) / step;
            }
            if (height == 0 && slopeX == 0 && slopeZ == 0) return;
            added.Points[k] = piece.Back.MultiplyPoint3x4(place + Vector3.up * height);
            if (added.Normals.Count == 0) return;
            // The slope tilts what's flat, and leaves a wall's side as it was.
            Vector3 way = piece.ToSite.MultiplyVector(added.Normals[k]).normalized;
            added.Normals[k] = piece.Back.MultiplyVector(new Vector3(way.x - slopeX * way.y, way.y, way.z - slopeZ * way.y)).normalized;
        }

        /// <summary>Keeps what's outside, and splits what's on the edge until the edge is as ragged as the hole.</summary>
        private static void Break(Piece piece, Shape added, int part, int a, int b, int c, Vector3[] at, float cell, Here[] craters)
        {
            void Split(Vector2 p, Vector2 q, Vector2 r)
            {
                Vector3 At(Vector2 mix) => at[a] * (1 - mix.x - mix.y) + at[b] * mix.x + at[c] * mix.y;
                Vector3 one = At(p), two = At(q), three = At(r), middle = (one + two + three) / 3;
                bool touches = false;
                foreach (Here crater in craters) touches |= Touches(one, two, three, crater.At, crater.Reach);
                float pq = (one - two).sqrMagnitude, qr = (two - three).sqrMagnitude, rp = (three - one).sqrMagnitude, longest = Mathf.Max(pq, qr, rp);
                if (touches && longest > cell * cell)
                {
                    if (longest == pq) { Split(p, (p + q) / 2, r); Split((p + q) / 2, q, r); }
                    else if (longest == qr) { Split(p, q, (q + r) / 2); Split(p, (q + r) / 2, r); }
                    else { Split(p, q, (r + p) / 2); Split((r + p) / 2, q, r); }
                    return;
                }
                if (touches) foreach (Here crater in craters) if (crater.Breaks(middle.x, middle.z)) return;
                int first = added.Points.Count;
                foreach (Vector2 mix in new[] { p, q, r })
                {
                    int k = added.Add(piece.Shape, a, b, c, mix.x, mix.y);
                    if (touches) Move(piece, added, k, cell * 0.25f, craters);
                }
                added.Corners[part].AddRange(new[] { first, first + 1, first + 2 });
            }
            Split(Vector2.zero, Vector2.right, Vector2.up);
        }

        /// <summary>Puts them where they belong under the camera. Every frame.</summary>
        public void Place(Vec3d camera, double time)
        {
            Shader.SetGlobalFloat(Count, _shown.Count);
            if (_shown.Count == 0) return;
            Quatd turned = _body.Turned(time);
            for (int i = 0; i < _shown.Count; i++)
            {
                Crater crater = _shown[i];
                Vec3d at = turned.Rotate(crater.At);
                Vector3 place = ToUnity.Position(at, camera);
                _patches[i]!.transform.SetPositionAndRotation(place, ToUnity.Rotation(CelestialBody.Upright(at)));
                Vector3 along = ToUnity.Vector(turned.Rotate(crater.Along)), up = ToUnity.Vector(CelestialBody.Up(at)), across = ToUnity.Vector(turned.Rotate(crater.Across));
                var from = Matrix4x4.identity;
                from.SetRow(0, new Vector4(along.x, along.y, along.z, -Vector3.Dot(along, place)));
                from.SetRow(1, new Vector4(up.x, up.y, up.z, -Vector3.Dot(up, place)));
                from.SetRow(2, new Vector4(across.x, across.y, across.z, -Vector3.Dot(across, place)));
                _from[i] = from;
            }
            Shader.SetGlobalMatrixArray(From, _from);
            Shader.SetGlobalVectorArray(Size, _size);
            Shader.SetGlobalVectorArray(Own, _own);
            Shader.SetGlobalVectorArray(OnMap, _map);
            Shader.SetGlobalVectorArray(AcrossMap, _across);
        }
    }
}
