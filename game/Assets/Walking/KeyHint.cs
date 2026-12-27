using SpaceRace.Menus;
using UnityEngine.UIElements;

namespace SpaceRace.Walking
{
    /// <summary>One key at the bottom of the screen, for when there's something to use.</summary>
    public sealed class KeyHint
    {
        private readonly Label _key;

        public KeyHint()
        {
            _key = Widgets.Text("", "key-cap");
            VisualElement page = Widgets.Box("page", _key);
            page.pickingMode = PickingMode.Ignore;
            MenuLook.NewScreen("Key", -1).rootVisualElement.Add(page);
            Show(null);
        }

        public void Show(Act? act)
        {
            _key.style.display = act == null ? DisplayStyle.None : DisplayStyle.Flex;
            if (act is Act which) _key.text = Controls.Name(which);
        }
    }
}
