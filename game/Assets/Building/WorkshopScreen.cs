using System;
using System.Collections.Generic;
using System.Linq;
using SpaceRace.Flight;
using SpaceRace.Flying;
using SpaceRace.Menus;
using UnityEngine;
using UnityEngine.UIElements;

namespace SpaceRace.Building
{
    /// <summary>The parts list, the tools and the numbers round the edges of the VAB.</summary>
    public sealed class WorkshopScreen
    {
        private static readonly (string name, PartKind[] kinds)[] Groups =
        {
            ("Tanks", new[] { PartKind.Tank }), ("Engines", new[] { PartKind.Engine }), ("Couplers", new[] { PartKind.Decoupler }),
            ("Control", new[] { PartKind.Guidance, PartKind.Thrusters }), ("Aero", new[] { PartKind.Nose, PartKind.Fin, PartKind.Fairing }),
            ("Landing", new[] { PartKind.Leg }), ("Satellites", new[] { PartKind.Satellite }),
        };

        private readonly Workshop _shop;
        private readonly Dictionary<PartSpec, RenderTexture> _pictures;
        private readonly VisualElement _page, _groups = Widgets.Box("part-groups"), _tiles = Widgets.Box("part-tiles"), _about = Widgets.Box("part-about"),
            _tools = Widgets.Box("tools"), _numbers = Widgets.Box("sums"), _dots = Widgets.Box("dots"), _rockets = Widgets.Box("rockets");
        private readonly VisualElement _balance = Dot("balance"), _push = Dot("push");
        private readonly List<VisualElement> _ends = new List<VisualElement>();
        private readonly Label _hint = Widgets.Text("", "hint"), _said = Widgets.Text("", "said");
        private readonly TextField _name = new TextField { maxLength = 40 };
        private readonly Button _save;
        private string _group = Groups[0].name, _openedAs = "";
        private PartSpec? _told;
        private bool _sureToReplace;

        private IPanel Panel => _page.panel;
        public bool Typing => Panel.focusController.focusedElement is VisualElement focused && (focused == _name || _name.Contains(focused));

        public WorkshopScreen(Workshop shop, StyleSheet style, Dictionary<PartSpec, RenderTexture> pictures)
        {
            _shop = shop;
            _pictures = pictures;
            VisualElement root = MenuLook.NewScreen("VAB screen", 0).rootVisualElement;
            root.styleSheets.Add(style);
            _page = Through(Widgets.Box("page"));
            root.Add(_page);

            Through(_dots).Add(_push);
            _dots.Add(_balance);
            _page.Add(_dots);

            VisualElement list = Widgets.Box("part-list", Widgets.SidePanel(330, 306), Widgets.Sign("Parts", "parts-sign"), _groups, _tiles, _about);
            list.RegisterCallback<PointerDownEvent>(down => { if (down.button == 0) _shop.ThrowAway(); });
            _page.Add(list);

            _name.selectAllOnFocus = false;
            _name.RegisterValueChangedCallback(change => { _shop.Craft.Name = change.newValue; _sureToReplace = false; Refresh(); });
            _name.RegisterCallback<KeyDownEvent>(key => { if (key.keyCode == KeyCode.Return || key.keyCode == KeyCode.Escape) _name.Blur(); }, TrickleDown.TrickleDown);
            _save = Small("Save", Save);
            VisualElement files = Widgets.Box("files", _name, Widgets.Box("file-buttons", _save, Small("Open", ShowRockets), Small("New", () => OpenRocket(new Craft(""), "")),
                Small("Leave", () => LoadingScreen.Go(CareerGame.Home))), _said, _numbers);
            _page.Add(files);
            _page.Add(Through(_tools));
            _page.Add(_hint);
            _rockets.style.display = DisplayStyle.None;
            _page.Add(_rockets);
            ShowParts();
        }

        private static VisualElement Through(VisualElement thing)
        {
            thing.pickingMode = PickingMode.Ignore;
            return thing;
        }

        private static VisualElement Dot(string style)
        {
            VisualElement dot = Through(Widgets.Box("dot"));
            dot.AddToClassList(style);
            return dot;
        }

        /// <summary>It never takes the keyboard, because space and the letters turn parts.</summary>
        private static Button Small(string text, Action act, bool picked = false)
        {
            Button button = Widgets.Press(text, act, "small");
            button.focusable = false;
            button.EnableInClassList("pick", picked);
            return button;
        }

        /// <summary>Whether a point of the window has something of this screen on it, instead of the hall.</summary>
        public bool Covers(Vector2 mouse) => Panel.Pick(OnPanel(mouse)) != null;

