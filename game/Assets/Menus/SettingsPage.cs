using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace SpaceRace.Menus
{
    /// <summary>Settings on a side panel. Every change counts at once.</summary>
    public sealed class SettingsPage : VisualElement
    {
        /// <summary>Seconds between knocks while the button volume slides.</summary>
        private const float KnockEvery = 0.15f;

        private readonly MenuPages _pages;
        private readonly Dictionary<string, Func<VisualElement[]>> _tabs;
        private readonly VisualElement _names = Widgets.Box("tabs"), _rows = Widgets.Box("rows");
        private string _open = "Sound";
        private float _knocked;

        public SettingsPage(MenuPages pages)
        {
            _pages = pages;
            _tabs = new Dictionary<string, Func<VisualElement[]>>
            {
                ["Sound"] = () => new[]
                {
                    Everything(),
                    Slide("Engines", Settings.Engines),
                    Slide("Wind", Settings.Wind),
                    Slide("Buttons", Settings.Buttons, Knock),
                    Switch("Silent in the background", Settings.QuietInBackground),
                },
                ["Picture"] = () => new[]
                {
                    Pick("Display", Settings.FullScreen, SettingsAtWork.SetWindow, ("Full screen", 1), ("Window", 0)),
                    Pick("Frame rate limit", Settings.FrameLimit, () => { }, ("60", 60), ("120", 120), ("No limit", Settings.NoLimit)),
                    Slide("Camera shake", Settings.Shake),
                },
                ["Controls"] = () => new[]
                {
                    Slide("Mouse speed", Settings.MouseSpeed),
                    Switch("Invert mouse up and down", Settings.InvertMouse),
                    Row("Keys", Widgets.Press("Change keys", () => _pages.Open(new KeysPage(_pages)), "small")),
                },
                ["Flying"] = () => new[]
                {
                    Switch("Start flights with assist on", Settings.Assist),
                    Switch("Show hints and keys", Settings.Hints),
                },
            };
            Add(Widgets.SidePanel(1080, 960));
            Add(Widgets.Sign("Settings", "settings-sign"));
            Add(_names);
            Add(_rows);
            Add(Widgets.Box("foot",
                Widgets.Pill("Done", "", () => _pages.Back(), "pick", "done"),
                Widgets.Pill("Reset all settings", "", Reset, "plain")));
            Show();
        }

        private void Show()
        {
            _names.Clear();
            foreach (string name in _tabs.Keys)
                _names.Add(Widgets.Pill(name, "", () => { _open = name; Show(); }, "tab", name == _open ? "pick" : "plain"));
            _rows.Clear();
            foreach (VisualElement row in _tabs[_open]()) _rows.Add(row);
        }

        private void Reset()
        {
            bool full = Settings.FullScreen.On;
            Settings.Reset();
            if (Settings.FullScreen.On != full) SettingsAtWork.SetWindow();
            Show();
        }

        /// <summary>Moving it also brings back sound that was turned off with a key in flight.</summary>
        private static VisualElement Everything()
        {
            VisualElement row = Slide("Everything", Settings.Everything, () => Settings.Sound.On = true);
            if (!Settings.Sound.On) row.Q<Label>(className: "number").text = "off";
            return row;
        }

        private void Knock()
        {
            if (Time.unscaledTime < _knocked + KnockEvery) return;
            _knocked = Time.unscaledTime;
            SettingsAtWork.Click();
        }

        private static VisualElement Slide(string name, Setting setting, Action? changed = null)
        {
            Label number = Widgets.Text(setting.Value.ToString(), "number");
            var slider = new SliderInt(0, 100) { value = setting.Value, fill = true };
            slider.RegisterValueChangedCallback(change =>
            {
                setting.Value = change.newValue;
                number.text = change.newValue.ToString();
                changed?.Invoke();
            });
            VisualElement row = Row(name, slider);
            row.AddToClassList("sliding");
            row.Add(number);
            return row;
        }

        private static VisualElement Switch(string name, Setting setting)
        {
            Button button = null!;
            button = Widgets.Press("", () =>
            {
                setting.On = !setting.On;
                button.EnableInClassList("on", setting.On);
            }, "switch");
            button.Add(Widgets.Box("knob"));
            button.EnableInClassList("on", setting.On);
            return Row(name, button);
        }

        private static VisualElement Pick(string name, Setting setting, Action changed, params (string name, int value)[] choices)
        {
            VisualElement buttons = Widgets.Box("choices");
            foreach (var (choice, value) in choices)
            {
                Button button = null!;
                button = Widgets.Press(choice, () =>
                {
                    setting.Value = value;
                    foreach (VisualElement other in buttons.Children()) other.EnableInClassList("pick", other == button);
                    changed();
                }, "small");
                button.EnableInClassList("pick", setting.Value == value);
                buttons.Add(button);
            }
            return Row(name, buttons);
        }

        private static VisualElement Row(string name, VisualElement control) => Widgets.Box("setting", Widgets.Text(name, "setting-name"), control);
    }
}
