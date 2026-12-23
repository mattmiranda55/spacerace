using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace SpaceRace.Building
{
    public enum Side { Right, Left, Above, Below }

    /// <summary>The one name tag of the VAB. It shows beside whatever the mouse is on.</summary>
    public sealed class Tag
    {
        private readonly Label _tag = Menus.Widgets.Text("", "tag");
        private VisualElement? _on;

        public Tag(VisualElement page) { page.Add(_tag); }

        public void Name(VisualElement thing, string name, Side side)
        {
            thing.RegisterCallback<PointerEnterEvent>(_ => Show(thing, name, side));
            thing.RegisterCallback<PointerLeaveEvent>(_ => { if (_on == thing) Hide(); });
            thing.RegisterCallback<PointerDownEvent>(_ => Hide(), TrickleDown.TrickleDown);
            thing.RegisterCallback<DetachFromPanelEvent>(_ => { if (_on == thing) Hide(); });
        }

        private void Show(VisualElement thing, string name, Side side)
        {
            // Something is being dragged past it.
            if (thing.panel.GetCapturingElement(PointerId.mousePointerId) != null) return;
            _on = thing;
            _tag.text = name;
            _tag.BringToFront();
            Rect around = _tag.parent.WorldToLocal(thing.worldBound);
            (float x, float y, float left, float up) = side switch
            {
                Side.Right => (around.xMax + 8, around.center.y, 0, -50),
                Side.Left => (around.xMin - 8, around.center.y, -100, -50),
                Side.Above => (around.center.x, around.yMin - 8, -50, -100),
                Side.Below => (around.center.x, around.yMax + 8, -50, 0),
                _ => throw new ArgumentOutOfRangeException(nameof(side)),
            };
            _tag.style.left = x;
            _tag.style.top = y;
            _tag.style.translate = new Translate(Length.Percent(left), Length.Percent(up));
            _tag.style.display = DisplayStyle.Flex;
        }

        private void Hide()
        {
            _on = null;
            _tag.style.display = DisplayStyle.None;
        }
    }
}
