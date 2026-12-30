using UnityEngine;
using UnityEngine.UIElements;

namespace SpaceRace.Menus
{
    /// <summary>What every menu is drawn with. It's in Resources, because menus open in every scene.</summary>
    public sealed class MenuLook : ScriptableObject
    {
        public static readonly Color Teal = new Color32(0x08, 0x30, 0x3a, 255), Mustard = new Color32(0xf5, 0xb8, 0x2e, 255),
            Orange = new Color32(0xe4, 0x50, 0x2b, 255);

        public PanelSettings Panel = null!;
        public StyleSheet Style = null!;

        private static MenuLook? _look;

        private static MenuLook Look => _look != null ? _look : _look = Resources.Load<MenuLook>("Menu look");

        /// <summary>An empty screen on top of the scene. Higher orders go in front.</summary>
        public static UIDocument NewScreen(string name, int order) => Open(name, order, Look.Panel);

        /// <summary>An empty screen that's drawn into a picture, for something in the scene. Its panel settings are its own, and have to be destroyed with it.</summary>
        /// <param name="scale">How many of the picture's pixels one of the screen's own is.</param>
        public static UIDocument NewPicture(string name, RenderTexture picture, float scale)
        {
            PanelSettings panel = Instantiate(Look.Panel);
            panel.name = name;
            (panel.targetTexture, panel.scaleMode, panel.scale) = (picture, PanelScaleMode.ConstantPixelSize, scale);
            (panel.clearColor, panel.colorClearValue) = (true, Color.black);
            return Open(name, 0, panel);
        }

        private static UIDocument Open(string name, int order, PanelSettings panel)
        {
            var thing = new GameObject(name);
            thing.SetActive(false);
            var document = thing.AddComponent<UIDocument>();
            document.panelSettings = panel;
            document.sortingOrder = order;
            thing.SetActive(true);
            document.rootVisualElement.styleSheets.Add(Look.Style);
            return document;
        }
    }
}
