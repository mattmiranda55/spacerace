using System.Collections.Generic;
using System.Linq;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using SpaceRace.Menus;
using UnityEngine;
using UnityEngine.UIElements;

namespace SpaceRace.Building
{
    /// <summary>
    /// The stages as pictures up the right edge, the first at the bottom. A picture goes into another stage or between two,
    /// and a flag takes its whole stage along.
    /// </summary>
    public sealed class StageStack
    {
        private const float DragsAfter = 6, Tallest = 740, LetsGo = 160;

        public readonly VisualElement Root = Widgets.Box("stack");
        private readonly VisualElement _line = Widgets.Box("stack-line");
        private readonly List<VisualElement> _rows = new List<VisualElement>();
        private readonly Workshop _shop;
        private readonly Tag _tag;
        private readonly Dictionary<PartSpec, RenderTexture> _pictures;

        public StageStack(Workshop shop, Tag tag, Dictionary<PartSpec, RenderTexture> pictures)
        {
            _shop = shop; _tag = tag; _pictures = pictures;
            Root.pickingMode = PickingMode.Ignore;
            _line.pickingMode = PickingMode.Ignore;
            Root.RegisterCallback<GeometryChangedEvent>(_ => Root.style.scale = new Scale(Vector2.one * Mathf.Min(1, Tallest / Mathf.Max(1, Root.layout.height))));
        }

        public void Show(Staging staging)
        {
            Root.Clear();
            _rows.Clear();
            for (int i = 0; i < staging.Stages.Count; i++)
            {
                int stage = i;
                VisualElement flag = Flag(i + 1);
                flag.name = $"Stage {i + 1}";
                Lights(flag, staging.Stages[i].SelectMany(item => item.Parts));
                Drags(flag, () => Flag(stage + 1), (at, let) =>
                {
                    int before = Before(at.y);
                    if (let) _shop.Arrange(staging.WithStageMoved(stage, before));
                    else ShowLine(before);
                });

                VisualElement pictures = Widgets.Box("stack-parts");
                foreach (StageItem item in staging.Stages[i])
                {
                    VisualElement picture = Picture(item);
                    picture.name = $"Staged {item.Spec.Id}";
                    _tag.Name(picture, item.Spec.Name, Side.Left);
                    Lights(picture, item.Parts);
                    Drags(picture, () => Picture(item), (at, let) =>
                    {
                        int? into = Into(at.y);
                        if (let) _shop.Arrange(into == null ? staging.WithItemAlone(item, Before(at.y)) : staging.WithItemIn(item, into.Value));
                        else if (into == null) ShowLine(Before(at.y));
                        else ShowRow(into.Value);
                    });
                    pictures.Add(picture);
                }
                VisualElement row = Widgets.Box("stack-row", pictures, flag);
                _rows.Add(row);
                Root.Insert(0, row);
            }
            Root.Add(_line);
            ShowNothing();
        }

        private static VisualElement Flag(int number) => Widgets.Box("stack-flag", new Drawn((painter, size) => Drawn.Polygon(painter, MenuLook.Orange,
            Vector2.zero, new Vector2(size.x, size.y * 0.05f), new Vector2(size.x, size.y * 0.95f), new Vector2(0, size.y))), Widgets.Text(number.ToString(), "stack-number"));

        private VisualElement Picture(StageItem item)
        {
            VisualElement picture = Widgets.Box("stack-part");
            picture.style.backgroundImage = Background.FromRenderTexture(_pictures[item.Spec]);
            if (item.Parts.Count > 1) picture.Add(Widgets.Text(item.Parts.Count.ToString(), "stack-count"));
            return picture;
        }

        private void Lights(VisualElement thing, IEnumerable<CraftPart> parts)
        {
            int[] ids = parts.Select(part => part.Id).ToArray();
            thing.RegisterCallback<PointerEnterEvent>(_ => _shop.PointAt(ids));
            thing.RegisterCallback<PointerLeaveEvent>(_ => _shop.PointAt(new int[0]));
        }

        /// <param name="copy">Makes what goes along with the mouse, on top of everything.</param>
        /// <param name="move">Gets where the mouse is, and whether it let go there.</param>
        private void Drags(VisualElement thing, System.Func<VisualElement> copy, System.Action<Vector2, bool> move)
        {
            Vector2 from = Vector2.zero;
            VisualElement? ghost = null;
            thing.RegisterCallback<PointerDownEvent>(down =>
            {
                if (down.button != 0) return;
                from = down.position;
                thing.CapturePointer(down.pointerId);
            });
            thing.RegisterCallback<PointerMoveEvent>(moved =>
            {
                if (!thing.HasPointerCapture(moved.pointerId)) return;
                Vector2 by = (Vector2)moved.position - from;
                if (ghost == null)
                {
                    if (by.magnitude < DragsAfter) return;
                    ghost = copy();
                    ghost.AddToClassList("ghost");
                    ghost.pickingMode = PickingMode.Ignore;
                    ghost.style.width = thing.layout.width;
                    ghost.style.height = thing.layout.height;
                    Root.Add(ghost);
                    thing.AddToClassList("dragged");
                }
                Vector2 corner = Root.WorldToLocal(thing.worldBound.min + by);
                ghost.style.translate = new Translate(corner.x, corner.y);
                if (Near(moved.position)) move(moved.position, false);
                else ShowNothing();
            });
            thing.RegisterCallback<PointerUpEvent>(up =>
            {
                if (!thing.HasPointerCapture(up.pointerId)) return;
                bool moved = ghost != null && Near(up.position);
                thing.ReleasePointer(up.pointerId);
                if (moved) move(up.position, true);
            });
            thing.RegisterCallback<PointerCaptureOutEvent>(_ =>
            {
                ghost?.RemoveFromHierarchy();
                ghost = null;
                thing.RemoveFromClassList("dragged");
                ShowNothing();
            });
        }

        private bool Near(Vector2 at) => at.x > Root.worldBound.xMin - LetsGo;

        /// <summary>The stage a picture would go into, or null near the edge of one.</summary>
        private int? Into(float y)
        {
            int row = _rows.FindIndex(own => y > own.worldBound.yMin + own.worldBound.height * 0.2f && y < own.worldBound.yMax - own.worldBound.height * 0.2f);
            return row < 0 ? (int?)null : row;
        }

        private int Before(float y) => _rows.Count(row => row.worldBound.center.y > y);

        private void ShowNothing()
        {
            _line.style.display = DisplayStyle.None;
            foreach (VisualElement row in _rows) row.RemoveFromClassList("into");
        }

        private void ShowRow(int stage)
        {
            ShowNothing();
            _rows[stage].AddToClassList("into");
        }

        private void ShowLine(int before)
        {
            ShowNothing();
            _line.style.display = DisplayStyle.Flex;
            _line.style.top = before == _rows.Count ? _rows[before - 1].layout.yMin - 7 : _rows[before].layout.yMax + 2;
        }
    }
}
