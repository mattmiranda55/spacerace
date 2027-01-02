using System.Collections.Generic;
using System.Linq;
using SpaceRace.Flight;
using UnityEngine;
using UnityEngine.Rendering;
using Pose = SpaceRace.Flight.Pose;

namespace SpaceRace.Drawing
{
    /// <summary>The station up there, drawn part by part. Its place is its first part's, and it has the station's own axes. The models are from art/station.</summary>
    public sealed class StationModel
    {
        /// <summary>The soft ring that catches a visitor: how wide it is, and how much of it is in the port, in meters.</summary>
        private const float RingInner = 0.62f, RingOuter = 0.72f, RingDeep = 0.3f;
        private const int Sides = 48;
        private const string RingPaint = "Module steel";

        public readonly Transform Root = new GameObject("Station").transform;
        private readonly Paints _paints;
        private readonly Transform _ring;
        private readonly List<StationPartModel> _parts = new List<StationPartModel>();
        private readonly List<RobotArmModel> _arms = new List<RobotArmModel>();
        /// <summary>What someone rides an arm on.</summary>
        private Transform? _plate;
        /// <summary>The room the camera is in, and all that show from there.</summary>
        private StationPart? _in;
        private readonly HashSet<StationPart> _seen = new HashSet<StationPart>(), _through = new HashSet<StationPart>();

        public StationModel(Paints paints)
        {
            _paints = paints;
            _ring = SoftRing(paints.StationParts.GetComponentsInChildren<Renderer>(true).SelectMany(one => one.sharedMaterials).First(paint => paint.name == RingPaint));
        }

        /// <summary>The insides of its rooms.</summary>
        public IEnumerable<StationRoomModel> Rooms => _parts.Where(part => part.Inside != null).Select(part => part.Inside!);

        /// <summary>Everything that someone outside can bump into or hold on to, but what slides out of an airlock's way.</summary>
        public IEnumerable<MeshFilter> Outside => _parts.SelectMany(part => part.Outside);

        /// <summary>For a camera outside while the player is in there: hulls that are left out for them show again, and the rooms don't.</summary>
        public void FromOutside(bool outside)
        {
            foreach (StationPartModel part in _parts) part.FromOutside(outside);
        }

        /// <param name="dock">What's on its way to it. Null without that.</param>
        /// <param name="inside">The camera is in the station, or in a docked capsule with its hatch open.</param>
        /// <param name="between">How far the picture is from the last step but one to the last.</param>
        public void Show(Station station, Dock? dock, bool inside, double between)
        {
            int same = 0;
            while (same < _parts.Count && same < station.Parts.Count && ReferenceEquals(_parts[same].Part, station.Parts[same])) same++;
            foreach (StationPartModel gone in _parts.Skip(same)) Object.Destroy(gone.Root.gameObject);
            _parts.RemoveRange(same, _parts.Count - same);
            foreach (StationPart part in station.Parts.Skip(same)) _parts.Add(new StationPartModel(part, Root, _paints));
            while (_arms.Count > 0 && (_arms.Count > station.Arms.Count || !_arms.Select(arm => arm.Arm).SequenceEqual(station.Arms.Take(_arms.Count)))) { _arms[^1].Remove(); _arms.RemoveAt(_arms.Count - 1); }
            foreach (RobotArm arm in station.Arms.Skip(_arms.Count)) _arms.Add(new RobotArmModel(arm, Root, _paints));
            foreach (RobotArmModel arm in _arms) arm.Show(between);
            if (station.Plate is FootPlate plate)
            {
                if (_plate == null) _plate = Object.Instantiate(_paints.Part("station_arm plate") ?? throw new MissingReferenceException("There's no model for the arm's foot plate. Run art/station/export.py."), Root);
                Pose now = plate.At(between);
                _plate.SetLocalPositionAndRotation(ToUnity.Vector(now.At), ToUnity.Rotation(now.Turn));
            }
            if (_plate != null) _plate.gameObject.SetActive(station.Plate != null);
            LookAround(station, inside ? dock?.WayIn : null);
            foreach (StationPartModel part in _parts)
            {
                part.Show();
                // A room's own hull would be in the way inside it. The window has no hatch, so it's like a part of the room next to it.
                bool seen = _seen.Contains(part.Part);
                part.ShowInside(seen, seen && (part.Part == _in || part.Part.Module.Room!.Hatches.Count == 0));
            }
            foreach (Doorway way in station.Doorways) _parts.Find(part => part.Part == way.Part).Open(way);

            _ring.gameObject.SetActive(dock != null);
            if (dock == null) return;
            bool holds = dock.Step == DockStep.Caught || dock.Step == DockStep.PullsIn;
            Vec3d at = holds ? dock.Place : Vec3d.UnitY * -dock.RingOut;
            _ring.SetLocalPositionAndRotation(ToUnity.Vector(dock.Port.Point(at)), ToUnity.Rotation(dock.Port.Turn));
        }

