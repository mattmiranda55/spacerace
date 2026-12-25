using System.Collections.Generic;
using System.Linq;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using SpaceRace.Menus;
using UnityEngine;
using UnityEngine.UIElements;
using Pose = SpaceRace.Flight.Pose;

namespace SpaceRace.Building
{
    /// <summary>The rocket pulled apart where it splits, with each stage's number there. Dropping a number on another one swaps them.</summary>
    public sealed class SplitRocket
    {
        private const int Width = 218, Height = 826, Finer = 2;
        private const float Gap = 44, Under = 52, Aside = 14, Biggest = 30, Badge = 19, HalfLine = 47;
        private static readonly Vector3 Studio = new Vector3(0, -500, 0);

        public readonly VisualElement Root = Widgets.Box("split");
        private readonly VisualElement _picture = Widgets.Box("split-picture");
        private readonly List<(int stage, VisualElement badge)> _badges = new List<(int, VisualElement)>();
        private readonly Workshop _shop;
        private readonly CraftModel _model;
        private readonly Camera _camera;

        public SplitRocket(Workshop shop, PartShelf shelf)
        {
            _shop = shop;
            _model = new CraftModel(shelf, "Split rocket");
            _model.Root.position = Studio;
            _camera = new GameObject("Split rocket camera").AddComponent<Camera>();
            _camera.enabled = false;
            _camera.orthographic = true;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = Color.clear;
            _camera.nearClipPlane = 1;
            _camera.farClipPlane = 200;
            _camera.targetTexture = new RenderTexture(Width * Finer, Height * Finer, 24, RenderTextureFormat.ARGB32) { name = "Split rocket", antiAliasing = 4 };
            _picture.style.backgroundImage = Background.FromRenderTexture(_camera.targetTexture);
            Root.Add(_picture);
        }

        public void Show(Craft craft, Staging staging)
        {
            _picture.Clear();
            _badges.Clear();
            IReadOnlyList<CraftPart> rocket = craft.Rocket;
            _model.Root.gameObject.SetActive(true);
            _picture.style.visibility = rocket.Count == 0 ? Visibility.Hidden : Visibility.Visible;
            if (rocket.Count == 0) return;

            Sections sections = staging.Sections;
            int gaps = sections.Cuts.Count(cut => Upward(cut.Decoupler)) + rocket.Count(Lifts), beside = sections.Cuts.All(cut => Upward(cut.Decoupler)) ? 0 : 2;
            _camera.transform.rotation = Quaternion.Euler(9, Facing(sections), 0);
            _model.Show(rocket, true);
            Rect whole = Seen();
            float scale = Mathf.Min(Biggest, (Width - Aside - beside * Gap) / whole.width, (Height - Under - Aside - gaps * Gap) / (whole.height + (float)sections.Cuts.Sum(cut => Rim(cut.Decoupler))));
            double gap = Gap / scale;

            var shifts = new Vec3d[sections.Count];
            foreach (Sections.Cut cut in sections.Cuts)
            {
                // Numbers go up from the start of the rocket, so the higher one is the side that isn't placed yet.
                Vec3d apartBy = cut.Decoupler.Split.Way * (gap + Rim(cut.Decoupler));
                if (cut.Above > cut.Below) shifts[cut.Above] = shifts[cut.Below] + apartBy;
                else shifts[cut.Below] = shifts[cut.Above] - apartBy;
            }
            List<CraftPart> apart = rocket.Select(part => part.With(new Pose(part.Pose.At + shifts[sections.Of(part)], part.Pose.Turn))).ToList();
            _model.Show(apart, true);
            var lifts = new Dictionary<int, double>();
            foreach (CraftPart fairing in apart.Where(Lifts))
            {
                double top = apart.Where(part => part.Id != fairing.Id).Select(part => fairing.Pose.Own(part.Pose.Point(new Vec3d(0, part.Spec.Length, 0))))
                    .Where(own => own.Y > 0 && own.Without(Vec3d.UnitY).Length < fairing.Spec.Diameter / 2).Select(own => own.Y).DefaultIfEmpty(fairing.Spec.Length).Max();
                lifts.Add(fairing.Id, top + gap);
                _model.LiftShell(fairing.Id, top + gap);
            }

            Rect seen = Seen();
            // Lifting the shell off can make it taller than the gaps alone would, and side boosters can end up behind each other.
            scale = Mathf.Min(scale, (Height - Under - Aside) / seen.height, (Width - Aside) / seen.width);
            _camera.orthographicSize = Height / 2f / scale;
            Transform lens = _camera.transform;
            lens.position = Studio + lens.right * seen.center.x + lens.up * (seen.yMin + (Height / 2f - Under) / scale) - lens.forward * 100;
            _camera.Render();
            _model.Root.gameObject.SetActive(false);

            for (int i = 0; i < staging.Stages.Count; i++) Mark(i, staging, sections, apart, lifts, gap);
        }

