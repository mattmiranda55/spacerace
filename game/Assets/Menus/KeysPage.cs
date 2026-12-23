using System.Linq;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UIElements;

namespace SpaceRace.Menus
{
    /// <summary>Every key in flight. Click one, then press the key to use instead.</summary>
    public sealed class KeysPage : VisualElement, IBacksOut
    {
        private const string Help = "Click a key to change it. A key that's already in use swaps with it.";

        private readonly VisualElement _keys = Widgets.Box("keys");
        private readonly Label _help = Widgets.Text(Help, "help");
        private Act? _waitingFor;

        public KeysPage(MenuPages pages)
        {
            Add(Widgets.SidePanel(1080, 960));
            Add(Widgets.Sign("Keys", "keys-sign"));
            Add(_help);
            Add(_keys);
            Add(Widgets.Box("foot",
                Widgets.Pill("Done", "", () => { _waitingFor = null; pages.Back(); }, "pick", "done"),
                Widgets.Pill("Reset keys", "", () => { Controls.Reset(); Wait(null); }, "plain")));
            Show();
            schedule.Execute(Listen).Every(0);
        }

        public bool BackOut()
        {
            if (_waitingFor == null) return false;
            Wait(null);
            return true;
        }

        private void Show()
        {
            _keys.Clear();
            foreach (var (act, does, _) in Controls.All)
            {
                bool waiting = act == _waitingFor;
                _keys.Add(Widgets.Box("key-row", Widgets.Text(does, "key-does"),
                    Widgets.Press(waiting ? "Press a key" : Controls.Name(act), () => Wait(act), "small", waiting ? "pick" : "key")));
            }
        }

        private void Wait(Act? act)
        {
            _waitingFor = act;
            _help.text = act == null ? Help : "Press the new key, or Esc to keep the old one.";
            Show();
        }

        private void Listen()
        {
            if (!(_waitingFor is Act act)) return;
            KeyControl? pressed = Keyboard.current.allKeys.FirstOrDefault(key => key != null && key.wasPressedThisFrame);
            if (pressed == null || pressed.keyCode == Key.Escape) return;
            if (!Controls.CanUse(pressed.keyCode))
            {
                _help.text = $"{pressed.displayName} picks a practice flight. Press another key.";
                return;
            }
            Controls.Change(act, pressed.keyCode);
            Wait(null);
        }
    }
}
