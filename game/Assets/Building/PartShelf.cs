using System;
using System.Collections.Generic;
using System.Linq;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using UnityEngine;
using UnityEngine.Rendering;
using Pose = SpaceRace.Flight.Pose;

namespace SpaceRace.Building
{
    /// <summary>One part's model in the workshop, folded up the way it leaves the ground.</summary>
    public sealed class PartModel
    {
        private static readonly int Glow = Shader.PropertyToID("_Glow");
        private static readonly MaterialPropertyBlock Paint = new MaterialPropertyBlock();

        public readonly Transform Root;
        /// <summary>The half of a fairing that's thrown away.</summary>
        public readonly Transform? Shell;
        public readonly PartSpec Spec;
        /// <summary>Null unless it has engines that can swing.</summary>
        public readonly Engines? Engines;
        /// <summary>The cabin, only in a crew section.</summary>
        public readonly CrewDeckModel? Deck;
        /// <summary>The cargo bay's door and what's behind it, only in a cargo bay.</summary>
        public readonly CargoBayModel? Bay;
        private readonly Transform? _capped, _open;
        private readonly FoldingLeg? _leg;
        private readonly GridFin? _fin;
        private readonly Petals? _petals;
        private readonly Jaws? _jaws;
        private readonly Renderer[] _renderers;
        private Color _glow = Color.black;

        public PartModel(PartSpec spec, Func<string, Transform, Transform> copy, Transform parent, Paints paints)
        {
            Spec = spec;
            Root = new GameObject(spec.Id).transform;
            Root.SetParent(parent, false);
            if (spec.Leg?.UnfoldTime > 0)
            {
                _leg = new FoldingLeg(spec, name => copy(name, Root), Vector3.zero, Vector3.forward);
                _leg.Swing(0);
                _renderers = Root.GetComponentsInChildren<Renderer>(true);
                return;
            }
            Transform main = copy(spec.Id, Root);
            main.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            Engines = Engines.Hang(spec, copy, main);
            if (spec.Id == CrewDeckModel.Part) Deck = new CrewDeckModel(main, copy, paints);
            if (spec.Id == CargoBayModel.Part) Bay = new CargoBayModel(main, copy);
            else if (spec.Kind == PartKind.Tank)
            {
                _open = main;
                _capped = copy(spec.Id + " top", Root);
                _capped.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            }
            if (spec.Leg != null) main.localPosition = new Vector3(0, -(float)spec.Leg.Reach, 0);
            if (spec.GridFin?.Petals != null) _petals = new Petals(spec, name => copy(name, Root));
            else if (spec.GridFin != null) _fin = new GridFin(main, Vector3.zero, Vector3.forward);
            if (spec.Shell != null)
            {
                Shell = copy(spec.Id + " shell", Root);
                Shell.SetLocalPositionAndRotation(new Vector3(0, (float)spec.Length, 0), Quaternion.identity);
                if (spec.Shell.Jaws != null) _jaws = new Jaws(spec, name => copy(name, Shell));
            }
            _renderers = Root.GetComponentsInChildren<Renderer>(true);
        }

        /// <summary>Moves a folding leg or a grid fin. 0 is folded, 1 is out.</summary>
        public void Swing(double leg, double fin)
        {
            _leg?.Swing(leg);
            _fin?.Swing(fin);
            _petals?.Swing(fin);
        }

        /// <summary>Opens a nose that stays on. 0 is shut.</summary>
        public void Open(double jaws) => _jaws?.Swing(jaws);

        /// <summary>Puts a wing where it is when it's folded round its root, in radians.</summary>
        public void Fold(Pose pose, double angle)
        {
            Quatd fold = Quatd.FromAxisAngle(Vec3d.UnitY, angle);
            var root = new Vec3d(0, 0, Spec.Diameter / 2);
            Root.SetLocalPositionAndRotation(ToUnity.Vector(pose.Point(root - fold.Rotate(root))), ToUnity.Rotation(pose.Turn * fold));
        }

        public void Place(Pose pose) => Root.SetLocalPositionAndRotation(ToUnity.Vector(pose.At), ToUnity.Rotation(pose.Turn));

        /// <summary>What someone outside can bump into, without the cabin and the cargo door.</summary>
        public IEnumerable<MeshFilter> Outside => _renderers.Where(one => one.gameObject.activeInHierarchy && !(Deck != null && one.transform.IsChildOf(Deck.Cabin)) && !(Bay != null && Bay.Moves(one.transform)))
            .Select(one => one.GetComponent<MeshFilter>()).Where(filter => filter != null && filter.sharedMesh.isReadable);

        /// <summary>Leaves only its shadow, for someone who looks through it from inside the ship.</summary>
        public void OnlyShadow(bool only)
        {
            foreach (Renderer renderer in _renderers) renderer.shadowCastingMode = only ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
        }

        /// <summary>A tank shows its rounded top unless another tank stands on it.</summary>
        public void Cap(bool capped)
        {
            if (_capped == null) return;
            _capped.gameObject.SetActive(capped);
            _open!.gameObject.SetActive(!capped);
        }

        public void Light(Color glow)
        {
            if (glow == _glow) return;
            _glow = glow;
            Paint.SetColor(Glow, glow);
            foreach (Renderer renderer in _renderers) renderer.SetPropertyBlock(glow == Color.black ? null : Paint);
        }
    }

    /// <summary>Makes models of parts, and knows the shape of each.</summary>
    public sealed class PartShelf
    {
        private readonly Paints _paints;
        private readonly Dictionary<string, Outline> _outlines = new Dictionary<string, Outline>();

