using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace SpaceRace.Menus
{
    /// <summary>The pieces every menu is made of.</summary>
    public static class Widgets
    {
        private const float Edge = 22;

        public static Label Text(string text, string style)
        {
            var label = new Label(text) { enableRichText = false, pickingMode = PickingMode.Ignore };
            label.AddToClassList(style);
            return label;
        }

        public static VisualElement Box(string style, params VisualElement[] inside)
        {
            var box = new VisualElement();
            box.AddToClassList(style);
            foreach (VisualElement thing in inside) box.Add(thing);
            return box;
        }

        /// <summary>A crooked orange sign with the page's name in script.</summary>
        public static VisualElement Sign(string text, string style)
        {
            VisualElement sign = Box("sign", new Drawn((painter, size) => Drawn.Polygon(painter, MenuLook.Orange,
                size * new Vector2(0.012f, 0.2f), size * new Vector2(0.985f, 0.02f), size * new Vector2(0.91f, 0.88f), size * new Vector2(0.09f, 0.98f))),
                Text(text, "sign-text"));
            sign.AddToClassList(style);
            return sign;
        }

        /// <summary>A panel down the left side with a leaning, mustard edge.</summary>
        /// <param name="top">How wide it is at the top of the screen.</param>
        public static VisualElement SidePanel(float top, float bottom) => new Drawn((painter, size) =>
        {
            Drawn.Polygon(painter, MenuLook.Teal, Vector2.zero, new Vector2(top, 0), new Vector2(bottom, size.y), new Vector2(0, size.y));
            Drawn.Polygon(painter, MenuLook.Mustard, new Vector2(top, 0), new Vector2(top + Edge, 0), new Vector2(bottom + Edge, size.y), new Vector2(bottom, size.y));
        });

        public static Button Press(string text, Action act, params string[] styles)
        {
            var button = new Button(() => { SettingsAtWork.Click(); act(); }) { text = text, enableRichText = false };
            foreach (string style in styles) button.AddToClassList(style);
            return button;
        }

        /// <param name="note">What it costs to press it, or "".</param>
        public static Button Pill(string text, string note, Action act, params string[] styles)
        {
            Button pill = Press(text, act, styles);
            pill.AddToClassList("pill");
            if (note != "") pill.Add(Text(note, "note"));
            return pill;
        }
    }
}