        /// <summary>How far a decoupler's own model reaches past its top, round the engine above.</summary>
        private double Rim(CraftPart decoupler) => decoupler.Spec.Sideways ? 0 : _model.Top(decoupler.Id) - decoupler.Spec.Length;

        /// <summary>The way the camera looks, in degrees round the rocket: so that boosters come off to the left and right.</summary>
        private static float Facing(Sections sections)
        {
            Sections.Cut? beside = sections.Cuts.FirstOrDefault(cut => !Upward(cut.Decoupler));
            if (beside == null) return 215;
            Vector3 way = ToUnity.Vector(beside.Decoupler.Split.Way);
            return Mathf.Atan2(-way.z, way.x) * Mathf.Rad2Deg;
        }

        /// <summary>Its fairing is thrown away. A nose that opens stays on its decoupler.</summary>
        private static bool Lifts(CraftPart part) => part.Spec.Shell != null && part.Spec.Shell.Jaws == null;

        private static bool Upward(CraftPart decoupler) => Mathf.Abs((float)decoupler.Split.Way.Y) > 0.7f;

        private void Mark(int stage, Staging staging, Sections sections, List<CraftPart> apart, Dictionary<int, double> lifts, double gap)
        {
            int[] ids = staging.Stages[stage].SelectMany(item => item.Parts).Select(part => part.Id).ToArray();
            List<CraftPart> own = apart.Where(part => ids.Contains(part.Id)).ToList();
            var split = new HashSet<int>();
            foreach (CraftPart part in own.Where(part => part.Spec.Kind == PartKind.Decoupler))
            {
                foreach (Sections.Cut cut in sections.Cuts.Where(cut => cut.Decoupler.Id == part.Id)) split.Add(cut.Above);
                Line(part.Split.At + part.Split.Way * (Rim(part) + gap / 2), Upward(part));
            }
            foreach (CraftPart part in own.Where(Lifts)) Line(part.Pose.Point(new Vec3d(0, lifts[part.Id] - gap / 2, 0)), true);
            foreach (var engines in own.Where(part => part.Spec.Engine != null && !split.Contains(sections.Of(part))).GroupBy(sections.Of))
            {
                List<Vector2> ends = engines.Select(part => OnPicture(part.Pose.At)).ToList();
                bool inGap = sections.Cuts.Any(cut => cut.Above == engines.Key && Upward(cut.Decoupler));
                Number(new Vector2(ends.Average(end => end.x) - (inGap ? HalfLine : 0), ends.Max(end => end.y) + (inGap ? Gap / 2 : Badge + 9)));
            }

            void Line(Vec3d at, bool across)
            {
                Vector2 middle = OnPicture(at);
                VisualElement line = new Drawn((painter, size) =>
                {
                    painter.strokeColor = MenuLook.Mustard;
                    painter.lineWidth = 4;
                    painter.BeginPath();
                    for (float x = 0; x < HalfLine * 2; x += 13)
                    {
                        float end = Mathf.Min(x + 8, HalfLine * 2);
                        painter.MoveTo(across ? new Vector2(x, 2) : new Vector2(2, x));
                        painter.LineTo(across ? new Vector2(end, 2) : new Vector2(2, end));
                    }
                    painter.Stroke();
                });
                line.style.left = middle.x - (across ? HalfLine : 2);
                line.style.top = middle.y - (across ? 2 : HalfLine);
                line.style.right = StyleKeyword.Auto;
                line.style.bottom = StyleKeyword.Auto;
                line.style.width = across ? HalfLine * 2 : 4;
                line.style.height = across ? 4 : HalfLine * 2;
                _picture.Insert(0, line);
                Number(middle + (across ? new Vector2(HalfLine + Badge - 4, 0) : new Vector2(0, 4 - HalfLine - Badge)));
            }

            void Number(Vector2 middle)
            {
                VisualElement badge = Widgets.Box("badge", Widgets.Text((stage + 1).ToString(), "badge-number"));
                badge.name = $"Split {stage + 1}";
                badge.style.left = Mathf.Clamp(middle.x, Badge + 2, Width - Badge - 2) - Badge;
                badge.style.top = middle.y - Badge;
                Drags(badge, stage, staging);
                badge.RegisterCallback<PointerEnterEvent>(_ => _shop.PointAt(ids));
                badge.RegisterCallback<PointerLeaveEvent>(_ => _shop.PointAt(new int[0]));
                _badges.Add((stage, badge));
                _picture.Add(badge);
            }
        }