        /// <summary>Finds the rooms that show from where the camera is.</summary>
        /// <param name="entry">The way in from the docked capsule. Null if nobody is inside.</param>
        private void LookAround(Station station, Doorway? entry)
        {
            _seen.Clear();
            _through.Clear();
            Guest? someone = entry != null ? station.Someone : null;
            _in = someone is { Out: false } guest ? station.RoomAt(guest.At, _in) : null;
            if (someone is { Out: true })
            {
                // From outside only an open airlock shows.
                foreach (StationPart part in station.Parts) if (part.Airlock is { Open: > 0 }) _seen.Add(part);
            }
            else if (_in != null) Into(_in);
            else if (entry != null)
            {
                _seen.Add(entry.Part);
                if (entry.Open > 0) Into(entry.Part);
            }

            void Into(StationPart room)
            {
                _seen.Add(room);
                if (!_through.Add(room)) return;
                foreach (Doorway way in station.Doorways)
                {
                    if (way.Part != room || way.Other == null) continue;
                    // There's glass in the hatches, so the next room's port shows even through a shut one.
                    _seen.Add(way.Other.Part);
                    if (way.Open > 0 && way.Other.Open > 0) Into(way.Other.Part);
                }
            }
        }

        /// <summary>A tube that starts at 0 and goes into the port along Y.</summary>
        private Transform SoftRing(Material paint)
        {
            var outline = new[] { (RingInner, 0f), (RingOuter, 0f), (RingOuter, RingDeep), (RingInner, RingDeep), (RingInner, 0f) };
            var points = new List<Vector3>();
            var faces = new List<Vector3>();
            var corners = new List<int>();
            for (int i = 0; i + 1 < outline.Length; i++)
            {
                var ((r0, y0), (r1, y1)) = (outline[i], outline[i + 1]);
                Vector2 way = new Vector2(y1 - y0, r0 - r1).normalized;
                for (int side = 0; side <= Sides; side++)
                {
                    float turn = 2 * Mathf.PI * side / Sides, c = Mathf.Cos(turn), s = Mathf.Sin(turn);
                    int at = points.Count;
                    points.Add(new Vector3(c * r0, y0, s * r0));
                    points.Add(new Vector3(c * r1, y1, s * r1));
                    faces.Add(new Vector3(c * way.x, way.y, s * way.x));
                    faces.Add(new Vector3(c * way.x, way.y, s * way.x));
                    if (side < Sides) corners.AddRange(new[] { at, at + 1, at + 2, at + 2, at + 1, at + 3 });
                }
            }
            var mesh = new Mesh { name = "Soft ring" };
            mesh.SetVertices(points);
            mesh.SetNormals(faces);
            // The paint reads how shut in a spot is from its color. Nothing here is.
            mesh.SetColors(points.ConvertAll(_ => new Color(0, 0, 0, 1)));
            mesh.SetTriangles(corners, 0);
            mesh.RecalculateBounds();
            var ring = new GameObject("Soft ring", typeof(MeshFilter), typeof(MeshRenderer));
            ring.transform.SetParent(Root, false);
            ring.GetComponent<MeshFilter>().sharedMesh = mesh;
            ring.GetComponent<MeshRenderer>().sharedMaterial = paint;
            return ring.transform;
        }
    }

    /// <summary>One part of a station. A solar wing swings its boxes out and unrolls, a radiator unfolds, and a soft room swells up.</summary>
    internal sealed class StationPartModel
    {
        /// <summary>The wing's boxes swing out in this share of the time, and its cells unroll in the rest.</summary>
        private const float BoxesIn = 0.25f;
        /// <summary>Where a box hangs on its hinge, and how far it is from there to where it's packed, in meters from the part's place.</summary>
        private static readonly Vector3 Hinge = new Vector3(0.40f, 0.06f, 0), PackedOff = new Vector3(0.12f, 0.21f, 0);
        /// <summary>The radiator's panels: how many, how long each is, and how far the next one starts past it, packed and out.</summary>
        private const int Panels = 5;
        private const float PanelLong = 1.05f, PanelPacked = 0.046f, PanelOut = 1.043f, PanelsFrom = 0.20f;
        /// <summary>How wide the soft room is when it starts to swell, as a share of what it gets to.</summary>
        private const float SoftFrom = 0.56f;

        public readonly StationPart Part;
        public readonly Transform Root;
        private readonly Transform _packed;
        /// <summary>What stands still once it opens, and what gets longer or wider. Null for a part without that.</summary>
        private readonly Transform? _open, _grows;
        private readonly Transform[] _boxes = { }, _panels = { };
        private readonly Vector3 _boxOut;
        private readonly Renderer[] _hull;
        private bool _hullHides;
        /// <summary>The room in it. Null for a part without one.</summary>
        public readonly StationRoomModel? Inside;
        /// <summary>The outer side of an airlock's hatch to space.</summary>
        private readonly Transform? _lid;
        private float _shown = -1;