        public PartShelf(Paints paints) { _paints = paints; }

        public PartModel Make(PartSpec spec, Transform parent) => new PartModel(spec, Copy, parent, _paints);

        public Outline Outline(PartSpec spec)
        {
            if (!_outlines.TryGetValue(spec.Id, out Outline outline)) _outlines.Add(spec.Id, outline = Shape(spec));
            return outline;
        }

        /// <summary>The closed shell of a fairing, standing on 0.</summary>
        public Outline Shell(PartSpec spec)
        {
            string id = spec.Id + " shell";
            if (!_outlines.TryGetValue(id, out Outline outline)) _outlines.Add(id, outline = spec.Shell!.Jaws == null ? Wrapped(id) : JawsShape(spec));
            return outline;
        }

        private static Outline JawsShape(PartSpec spec)
        {
            JawsSpec jaws = spec.Shell!.Jaws!;
            double tall = spec.Shell.Length, shoulder = tall - spec.Shell.NoseLength, wide = jaws.Diameter / 2;
            return Flight.Outline.Round((0, spec.Diameter / 2), (jaws.FlareBottom, spec.Diameter / 2), (jaws.FlareTop, wide), (shoulder, wide),
                (shoulder + spec.Shell.NoseLength * 0.5, wide * 0.81), (shoulder + spec.Shell.NoseLength * 0.8, wide * 0.47), (tall, 0.05));
        }

        private Outline Shape(PartSpec spec)
        {
            if (CraftPart.IsOnSide(spec)) return Boxed(spec);
            if (spec.Shape != null) return Flight.Outline.Round(spec.Shape.Select(ring => (ring[0], ring[1] / 2)).ToArray());
            // The others have pipes, rims and skirts that would make parts stick out unevenly.
            if (spec.Kind == PartKind.Engine && !spec.Engine!.Solid || spec.Kind == PartKind.Nose || spec.Kind == PartKind.Satellite || spec.Kind == PartKind.Station) return Wrapped(spec.Id, spec.Engine);
            return Flight.Outline.Round((0, spec.Diameter / 2), (spec.Length, spec.Diameter / 2));
        }

        private Outline Boxed(PartSpec spec)
        {
            PartModel model = Make(spec, null!);
            var points = new List<Vec3d>();
            foreach (MeshFilter filter in model.Root.GetComponentsInChildren<MeshFilter>())
            {
                Matrix4x4 own = model.Root.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                foreach (Vector3 point in filter.sharedMesh.vertices) points.Add(ToUnity.Back(own.MultiplyPoint3x4(point)));
            }
            UnityEngine.Object.Destroy(model.Root.gameObject);
            return Flight.Outline.Box(new Vec3d(points.Min(p => p.X), points.Min(p => p.Y), points.Min(p => p.Z)),
                new Vec3d(points.Max(p => p.X), points.Max(p => p.Y), points.Max(p => p.Z)));
        }

        /// <summary>The model's points spun round its axis, with string pulled tight over the outside.</summary>
        private Outline Wrapped(string id, EngineSpec? engine = null)
        {
            var tight = new List<(double height, double radius)>();
            IEnumerable<(double height, double radius)> points = Points(id);
            if (engine != null && engine.Joint > 0)
            {
                double farthest = Bell.Places(engine).Max(place => Math.Sqrt(place.x * place.x + place.z * place.z));
                points = points.Concat(Points(id + " bell").Select(point => (point.height + engine.Joint, point.radius + farthest)));
            }
            foreach (var next in points.GroupBy(point => Math.Round(point.height, 2)).Select(ring => (height: ring.Key, radius: ring.Max(point => point.radius))).OrderBy(ring => ring.height))
            {
                while (tight.Count > 1 && Inside(tight[tight.Count - 2], tight[tight.Count - 1], next)) tight.RemoveAt(tight.Count - 1);
                tight.Add(next);
            }
            return Flight.Outline.Round(tight.ToArray());
        }

        private IEnumerable<(double height, double radius)> Points(string id) => id == CapsuleModel.Part || id == CapsuleModel.Trunk
            ? Find(id).GetComponentsInChildren<MeshFilter>(true).Where(filter => CapsuleModel.Has(id, filter.name))
                .SelectMany(filter => filter.sharedMesh.vertices.Select(filter.transform.localToWorldMatrix.MultiplyPoint3x4))
                .Select(point => ((double)point.y - CapsuleModel.Down(id), (double)new Vector2(point.x, point.z).magnitude))
            : Find(id).GetComponentsInChildren<MeshFilter>(true)
            .SelectMany(filter => filter.sharedMesh.vertices).Select(point => ((double)point.y, (double)new Vector2(point.x, point.z).magnitude));

        private static bool Inside((double height, double radius) a, (double height, double radius) b, (double height, double radius) c) =>
            (b.radius - a.radius) * (c.height - a.height) <= (c.radius - a.radius) * (b.height - a.height);

        private Transform Find(string id)
        {
            Transform? model = _paints.Part(id);
            return model != null ? model : throw new MissingReferenceException($"There's no model for {id}. Add it to art/outer-banks/parts.py or art/station/export.py.");
        }

        private Transform Copy(string id, Transform parent)
        {
            Transform copy = UnityEngine.Object.Instantiate(Find(id), parent);
            copy.name = id;
            CapsuleModel.Cut(copy);
            return copy;
        }
    }
}
