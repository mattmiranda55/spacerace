using SpaceRace.Menus;
using UnityEngine.UIElements;

namespace SpaceRace.Flying
{
    /// <summary>A number that changes all the time. Every digit has the same width, so it doesn't wobble.</summary>
    public sealed class Figures : VisualElement
    {
        private const float Digit = 0.6f, Mark = 0.29f;

        private readonly float _size;
        private string _shown = "";

        public Figures(float size, string style)
        {
            _size = size;
            pickingMode = PickingMode.Ignore;
            AddToClassList("figures");
            AddToClassList(style);
        }

        public void Show(string text)
        {
            if (text == _shown) return;
            while (childCount < text.Length)
            {
                Label label = Widgets.Text("", "figure");
                label.style.fontSize = _size;
                Add(label);
            }
            for (int i = 0; i < childCount; i++)
            {
                var label = (Label)this[i];
                bool used = i < text.Length;
                if (used && i < _shown.Length && _shown[i] == text[i]) continue;
                label.style.display = used ? DisplayStyle.Flex : DisplayStyle.None;
                if (!used) continue;
                label.text = text[i].ToString();
                label.style.width = _size * (char.IsLetterOrDigit(text[i]) || text[i] == '+' ? Digit : Mark);
            }
            _shown = text;
        }
    }
}
