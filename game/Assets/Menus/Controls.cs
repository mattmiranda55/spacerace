using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.InputSystem;

namespace SpaceRace.Menus
{
    /// <summary>What a key can do in flight.</summary>
    public enum Act { Forward, Back, Left, Right, Run, Up, Down, LetGo, Swap, Autopilot, Assist, Faster, Engines, Legs, Fins, TryAgain, Sound, Leave, View, Cargo }

    /// <summary>Which key does what. No two acts share a key.</summary>
    public static class Controls
    {
        /// <summary>Esc pauses, and the numbers pick a practice flight.</summary>
        private static readonly Key[] Taken = { Key.Escape, Key.Digit1, Key.Digit2, Key.Digit3 };

        public static readonly IReadOnlyList<(Act act, string does, Key normal)> All = new[]
        {
            (Act.Forward, "Forward", Key.W),
            (Act.Back, "Back", Key.S),
            (Act.Left, "Left", Key.A),
            (Act.Right, "Right", Key.D),
            (Act.Run, "Run", Key.LeftShift),
            (Act.Up, "Throttle up or jump", Key.Space),
            (Act.Down, "Throttle down", Key.LeftCtrl),
            (Act.LetGo, "Next stage, grab or let go", Key.X),
            (Act.Autopilot, "Autopilot", Key.P),
            (Act.Assist, "Assist", Key.H),
            (Act.Faster, "Go faster", Key.T),
            (Act.Engines, "Use, next port or fewer engines", Key.E),
            (Act.Legs, "Legs or parachutes", Key.G),
            (Act.Fins, "Fins, belly first or turn a part", Key.F),
            (Act.Cargo, "Cargo door or nose hatch", Key.C),
            (Act.Swap, "Swap ship, booster or arm", Key.Tab),
            (Act.View, "Inside or outside", Key.V),
            (Act.TryAgain, "Try again", Key.R),
            (Act.Leave, "Leave", Key.B),
            (Act.Sound, "Sound", Key.M),
        };

        /// <summary>The ones that can't be changed.</summary>
        public static readonly IReadOnlyList<(string does, string name)> Fixed = new[] { ("Look around", "Mouse"), ("Pause", "Esc") };

        private static readonly Dictionary<Act, Setting> Bound = All.ToDictionary(a => a.act, a => new Setting("Key " + a.act, (int)a.normal));

        private static Key KeyFor(Act act) => (Key)Bound[act].Value;
        private static bool IsCtrl(Key key) => key == Key.LeftCtrl || key == Key.RightCtrl;

        public static bool Held(this Keyboard keys, Act act) =>
            IsCtrl(KeyFor(act)) ? keys.leftCtrlKey.isPressed || keys.rightCtrlKey.isPressed : keys[KeyFor(act)].isPressed;

        public static bool Pressed(this Keyboard keys, Act act) =>
            IsCtrl(KeyFor(act)) ? keys.leftCtrlKey.wasPressedThisFrame || keys.rightCtrlKey.wasPressedThisFrame : keys[KeyFor(act)].wasPressedThisFrame;

        /// <summary>1 for one key, -1 for the other, and 0 for neither or both.</summary>
        public static double Between(this Keyboard keys, Act less, Act more) => (keys.Held(more) ? 1 : 0) - (keys.Held(less) ? 1 : 0);

        /// <summary>What's printed on the key, on the keyboard in use.</summary>
        public static string Name(Act act) => IsCtrl(KeyFor(act)) ? "Ctrl" : Keyboard.current[KeyFor(act)].displayName;

        /// <summary>The four keys that lean the rocket.</summary>
        public static string Lean => $"{Name(Act.Forward)} {Name(Act.Left)} {Name(Act.Back)} {Name(Act.Right)}";

        /// <summary>What to print on key caps, with what each key does.</summary>
        public static (string key, string does)[] Caps((string, string)[] first, params (Act act, string does)[][] rest) =>
            first.Concat(rest.SelectMany(list => list).Select(k => (Name(k.act), k.does))).ToArray();

        public static bool CanUse(Key key) => !Taken.Contains(key);

        /// <summary>Whatever had this key before gets the old one in return.</summary>
        public static void Change(Act act, Key key)
        {
            if (!CanUse(key)) throw new ArgumentException($"{key} is taken.");
            if (IsCtrl(key)) key = Key.LeftCtrl;
            foreach (Setting other in Bound.Values)
                if (other.Value == (int)key) other.Value = Bound[act].Value;
            Bound[act].Value = (int)key;
        }

        public static void Reset()
        {
            foreach (Setting key in Bound.Values) key.Value = key.Normal;
        }
    }
}