        private Vector2 OnPanel(Vector2 window) => RuntimePanelUtils.ScreenToPanel(Panel, new Vector2(window.x, Screen.height - window.y));

        /// <summary>A click anywhere but the name gives the keys back to the hall.</summary>
        public void StopTyping(Vector2 mouse)
        {
            if (Typing && !(Panel.Pick(OnPanel(mouse)) is VisualElement clicked && _name.Contains(clicked))) _name.Blur();
        }

        public void Say(string text) => _said.text = text;

        private void ShowParts()
        {
            _groups.Clear();
            foreach (var (name, _) in Groups) _groups.Add(Small(name, () => { _group = name; ShowParts(); }, name == _group));
            _tiles.Clear();
            PartKind[] kinds = Groups.Single(group => group.name == _group).kinds;
            foreach (PartSpec spec in _pictures.Keys.Where(spec => kinds.Contains(spec.Kind)))
            {
                VisualElement picture = Through(Widgets.Box("tile-picture"));
                picture.style.backgroundImage = Background.FromRenderTexture(_pictures[spec]);
                VisualElement tile = Widgets.Box("tile", picture, Widgets.Text(spec.Name, "tile-name"));
                tile.name = spec.Id;
                tile.RegisterCallback<PointerDownEvent>(down =>
                {
                    if (down.button != 0) return;
                    // Otherwise the list under it would throw the part away again.
                    down.StopPropagation();
                    SettingsAtWork.Click();
                    _shop.Take(spec);
                });
                tile.RegisterCallback<PointerEnterEvent>(_ => About(spec));
                _tiles.Add(tile);
            }
        }

        /// <summary>Says what a part is, until another one is pointed at.</summary>
        public void Tell(PartSpec? spec)
        {
            if (spec != null && spec != _told) About(spec);
        }

        private void About(PartSpec spec)
        {
            _told = spec;
            _about.Clear();
            _about.Add(Widgets.Text(spec.Name, "about-name"));
            _about.Add(Line("Price", Instruments.Dollars(spec.Price)));
            _about.Add(Line(spec.Propellant > 0 ? "Weight, full" : "Weight", Weight(spec.Mass + spec.Propellant + (spec.Shell == null ? 0 : spec.Shell.Mass))));
            if (spec.Engine != null)
            {
                _about.Add(Line("Push at sea level", FormattableString.Invariant($"{spec.Engine.FullThrust(101_325) / 1000:F0} kN")));
                _about.Add(Line("Push in space", FormattableString.Invariant($"{spec.Engine.FullThrust(0) / 1000:F0} kN")));
            }
            if (spec.Leg != null) _about.Add(Line("Lands at up to", FormattableString.Invariant($"{spec.Leg.MaxDescentSpeed:F0} m/s")));
        }

        private static VisualElement Line(string name, string value) => Widgets.Box("line", Widgets.Text(name, "line-name"), Widgets.Text(value, "line-value"));

        private static string Weight(double kilograms) => kilograms < 1000 ? FormattableString.Invariant($"{kilograms:F0} kg") : FormattableString.Invariant($"{kilograms / 1000:F1} t");

        public void Refresh()
        {
            _tools.Clear();
            foreach (Tool tool in new[] { Tool.Place, Tool.Move, Tool.Turn }) _tools.Add(Small(tool.ToString(), () => _shop.Use(tool), _shop.Tool == tool));
            _tools.Add(Widgets.Box("tool-gap"));
            _tools.Add(Small($"Symmetry {_shop.Copies}", () => _shop.NextSymmetry(1), _shop.Copies > 1));
            _tools.Add(Small("Snap", _shop.SwitchSnap, _shop.Snaps));
            _tools.Add(Small("Fairings", _shop.SwitchShells, _shop.ShellsOn));
            _tools.Add(Widgets.Box("tool-gap"));
            _tools.Add(Small("Undo", _shop.Undo));
            _tools.Add(Small("Redo", _shop.Redo));
            _name.SetValueWithoutNotify(_shop.Craft.Name);
            _save.text = _sureToReplace ? "Replace it" : "Save";

            CraftSums sums = _shop.Sums;
            _numbers.Clear();
            int loose = _shop.Craft.Parts.Count - _shop.Craft.Rocket.Count;
            _numbers.Add(Line("Parts", _shop.Craft.Rocket.Count.ToString()));
            if (loose > 0) _numbers.Add(Line("Loose, not in the rocket", loose.ToString()));
            _numbers.Add(Line("Cost, empty", Instruments.Dollars(sums.Price)));
            _numbers.Add(Line("Weight, full", Weight(sums.Mass)));
            _numbers.Add(Line("Height", FormattableString.Invariant($"{sums.Height:F1} m")));
            if (sums.Thrust > 0) _numbers.Add(Line("Push for its weight", FormattableString.Invariant($"{sums.ThrustToWeight:F2}")));
            _numbers.Add(Key("balance", "Where it balances"));
            _numbers.Add(Key("push", "Where the engines push"));

            static VisualElement Key(string style, string text)
            {
                VisualElement dot = Dot(style);
                dot.AddToClassList("in-key");
                return Widgets.Box("key-line", dot, Widgets.Text(text, "line-name"));
            }
        }

