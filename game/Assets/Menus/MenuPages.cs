using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace SpaceRace.Menus
{
    /// <summary>A page that can have something of its own to back out of.</summary>
    public interface IBacksOut
    {
        /// <summary>False when there was nothing, so the page itself should close.</summary>
        bool BackOut();
    }

    /// <summary>Menu pages, one on screen at a time. Going back returns to the one before.</summary>
    public sealed class MenuPages
    {
        private readonly UIDocument _document;
        private readonly Stack<VisualElement> _pages = new Stack<VisualElement>();

        public MenuPages(string name) { _document = MenuLook.NewScreen(name, 0); }

        public VisualElement Showing => _pages.Peek();

        public void Open(VisualElement page)
        {
            page.AddToClassList("page");
            _pages.Push(page);
            Show();
        }

        /// <summary>Does nothing on the first page. Says if it did anything.</summary>
        public bool Back()
        {
            if (_pages.Peek() is IBacksOut page && page.BackOut()) return true;
            if (_pages.Count == 1) return false;
            _pages.Pop();
            PlayerPrefs.Save();
            Show();
            return true;
        }

        public void Close() => Object.Destroy(_document.gameObject);

        private void Show()
        {
            VisualElement root = _document.rootVisualElement;
            root.Clear();
            root.Add(_pages.Peek());
        }
    }
}
