using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace SpaceRace.Menus
{
    /// <summary>What to do with a flight that's standing still.</summary>
    public sealed class PausePage : VisualElement
    {
        /// <param name="when">How far into the flight it is.</param>
        /// <param name="leaving">Ways out of the flight, and what each one costs.</param>
        public PausePage(MenuPages pages, string when, Action resume, (string name, string note, Action act)? startAgain,
            IEnumerable<(string name, string note, Action act)> leaving)
        {
            Add(Widgets.Box("dim"));
            Add(Widgets.SidePanel(700, 580));
            Add(Widgets.Sign("Paused", "pause-sign"));
            Add(Widgets.Text(when, "when"));
            VisualElement choices = Widgets.Box("pause-choices", Widgets.Pill("Resume", "", resume, "pick"));
            if (startAgain is var (name, note, act)) choices.Add(Widgets.Pill(name, note, act, "plain"));
            choices.Add(Widgets.Pill("Settings", "", () => pages.Open(new SettingsPage(pages)), "plain"));
            choices.Add(Widgets.Pill("Controls", "", () => pages.Open(new KeysPage(pages)), "plain"));
            foreach (var way in leaving) choices.Add(Widgets.Pill(way.name, way.note, way.act, "plain"));
            Add(choices);
        }
    }
}