        private void Drags(VisualElement badge, int stage, Staging staging)
        {
            Vector2 from = Vector2.zero;
            badge.RegisterCallback<PointerDownEvent>(down =>
            {
                if (down.button != 0) return;
                from = down.position;
                badge.BringToFront();
                badge.CapturePointer(down.pointerId);
            });
            badge.RegisterCallback<PointerMoveEvent>(moved =>
            {
                if (!badge.HasPointerCapture(moved.pointerId)) return;
                Vector2 by = (Vector2)moved.position - from;
                badge.style.translate = new Translate(by.x, by.y);
                int? other = At(moved.position);
                foreach ((int own, VisualElement one) in _badges) one.EnableInClassList("into", own == other);
            });
            badge.RegisterCallback<PointerUpEvent>(up =>
            {
                if (!badge.HasPointerCapture(up.pointerId)) return;
                int? other = At(up.position);
                badge.ReleasePointer(up.pointerId);
                if (other != null) _shop.Arrange(staging.WithSwapped(stage, other.Value));
            });
            badge.RegisterCallback<PointerCaptureOutEvent>(_ =>
            {
                badge.style.translate = StyleKeyword.Null;
                foreach ((int _, VisualElement one) in _badges) one.RemoveFromClassList("into");
            });

            int? At(Vector2 mouse)
            {
                foreach ((int own, VisualElement one) in _badges)
                    if (own != stage && (one.worldBound.center - mouse).magnitude < Badge * 1.4f) return own;
                return null;
            }
        }

        private Vector2 OnPicture(Vec3d at)
        {
            Vector3 place = _camera.WorldToViewportPoint(Studio + ToUnity.Vector(at));
            return new Vector2(place.x * Width, (1 - place.y) * Height);
        }

        /// <summary>What the model covers, in meters across and up from the studio's middle as the camera sees it.</summary>
        private Rect Seen()
        {
            Vector2 low = Vector2.positiveInfinity, high = Vector2.negativeInfinity;
            foreach (Renderer renderer in _model.Root.GetComponentsInChildren<Renderer>())
            {
                Bounds bounds = renderer.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = bounds.center + Vector3.Scale(bounds.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)) - Studio;
                    var seen = new Vector2(Vector3.Dot(corner, _camera.transform.right), Vector3.Dot(corner, _camera.transform.up));
                    low = Vector2.Min(low, seen);
                    high = Vector2.Max(high, seen);
                }
            }
            return Rect.MinMaxRect(low.x, low.y, high.x, high.y);
        }
    }
}