        public StationPartModel(StationPart part, Transform station, Paints paints)
        {
            Part = part;
            string id = part.Spec.Id;
            Root = new GameObject(id).transform;
            Root.SetParent(station, false);
            Root.SetLocalPositionAndRotation(ToUnity.Vector(part.Pose.At), ToUnity.Rotation(part.Pose.Turn));
            _packed = Copy("", Root)!;
            if (part.Module.Opened != null)
            {
                _open = Copy(" open", Root);
                _grows = Copy(" grows", Root);
                if (Copy(" box", Root) is Transform box)
                {
                    _boxOut = box.localPosition;
                    var other = new GameObject("Other side").transform;
                    other.SetParent(Root, false);
                    other.localRotation = Quaternion.Euler(0, 180, 0);
                    _boxes = new[] { box, Copy(" box", other)! };
                }
                if (Copy(" panel", Root) is Transform panel) _panels = Enumerable.Range(1, Panels - 1).Select(_ => Copy(" panel", Root)!).Prepend(panel).ToArray();
            }
            _hull = Root.GetComponentsInChildren<Renderer>(true);
            if (part.Module.Room != null) Inside = new StationRoomModel(part, Root, paints);
            if (part.Airlock != null)
            {
                _lid = _packed.Find($"{id} lid");
                if (_lid == null) throw new MissingReferenceException($"{id} has no lid. Run art/station/export.py.");
            }

            Transform? Copy(string piece, Transform parent)
            {
                Transform? model = paints.Part(id + piece);
                if (model == null) return piece != "" ? (Transform?)null : throw new MissingReferenceException($"There's no model for {id}. Add it to art/station/export.py.");
                return Object.Instantiate(model, parent);
            }
        }

        /// <param name="hullHides">The hull only throws its shadow.</param>
        public void ShowInside(bool shows, bool hullHides)
        {
            Inside?.Show(shows);
            if (_hullHides == hullHides) return;
            _hullHides = hullHides;
            HideHull(hullHides);
        }

        private void HideHull(bool hides)
        {
            foreach (Renderer piece in _hull) piece.shadowCastingMode = hides ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
        }

        internal void FromOutside(bool outside)
        {
            if (!_hullHides) return;
            HideHull(!outside);
            Inside?.Leave(outside);
        }

        public IEnumerable<MeshFilter> Outside => _hull.Where(piece => piece.transform != _lid && piece.gameObject.activeInHierarchy).Select(piece => piece.GetComponent<MeshFilter>());

        /// <summary>Moves the hatch behind a port, and takes the cover off the port itself once something is joined there.</summary>
        public void Open(Doorway way)
        {
            Inside!.Open(way);
            bool covered = !way.Joined && !way.Visited;
            foreach (Transform? hull in new[] { _packed, _open })
            {
                if (hull == null) continue;
                GameObject cover = Cover(hull, way.Port);
                if (cover.activeSelf != covered) cover.SetActive(covered);
            }
        }

        private GameObject Cover(Transform hull, int port)
        {
            foreach (Transform piece in hull) if (piece.name.EndsWith($" port {port}")) return piece.gameObject;
            throw new MissingReferenceException($"{Part.Spec.Id} has no cover for port {port}. Run art/station/export.py.");
        }

        public void Show()
        {
            if (_lid != null) _lid.localPosition = StationRoomModel.LidMoved(Part);
            float open = (float)Part.Open;
            if (open == _shown) return;
            _shown = open;
            bool opens = open > 0 && _open != null;
            _packed.gameObject.SetActive(!opens);
            if (_open == null) return;
            _open.gameObject.SetActive(opens);
            foreach (Transform piece in _boxes.Concat(_panels)) piece.gameObject.SetActive(opens);

            float swings = Mathf.SmoothStep(0, 1, open / BoxesIn), grows = Mathf.SmoothStep(0, 1, _boxes.Length > 0 ? (open - BoxesIn) / (1 - BoxesIn) : open);
            _grows?.gameObject.SetActive(opens && grows > 0);
            if (_grows != null)
            {
                float wide = Mathf.Lerp(SoftFrom, 1, grows);
                _grows.localScale = Part.Module.Unrolls != null ? new Vector3(1, Mathf.Max(grows, 0.001f), 1) : new Vector3(wide, 1, wide);
            }
            Quaternion swung = Quaternion.Euler(0, 0, 90 * (1 - swings));
            foreach (Transform box in _boxes) box.SetLocalPositionAndRotation(Hinge + swung * (_boxOut - Hinge) + PackedOff * (1 - swings), swung);

            // Each panel leans the other way from the one before, and straightens as the whole thing gets longer.
            float apart = Mathf.Lerp(PanelPacked, PanelOut, grows), leans = Mathf.Sqrt(PanelLong * PanelLong - apart * apart);
            for (int i = 0; i < _panels.Length; i++)
            {
                float side = i % 2 == 0 ? 1 : -1;
                _panels[i].SetLocalPositionAndRotation(new Vector3(0, (float)Part.Module.Unrolls!.Value - PanelsFrom - apart * (i + 0.5f), 0), Quaternion.Euler(Mathf.Atan2(side * leans, -apart) * Mathf.Rad2Deg, 0, 0));
            }
        }
    }
}
