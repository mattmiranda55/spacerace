using System.Collections.Generic;
using System.Linq;
using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>
    /// The station: a plain stand-in made of tubes and boxes, until there's a real model of it. Its place is its docking port, and Y runs along it. Everything has the same sizes as
    /// <see cref="Station.Pieces"/>.
    /// </summary>
    public sealed class StationModel
    {
        private const int Sides = 48;
        /// <summary>The way in is this wide, and widens to a socket for the capsule's ring. The room behind it starts and ends here, in meters from the port.</summary>
        private const float WayRadius = 0.53f, SocketRadius = 0.76f, SocketDeep = 0.25f, RoomRadius = 1.9f, RoomFrom = 3.25f, RoomTo = 12.8f;
        /// <summary>Where the hatch is, and how far it swings into the room, in degrees.</summary>
        private const float HatchAt = 3.3f, HatchRadius = 0.62f, HatchThick = 0.08f, HatchOpens = 100;

        public readonly Transform Root;
        /// <summary>The walls inside, to bump into.</summary>
        public readonly MeshFilter Walls;
        private readonly Transform _ring, _hatch;
        private readonly Renderer[] _inside;
        private readonly MaterialPropertyBlock _light = new MaterialPropertyBlock();
        public static Vector3 Hatch => new Vector3(0, HatchAt + HatchThick / 2, 0);

        public StationModel(Paints paints)
        {
            Root = new GameObject("Station").transform;
            Dictionary<string, Material> all = new[] { paints.Satellites, paints.JetPack }.SelectMany(from => from.GetComponentsInChildren<Renderer>(true)).SelectMany(one => one.sharedMaterials)
                .Where(one => one != null).GroupBy(one => one.name).ToDictionary(same => same.Key, same => same.First());
            Material Paint(string name) => all.TryGetValue(name, out Material found) ? found : throw new MissingReferenceException($"There's no paint called {name}. These are there: {string.Join(", ", all.Keys)}.");
            Material white = Paint("Satellite white"), gray = Paint("Satellite gray"), cells = Paint("Satellite cells"), metal = Paint("Satellite aluminum"), lamp = Paint("Jet lamp"), orange = Paint("Jet orange");

            float neck = (float)Station.NeckRadius, room = (float)Station.RoomRadius, length = (float)Station.Length, deep = (float)Station.Neck;
            Lathe("Outside", white, (SocketRadius, 0), (neck, 0), (neck, deep), (room, deep), (room, length), (0, length));
            Lathe("Socket", metal, (WayRadius, SocketDeep), (SocketRadius, SocketDeep), (SocketRadius, 0));
            foreach (float at in new[] { deep + 0.02f, (deep + length) / 2, length - 0.22f }) Lathe("Band", gray, (room, at), (room + 0.03f, at), (room + 0.03f, at + 0.2f), (room, at + 0.2f));
            foreach (Station.Piece piece in Station.Pieces.Where(piece => !piece.Round))
                Box(piece.Half.X > 2 ? "Panel" : "Boom", piece.Half.X > 2 ? cells : metal, piece.Middle, piece.Half * 2);

            var inside = new List<Renderer>();
            // Round the other way, so it faces in.
            Walls = Lathe("Walls", white, (0, RoomTo), (RoomRadius, RoomTo), (RoomRadius, RoomFrom), (WayRadius, RoomFrom), (WayRadius, SocketDeep));
            inside.Add(Walls.GetComponent<Renderer>());
            for (float at = RoomFrom + 1.4f; at < RoomTo - 0.5f; at += 2)
                inside.Add(Lathe("Rib", gray, (RoomRadius, at + 0.16f), (RoomRadius - 0.06f, at + 0.16f), (RoomRadius - 0.06f, at), (RoomRadius, at)).GetComponent<Renderer>());
            double middle = (RoomFrom + RoomTo) / 2, runs = RoomTo - RoomFrom - 0.6;
            inside.Add(Box("Floor", gray, new Vec3d(0, middle, -RoomRadius + 0.12), new Vec3d(1.3, runs, 0.02)));
            foreach (int side in new[] { -1, 1 })
            {
                Box("Lamp", lamp, new Vec3d(side * 0.55, middle, RoomRadius - 0.16), new Vec3d(0.12, runs, 0.03));
                foreach (double up in new[] { -0.7, 0.7 }) inside.Add(Box("Rail", orange, new Vec3d(side * (RoomRadius - 0.27), middle, up), new Vec3d(0.035, runs * 0.9, 0.035)));
            }
            _inside = inside.ToArray();

            _ring = Lathe("Soft ring", metal, (0.62f, 0), (0.72f, 0), (0.72f, 0.45f), (0.62f, 0.45f), (0.62f, 0)).transform;
            _hatch = new GameObject("Hatch").transform;
            _hatch.SetParent(Root, false);
            _hatch.localPosition = new Vector3(HatchRadius, HatchAt, 0);
            Transform door = Lathe("Hatch door", gray, (0, 0), (HatchRadius, 0), (HatchRadius, HatchThick), (0, HatchThick)).transform;
            door.SetParent(_hatch, false);
            door.localPosition = Vector3.left * HatchRadius;
        }

        /// <param name="open">How far the capsule's own hatch is open, from 0 to 1. Whoever opens that one opens this one too.</param>
        public void Show(Dock dock, float open)
        {
            bool holds = dock.Step == DockStep.Caught || dock.Step == DockStep.PullsIn;
            _ring.localPosition = holds ? ToUnity.Vector(dock.Place) : Vector3.down * (float)dock.RingOut;
            _hatch.localRotation = Quaternion.Euler(0, 0, -HatchOpens * Mathf.SmoothStep(0, 1, open));
            AstronautModel.InRoom(_inside, _light, Root.TransformDirection(Vector3.back), 1);
        }

        /// <summary>Which way is up for someone in there, in the scene.</summary>
        public Vector3 Up => Root.TransformDirection(Vector3.back);

        /// <summary>Turns an outline round Y. It faces out where the outline goes up.</summary>
        private MeshFilter Lathe(string name, Material paint, params (float r, float y)[] outline)
        {
            var points = new List<Vector3>();
            var faces = new List<Vector3>();
            var corners = new List<int>();
            for (int i = 0; i + 1 < outline.Length; i++)
            {
                var (r0, y0) = outline[i];
                var (r1, y1) = outline[i + 1];
                Vector2 out_ = new Vector2(y1 - y0, r0 - r1).normalized;
                for (int side = 0; side <= Sides; side++)
                {
                    float turn = 2 * Mathf.PI * side / Sides, c = Mathf.Cos(turn), s = Mathf.Sin(turn);
                    int at = points.Count;
                    points.Add(new Vector3(c * r0, y0, s * r0));
                    points.Add(new Vector3(c * r1, y1, s * r1));
                    faces.Add(new Vector3(c * out_.x, out_.y, s * out_.x));
                    faces.Add(new Vector3(c * out_.x, out_.y, s * out_.x));
                    if (side < Sides) corners.AddRange(new[] { at, at + 1, at + 2, at + 2, at + 1, at + 3 });
                }
            }
            return Thing(name, paint, points, faces, corners);
        }

        private Renderer Box(string name, Material paint, Vec3d middle, Vec3d size)
        {
            var points = new List<Vector3>();
            var faces = new List<Vector3>();
            var corners = new List<int>();
            Vector3 at = ToUnity.Vector(middle), half = new Vector3((float)size.X, (float)size.Y, (float)size.Z) / 2;
            foreach (Vector3 way in new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back })
            {
                Vector3 a = new Vector3(way.y, way.z, way.x), b = Vector3.Cross(way, a);
                int first = points.Count;
                foreach (var (x, y) in new[] { (-1, -1), (-1, 1), (1, -1), (1, 1) })
                {
                    points.Add(at + Vector3.Scale(way + a * x + b * y, half));
                    faces.Add(way);
                }
                corners.AddRange(new[] { first, first + 1, first + 2, first + 2, first + 1, first + 3 });
            }
            return Thing(name, paint, points, faces, corners).GetComponent<Renderer>();
        }

        private MeshFilter Thing(string name, Material paint, List<Vector3> points, List<Vector3> faces, List<int> corners)
        {
            // Each triangle goes round so it's seen from the side it faces.
            for (int i = 0; i < corners.Count; i += 3)
            {
                Vector3 way = Vector3.Cross(points[corners[i + 1]] - points[corners[i]], points[corners[i + 2]] - points[corners[i]]);
                if (Vector3.Dot(way, faces[corners[i]]) < 0) (corners[i + 1], corners[i + 2]) = (corners[i + 2], corners[i + 1]);
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(points);
            mesh.SetNormals(faces);
            // The paint reads how shut in a spot is from its color. Nothing here is.
            mesh.SetColors(points.ConvertAll(_ => new Color(0, 0, 0, 1)));
            mesh.SetTriangles(corners, 0);
            mesh.RecalculateBounds();
            var thing = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            thing.transform.SetParent(Root, false);
            thing.GetComponent<MeshRenderer>().sharedMaterial = paint;
            var filter = thing.GetComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            return filter;
        }
    }
}
