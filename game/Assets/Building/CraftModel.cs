using System.Collections.Generic;
using System.Linq;
using SpaceRace.Flight;
using UnityEngine;
using Pose = SpaceRace.Flight.Pose;

namespace SpaceRace.Building
{
    /// <summary>Draws a list of parts, and finds the one under the mouse.</summary>
    public sealed class CraftModel
    {
        private readonly PartShelf _shelf;
        public readonly Transform Root;
        private readonly Dictionary<int, PartModel> _models = new Dictionary<int, PartModel>();
        private IReadOnlyList<CraftPart> _parts = new List<CraftPart>();
        private bool _shells;

        public CraftModel(PartShelf shelf, string name)
        {
            _shelf = shelf;
            Root = new GameObject(name).transform;
        }

        public void Show(IReadOnlyList<CraftPart> parts, bool shells)
        {
            _parts = parts;
            _shells = shells;
            var kept = new HashSet<int>(parts.Select(part => part.Id));
            foreach (int id in _models.Keys.Where(id => !kept.Contains(id)).ToList()) Remove(id);
            List<PartEnd> tanks = parts.Where(part => part.Spec.Kind == PartKind.Tank).SelectMany(part => part.Ends).ToList();
            foreach (CraftPart part in parts)
            {
                if (_models.TryGetValue(part.Id, out PartModel model) && model.Spec != part.Spec) Remove(part.Id);
                if (!_models.ContainsKey(part.Id)) _models.Add(part.Id, _shelf.Make(part.Spec, Root));
                model = _models[part.Id];
                model.Place(part.Pose);
                if (part.Spec.Kind == PartKind.Tank) model.Cap(!tanks.Any(other => other.Part != part.Id && other.Meets(part.Ends.Last())));
                if (model.Shell == null) continue;
                model.Shell.gameObject.SetActive(shells);
                LiftShell(part.Id, part.Spec.Length);
            }
        }

        /// <summary>How far a part's model reaches up from its bottom, before it's turned.</summary>
        public double Top(int id) => _models[id].Root.GetComponentsInChildren<MeshFilter>()
            .Max(filter => _models[id].Root.InverseTransformPoint(filter.transform.TransformPoint(filter.sharedMesh.bounds.max)).y);

        /// <summary>Holds a fairing's shell some way above the bottom of its base.</summary>
        public void LiftShell(int id, double height) => _models[id].Shell!.localPosition = new Vector3(0, (float)height, 0);

        private void Remove(int id)
        {
            // It's only gone at the end of the frame, and a picture may be taken before that.
            _models[id].Root.gameObject.SetActive(false);
            Object.Destroy(_models[id].Root.gameObject);
            _models.Remove(id);
        }

        /// <summary>Lights up some of the parts and puts the rest out.</summary>
        public void Light(ICollection<int> lit, Color glow)
        {
            foreach (KeyValuePair<int, PartModel> model in _models) model.Value.Light(lit.Contains(model.Key) ? glow : Color.black);
        }

        public void LightAll(Color glow)
        {
            foreach (PartModel model in _models.Values) model.Light(glow);
        }

        /// <summary>The nearest part a ray meets, and where, or null.</summary>
        public (CraftPart part, Vec3d point, Vec3d normal)? Under(Vec3d from, Vec3d way)
        {
            (CraftPart, Vec3d, Vec3d)? found = null;
            double nearest = double.PositiveInfinity;
            foreach (CraftPart part in _parts)
            {
                Try(part, part.Pose, _shelf.Outline(part.Spec));
                if (_shells && part.Spec.Shell != null) Try(part, part.Pose * new Pose(new Vec3d(0, part.Spec.Length, 0), Quatd.Identity), _shelf.Shell(part.Spec));
            }
            return found;

            void Try(CraftPart part, Pose pose, Outline outline)
            {
                if (!(outline.Cast(pose.Own(from), pose.Turn.Inverse.Rotate(way)) is Outline.Hit hit) || hit.Distance >= nearest) return;
                nearest = hit.Distance;
                found = (part, pose.Point(hit.Point), pose.Turn.Rotate(hit.Normal));
            }
        }

        /// <summary>How high the lowest point of some parts is.</summary>
        public double Lowest(IEnumerable<CraftPart> parts) =>
            parts.Min(part => part.Pose.At.Y - _shelf.Outline(part.Spec).Reach(Vec3d.Zero, part.Pose.Turn.Inverse.Rotate(-Vec3d.UnitY)));
    }
}
