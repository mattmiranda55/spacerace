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
    /// <summary>The parts on the left edge of the VAB, the stages on the right, and the tools between them.</summary>
    public sealed class WorkshopScreen
    {
        /// <summary>Seconds a message stays up.</summary>
        private const float Stays = 6;

        private static readonly (string name, string picture, PartKind[] kinds)[] Groups =
        {
            ("Tanks", "tank_medium_16", new[] { PartKind.Tank }), ("Engines", "engine_sl_16", new[] { PartKind.Engine }), ("Couplers", "decoupler_16", new[] { PartKind.Decoupler, PartKind.Adapter }),
            ("Control", "guidance_16", new[] { PartKind.Guidance, PartKind.Thrusters }), ("Aero", "nose_blunt_16", new[] { PartKind.Nose, PartKind.Fin, PartKind.Fairing }),
            ("Landing", "folding_leg_16", new[] { PartKind.Leg }), ("Satellites", "camera_bus_16", new[] { PartKind.Satellite }), ("Station", "station_node", new[] { PartKind.Station }),
        };

        private readonly Workshop _shop;
        private readonly Dictionary<PartSpec, RenderTexture> _pictures;
        private readonly VisualElement _page, _groups = Widgets.Box("part-groups"), _tiles = Widgets.Box("part-tiles"), _bin = Widgets.Box("bin", new Icon(Icon.Bin)),
            _files = Widgets.Box("files"), _tools = Widgets.Box("tools"), _numbers = Widgets.Box("sums"), _dots = Widgets.Box("dots"), _rockets = Widgets.Box("rockets"),
            _said = Widgets.Box("said"), _corner = Widgets.Box("corner");
        private readonly VisualElement _balance = Dot("balance"), _push = Dot("push"), _air = Dot("air");
        private readonly List<VisualElement> _ends = new List<VisualElement>();
        private readonly TextField _name = new TextField { maxLength = 40 };
        private readonly Tag _tag;
        private readonly StageStack _stack;
        private readonly SplitRocket _split;
        private string _group = Groups[0].name, _openedAs = "";
        private float _saidUntil;

        private IPanel Panel => _page.panel;
        public bool Typing => Panel.focusController.focusedElement is VisualElement focused && (focused == _name || _name.Contains(focused));

        public WorkshopScreen(Workshop shop, StyleSheet style, PartShelf shelf)
        {
            _shop = shop;
            _pictures = PartPictures.Take(CareerGame.Parts.Parts, shelf);
            VisualElement root = MenuLook.NewScreen("VAB screen", 0).rootVisualElement;
            root.styleSheets.Add(style);
            _page = Through(Widgets.Box("page"));
            root.Add(_page);
            _tag = new Tag(_page);

            Through(_dots).Add(_push);
            _dots.Add(_air);
            _dots.Add(_balance);
            _page.Add(_dots);

            _page.Add(Widgets.Box("part-list", _groups, _tiles));
            _bin.RegisterCallback<PointerDownEvent>(down => { if (down.button == 0) _shop.ThrowAway(); });
            _page.Add(_bin);

            _name.selectAllOnFocus = false;
            _name.textEdition.placeholder = "Rocket name";
            _name.RegisterValueChangedCallback(change => { _shop.Craft.Name = change.newValue; Say(""); });
            _name.RegisterCallback<KeyDownEvent>(key => { if (key.keyCode == KeyCode.Return || key.keyCode == KeyCode.Escape) _name.Blur(); }, TrickleDown.TrickleDown);
            Through(_files).Add(_name);
            _files.Add(Round("Save", Icon.Save, Side.Below, () => Save(false)));
            _files.Add(Round("Open", Icon.Open, Side.Below, ShowRockets));
            _files.Add(Round("New", Icon.New, Side.Below, () => OpenRocket(new Craft(""), "")));
            _page.Add(_files);
            _page.Add(_said);
            _page.Add(_rockets);
            _page.Add(Through(_tools));
            _page.Add(_numbers);

            _stack = new StageStack(shop, _tag, _pictures);
            _split = new SplitRocket(shop, shelf);
            _page.Add(_stack.Root);
            _page.Add(_split.Root);
            _page.Add(Through(_corner));
            Say("");
            Back();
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
        private static Button Small(string text, Action act)
        {
            Button button = Widgets.Press(text, act, "small");
            button.focusable = false;
            return button;
        }

        /// <param name="key">What to press instead, for the name tag, or "".</param>
        private Button Round(string name, string icon, Side side, Action act, bool picked = false, string key = "")
        {
            Button button = Widgets.Press("", act, "round");
            button.name = name;
            button.focusable = false;
            button.EnableInClassList("pick", picked);
            if (icon != "") button.Add(new Icon(icon));
            _tag.Name(button, key == "" ? name : $"{name}  {key}", side);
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

        /// <param name="answer">A button after the message, or null.</param>
        public void Say(string text, Button? answer = null)
        {
            _said.Clear();
            _said.style.display = text == "" ? DisplayStyle.None : DisplayStyle.Flex;
            _said.Add(Widgets.Text(text, "said-text"));
            if (answer != null) _said.Add(answer);
            _saidUntil = answer == null && text != "" ? Time.unscaledTime + Stays : float.PositiveInfinity;
        }

        private void ShowParts()
        {
            _groups.Clear();
            foreach (var (name, picture, _) in Groups)
            {
                Button group = Widgets.Press("", () => { _group = name; ShowParts(); }, "group");
                group.name = name;
                group.focusable = false;
                group.EnableInClassList("pick", name == _group);
                group.Add(Picture(CareerGame.Parts.Part(picture), "group-picture"));
                _tag.Name(group, name, Side.Right);
                _groups.Add(group);
            }
            _tiles.Clear();
            PartKind[] kinds = Groups.Single(group => group.name == _group).kinds;
            foreach (PartSpec spec in _pictures.Keys.Where(spec => kinds.Contains(spec.Kind)))
            {
                VisualElement tile = Widgets.Box("tile", Picture(spec, "tile-picture"));
                tile.name = spec.Id;
                tile.RegisterCallback<PointerDownEvent>(down =>
                {
                    if (down.button != 0) return;
                    SettingsAtWork.Click();
                    _shop.Take(spec);
                });
                _tag.Name(tile, spec.Name, Side.Right);
                _tiles.Add(tile);
            }
        }

        private VisualElement Picture(PartSpec spec, string style)
        {
            VisualElement picture = Through(Widgets.Box(style));
            picture.style.backgroundImage = Background.FromRenderTexture(_pictures[spec]);
            return picture;
        }

        private static string Weight(double kilograms) => kilograms < 1000 ? FormattableString.Invariant($"{kilograms:F0} kg") : FormattableString.Invariant($"{kilograms / 1000:F1} t");

        public void Refresh()
        {
            _tools.Clear();
            _tools.Add(Round("Place", Icon.Place, Side.Above, () => _shop.Use(Tool.Place), _shop.Tool == Tool.Place, "1"));
            _tools.Add(Round("Move", Icon.Move, Side.Above, () => _shop.Use(Tool.Move), _shop.Tool == Tool.Move, "2"));
            _tools.Add(Round("Turn", Icon.Turn, Side.Above, () => _shop.Use(Tool.Turn), _shop.Tool == Tool.Turn, "3"));
            _tools.Add(Widgets.Box("tool-gap"));
            Button symmetry = Round("Symmetry", "", Side.Above, () => _shop.NextSymmetry(1), _shop.Copies > 1, "X");
            symmetry.Add(Widgets.Text($"x{_shop.Copies}", "copies"));
            _tools.Add(symmetry);
            _tools.Add(Round("Snap", Icon.Snap, Side.Above, _shop.SwitchSnap, _shop.Snaps, "C"));
            _tools.Add(Round("Fairings", Icon.Fairing, Side.Above, _shop.SwitchShells, _shop.ShellsOn, "V"));
            _tools.Add(Widgets.Box("tool-gap"));
            Button undo = Round("Undo", Icon.Undo, Side.Above, _shop.Undo), redo = Round("Redo", Icon.Redo, Side.Above, _shop.Redo);
            undo.EnableInClassList("spent", !_shop.CanUndo);
            redo.EnableInClassList("spent", !_shop.CanRedo);
            _tools.Add(undo);
            _tools.Add(redo);
            _name.SetValueWithoutNotify(_shop.Craft.Name);

            CraftSums sums = _shop.Sums;
            _numbers.Clear();
            _numbers.style.display = sums.Mass > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            foreach (string number in new[] { FormattableString.Invariant($"{sums.Height:F1} m"), Weight(sums.Mass), Instruments.Dollars(sums.Price) }) _numbers.Add(Widgets.Text(number, "sum"));
            ShowStages();
        }

        private void ShowStages()
        {
            bool split = Settings.SplitRocket.On;
            _corner.Clear();
            _corner.Add(Round("Launch", Icon.Launch, Side.Below, Launch, true));
            _corner.Add(Round(split ? "Icon stack" : "Split rocket", split ? Icon.Stack : Icon.Split, Side.Below, () => { Settings.SplitRocket.On = !split; ShowStages(); }));
            _corner.Add(Round("Leave", Icon.Leave, Side.Below, () => LoadingScreen.Go(CareerGame.Home)));
            _page.EnableInClassList("splits", split);
            if (split) _split.Show(_shop.Craft, _shop.Staging);
            else _stack.Show(_shop.Staging);
        }

        /// <summary>Puts the dots over the rocket. Every frame.</summary>
        public void Follow()
        {
            CraftSums sums = _shop.Sums;
            Put(_balance, sums.Mass > 0 ? sums.Balance : (Vec3d?)null);
            Put(_push, sums.Thrust > 0 ? sums.PushedAt : (Vec3d?)null);
            Put(_air, sums.Mass > 0 ? sums.AirAt : (Vec3d?)null);
            List<PartEnd> ends = _shop.Hand == null || _shop.Hand.First.OnSide ? new List<PartEnd>() : _shop.Craft.FreeEnds().ToList();
            while (_ends.Count < ends.Count)
            {
                VisualElement dot = Dot("end");
                _dots.Insert(0, dot);
                _ends.Add(dot);
            }
            for (int i = 0; i < _ends.Count; i++) Put(_ends[i], i < ends.Count ? ends[i].At : (Vec3d?)null);
            _page.EnableInClassList("holding", _shop.Hand != null);
            if (Time.unscaledTime > _saidUntil) Say("");
        }

        private void Put(VisualElement dot, Vec3d? at)
        {
            dot.style.opacity = at == null ? 0 : 1;
            if (at == null) return;
            Vector2 place = OnPanel(_shop.OnLens(at.Value));
            dot.style.translate = new Translate(place.x, place.y);
        }

        private void Launch()
        {
            _shop.PutBack();
            Craft craft = _shop.Craft;
            if (craft.Rocket.Count == 0) Say("There's nothing to launch yet.");
            else if (craft.Rocket.All(part => part.Spec.Engine == null)) Say("It needs an engine before it can launch.");
            else
            {
                VabFlight.Go(new BuiltRocket(craft), CareerGame.WorkshopScene);
            }
        }

        private void Save(bool replace)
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
            if (SavedRockets.Exists(craft.Name) && craft.Name != _openedAs && !replace)
            {
                Say($"You already have a rocket called {craft.Name}.", Small("Replace it", () => Save(true)));
                return;
            }
            SavedRockets.Save(craft);
            _openedAs = craft.Name;
            Say("Saved.");
        }

        private void ShowRockets()
        {
            if (Back()) return;
            Say("");
            _rockets.Clear();
            _rockets.style.display = DisplayStyle.Flex;
            var names = new ScrollView();
            foreach (string name in SavedRockets.Names) names.Add(Small(name, () => TryOpen(name)));
            VisualElement stock = Widgets.Box("stock");
            foreach (string id in CareerGame.Parts.DesignIds) stock.Add(Small(CareerGame.Parts.Design(id).Name, () => OpenRocket(SavedRockets.OpenStock(id), "")));
            if (names.childCount > 0) _rockets.Add(names);
            _rockets.Add(stock);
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
