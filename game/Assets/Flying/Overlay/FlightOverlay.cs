using System;
using System.Collections.Generic;
using SpaceRace.Menus;
using UnityEngine;
using UnityEngine.UIElements;

namespace SpaceRace.Flying
{
    /// <summary>What's on screen in flight, laid out like a launch webcast: a craft in each bottom corner and the timeline between them.</summary>
    public sealed class FlightOverlay
    {
        public static readonly Color Cream = new Color32(247, 246, 239, 255), Faint = new Color32(247, 246, 239, 72), Dark = new Color32(17, 30, 38, 255);

        private readonly VisualElement _root;
        private readonly VisualElement _keys = Widgets.Box("overlay-keys"), _darker = Widgets.Box("overlay-shade");
        /// <summary>All that's along the bottom.</summary>
        private readonly VisualElement _dials = Widgets.Box("overlay");
        private readonly Label _message = Widgets.Text("", "overlay-message");
        private string _keysShown = "";

        public readonly CraftPanel Left = new CraftPanel(false), Right = new CraftPanel(true);
        /// <summary>For someone with a jet pack, in the left one's place.</summary>
        public readonly CraftPanel Walker = new CraftPanel(false, "TO DOOR");
        /// <summary>For a capsule close to a station, in the right one's place.</summary>
        public readonly CraftPanel Docking = new CraftPanel(true, "TO PORT");
        /// <summary>For a station's robot arm with an empty hand, in the same place.</summary>
        public readonly CraftPanel Arm = new CraftPanel(true, "TO POST"), Ride = new CraftPanel(true, "TO HATCH");
        private readonly VisualElement _black = Widgets.Box("overlay-black");
        /// <summary>How long it takes to go black, in seconds.</summary>
        private const float Blinks = 0.25f;
        public readonly PathPanel Path = new PathPanel();
        public readonly TimelineArc Timeline = new TimelineArc();

        /// <param name="name">What this flight is called, under the clock.</param>
        public FlightOverlay(string name)
        {
            // Behind the pause screen.
            _root = MenuLook.NewScreen("Flight overlay", -10).rootVisualElement;
            _root.pickingMode = PickingMode.Ignore;
            VisualElement shade = Widgets.Box("overlay-shade"), top = Widgets.Box("overlay-top", _message);
            shade.style.backgroundImage = _darker.style.backgroundImage = Shade();
            Busy = false;
            VisualElement page = Widgets.Box("overlay", _dials, _keys, top);
            foreach (VisualElement part in new[] { _darker, shade, Left, Walker, Right, Docking, Arm, Ride, Path, Timeline }) _dials.Add(part);
            foreach (VisualElement box in new[] { page, _dials, shade, _darker, top, _keys }) box.pickingMode = PickingMode.Ignore;
            _root.Add(_black);
            _black.pickingMode = PickingMode.Ignore;
            _black.style.position = Position.Absolute;
            _black.style.left = _black.style.right = _black.style.top = _black.style.bottom = 0;
            _black.style.backgroundColor = Color.black;
            _black.style.opacity = 0;
            _black.style.transitionProperty = new List<StylePropertyName> { "opacity" };
            _black.style.transitionDuration = new List<TimeValue> { new TimeValue(Blinks) };
            _root.Add(page);
            Right.Hide();
            Walker.Hide();
            Docking.Hide();
            Arm.Hide();
            Ride.Hide();
            Path.style.display = DisplayStyle.None;
            Timeline.Name(name.ToUpperInvariant());
            Message("");
        }

        public bool Visible { set => _root.style.display = value ? DisplayStyle.Flex : DisplayStyle.None; }

        /// <summary>Everything along the bottom. It's in the way of screens in the game that tell the same.</summary>
        public bool Dials { set => _dials.style.display = value ? DisplayStyle.Flex : DisplayStyle.None; }

        /// <summary>It's on its way to black.</summary>
        public bool Blinking { get; private set; }

        /// <summary>Goes black for a moment, and does something while nobody sees it.</summary>
        public void Blink(Action unseen)
        {
            if (Blinking) return;
            Blinking = true;
            _black.style.opacity = 1;
            _black.schedule.Execute(() =>
            {
                unseen();
                Blinking = false;
                _black.style.opacity = 0;
            }).StartingIn((long)(Blinks * 1000) + 60);
        }

        /// <summary>For a view that this is hard to read over, like the capsule's buttons and white walls.</summary>
        public bool Busy
        {
            set
            {
                _darker.style.display = value ? DisplayStyle.Flex : DisplayStyle.None;
                _keys.EnableInClassList("overlay-keys-backed", value);
            }
        }

        /// <summary>One or more lines at the top, or "" for none.</summary>
        public void Message(string message)
        {
            _message.style.display = message == "" ? DisplayStyle.None : DisplayStyle.Flex;
            if (_message.text != message) _message.text = message;
        }

        /// <summary>The settings can hide them.</summary>
        public void Keys(params (string key, string act)[] keys)
        {
            string all = Settings.Hints.On ? string.Join("\n", keys) : "";
            if (all == _keysShown) return;
            _keysShown = all;
            _keys.Clear();
            _keys.style.display = all == "" ? DisplayStyle.None : DisplayStyle.Flex;
            if (all == "") return;
            foreach (var (key, act) in keys)
            {
                VisualElement row = Widgets.Box("overlay-key", Widgets.Text(act, "key-act"), Widgets.Text(key, "key-cap"));
                row.pickingMode = PickingMode.Ignore;
                _keys.Add(row);
            }
        }

        /// <summary>A point on a circle, by degrees clockwise from the top.</summary>
        public static Vector2 Around(Vector2 middle, float radius, float degrees) =>
            middle + new Vector2(Mathf.Sin(degrees * Mathf.Deg2Rad), -Mathf.Cos(degrees * Mathf.Deg2Rad)) * radius;

        /// <summary>Clear at the top and nearly black at the bottom, so white shows on any ground.</summary>
        private static Texture2D Shade()
        {
            const int tall = 64;
            var shade = new Texture2D(1, tall, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < tall; y++)
            {
                float down = 1 - y / (tall - 1f);
                shade.SetPixel(0, y, new Color(0.016f, 0.047f, 0.07f, 0.9f * Mathf.SmoothStep(0, 1, down * 1.15f)));
            }
            shade.Apply();
            return shade;
        }
    }
}