        /// <summary>Puts the dots over the rocket and says which keys work. Every frame.</summary>
        public void Follow()
        {
            CraftSums sums = _shop.Sums;
            Put(_balance, sums.Mass > 0 ? sums.Balance : (Vec3d?)null);
            Put(_push, sums.Thrust > 0 ? sums.PushedAt : (Vec3d?)null);
            List<PartEnd> ends = _shop.Hand == null || _shop.Hand.First.OnSide ? new List<PartEnd>() : _shop.Craft.FreeEnds().ToList();
            while (_ends.Count < ends.Count)
            {
                VisualElement dot = Dot("end");
                _dots.Insert(0, dot);
                _ends.Add(dot);
            }
            for (int i = 0; i < _ends.Count; i++) Put(_ends[i], i < ends.Count ? ends[i].At : (Vec3d?)null);

            string hint = _shop.Hand != null ? "Click to put it down.  Q E W S A D turn it, with Shift a little.  X symmetry.  C snap.  Delete throws it away.  Esc puts it back."
                : _shop.Tool != Tool.Place ? "Click a part, then pull a handle.  C switches snapping.  1 goes back to placing."
                : _shop.Craft.Parts.Count == 0 ? "Pick a part from the list to start."
                : "Click a part to pick it up, or Alt-click to copy it.  Right-drag looks round.  Scroll goes up and down, Shift-scroll closer.";
            if (_hint.text != hint) _hint.text = hint;
        }

        private void Put(VisualElement dot, Vec3d? at)
        {
            dot.style.opacity = at == null ? 0 : 1;
            if (at == null) return;
            Vector2 place = OnPanel(_shop.OnLens(at.Value));
            dot.style.translate = new Translate(place.x, place.y);
        }

        private void Save()
        {
            _shop.PutBack();
            Craft craft = _shop.Craft;
            if (craft.Parts.Count == 0)
            {
                Say("There's nothing to save yet.");
                return;
            }
            if (SavedRockets.Problem(craft.Name) is string problem)
            {
                Say(problem);
                return;
            }
            if (SavedRockets.Exists(craft.Name) && craft.Name != _openedAs && !_sureToReplace)
            {
                _sureToReplace = true;
                Say($"You already have a rocket called {craft.Name}.");
                Refresh();
                return;
            }
            SavedRockets.Save(craft);
            _openedAs = craft.Name;
            _sureToReplace = false;
            Say($"Saved {craft.Name}.");
            Refresh();
        }

        private void ShowRockets()
        {
            _rockets.Clear();
            _rockets.style.display = DisplayStyle.Flex;
            var names = new ScrollView();
            foreach (string name in SavedRockets.Names) names.Add(Small(name, () => TryOpen(name)));
            if (names.childCount == 0) names.Add(Widgets.Text("You haven't saved a rocket yet.", "line-name"));
            VisualElement stock = Widgets.Box("stock");
            foreach (string id in CareerGame.Parts.DesignIds) stock.Add(Small(CareerGame.Parts.Design(id).Name, () => OpenRocket(SavedRockets.OpenStock(id), "")));
            _rockets.Add(Widgets.Text("Your rockets", "about-name"));
            _rockets.Add(names);
            _rockets.Add(Widgets.Text("Stock rockets", "about-name"));
            _rockets.Add(stock);
            _rockets.Add(Small("Close", () => Back()));
        }

        private void TryOpen(string name)
        {
            try
            {
                OpenRocket(SavedRockets.Open(name), name);
            }
            catch (Exception e) when (SavedRockets.IsUnreadable(e))
            {
                Debug.LogException(e);
                Back();
                Say($"{name} can't be read. The file may be damaged.");
            }
        }

        private void OpenRocket(Craft craft, string savedAs)
        {
            Back();
            _openedAs = savedAs;
            _sureToReplace = false;
            Say("");
            _shop.Open(craft);
        }

        /// <summary>Closes the list of rockets. False when it wasn't open.</summary>
        public bool Back()
        {
            bool open = _rockets.style.display == DisplayStyle.Flex;
            _rockets.style.display = DisplayStyle.None;
            return open;
        }
    }
}
