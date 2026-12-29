using System.Linq;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UIElements;

namespace SpaceRace.Menus
{
    /// <summary>Every key there is. Click one, then press the key to use instead. One that's in use swaps with it.</summary>
    public sealed class KeysPage : VisualElement, IBacksOut
    {
        private readonly VisualElement _keys = Widgets.Box("keys");
        private Act? _waitingFor;

        public KeysPage(MenuPages pages)
        {
            Add(Widgets.SidePanel(1080, 960));
            Add(Widgets.Sign("Controls", "keys-sign"));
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
            foreach (var (does, name) in Controls.Fixed) _keys.Add(Widgets.Box("key-row", Widgets.Text(does, "key-does"), Widgets.Text(name, "key-fixed")));
        }

        private void Wait(Act? act)
        {
            _waitingFor = act;
            Show();
        }

        private void Listen()
        {
            if (!(_waitingFor is Act act)) return;
            KeyControl? pressed = Keyboard.current.allKeys.FirstOrDefault(key => key != null && key.wasPressedThisFrame);
            if (pressed == null || !Controls.CanUse(pressed.keyCode)) return;
            Controls.Change(act, pressed.keyCode);
            Wait(null);
        }
    }
}
