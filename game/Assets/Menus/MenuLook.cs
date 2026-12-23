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

        /// <summary>An empty screen on top of the scene. Higher orders go in front.</summary>
        public static UIDocument NewScreen(string name, int order)
        {
            if (_look == null) _look = Resources.Load<MenuLook>("Menu look");
            var thing = new GameObject(name);
            thing.SetActive(false);
            var document = thing.AddComponent<UIDocument>();
            document.panelSettings = _look.Panel;
            document.sortingOrder = order;
            thing.SetActive(true);
            document.rootVisualElement.styleSheets.Add(_look.Style);
            return document;
        }
    }
}
