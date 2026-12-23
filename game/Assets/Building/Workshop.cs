using System;
using System.Collections.Generic;
using System.Linq;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using SpaceRace.Flying;
using SpaceRace.Menus;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UIElements;
using Cursor = UnityEngine.Cursor;
using Pose = SpaceRace.Flight.Pose;

namespace SpaceRace.Building
{
    public enum Tool { Place, Move, Turn }

    /// <summary>The VAB. Parts are picked up with the mouse and stuck anywhere on the rocket, or end to end.</summary>
    public sealed class Workshop : MonoBehaviour
    {
        private const double FirstPartHeight = 14, LowestBottom = 1.2;
        /// <summary>Ends this near each other on screen join, on a screen 1,080 lines high.</summary>
        private const float JoinsWithin = 48;
        private const float DragsAfter = 12;
        private static readonly int[] Symmetries = { 1, 2, 3, 4, 6, 8 };
        private static readonly Color Joined = new Color(0.03f, 0.28f, 0.05f), Free = new Color(0.3f, 0.1f, 0.02f), Pointed = new Color(0.1f, 0.13f, 0.13f), Picked = new Color(0.22f, 0.15f, 0.01f);

        [SerializeField] private Camera _lens = null!;
        [SerializeField] private Light _sun = null!;
        [SerializeField] private Paints _paints = null!;
        [SerializeField] private StyleSheet _style = null!;

        /// <summary>A measuring run's own mouse and keyboard, so the real ones can't get in the way.</summary>
        public static Mouse? OnlyMouse;
        public static Keyboard? OnlyKeyboard;

        private readonly List<Craft> _undo = new List<Craft>(), _redo = new List<Craft>();
        private PartShelf _shelf = null!;
        private CraftModel _model = null!, _inHand = null!;
        private Handles _handles = null!;
        private WorkshopScreen _screen = null!;
        private Craft? _beforeDrag;
        private int _symmetry, _selected = -1;
        private int[] _pointedAt = new int[0];

        public Craft Craft { get; private set; } = new Craft("");
        public Staging Staging { get; private set; } = null!;
        public CraftSums Sums { get; private set; } = null!;
        public Hand? Hand { get; private set; }
        public Fit? Fit { get; private set; }
        public Tool Tool { get; private set; }
        public bool Snaps { get; private set; } = true;
        public bool ShellsOn { get; private set; } = true;
        public int Copies => Symmetries[_symmetry];
        public bool CanUndo => _undo.Count > 0;
        public bool CanRedo => _redo.Count > 0;
        public Camera Lens => _lens;
        public WorkshopCamera View { get; private set; } = null!;
        public Handles Handles => _handles;

        private void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            new WorkshopRoom(_lens, _sun, _paints);
            _shelf = new PartShelf(_paints);
            _model = new CraftModel(_shelf, "Rocket");
            _inHand = new CraftModel(_shelf, "In hand");
            _handles = new Handles(_lens, _paints);
            View = new WorkshopCamera(_lens);
            _screen = new WorkshopScreen(this, _style, _shelf);
            Craft? standing = SavedRockets.Standing(out string? problem);
            if (standing != null) Stand(standing);
            else Changed();
            if (problem != null) _screen.Say(problem);
        }

        private void OnDestroy()
        {
            // Null when the hall never opened, and then there's nothing new to keep.
            if (Sums != null) SavedRockets.LeaveStanding(Hand == null ? Craft : Hand.Before);
        }

        private void Update()
        {
            if (LoadingScreen.Showing) return;
            Mouse mouse = OnlyMouse ?? Mouse.current;
            Keyboard keys = OnlyKeyboard ?? Keyboard.current;
            Vector2 at = mouse.position.ReadValue();
            bool onScreen = _screen.Covers(at);
            if (mouse.leftButton.wasPressedThisFrame) _screen.StopTyping(at);
            if (!_screen.Typing && !_handles.Dragging) UseKeys(keys, at, onScreen);
            MoveCamera(mouse, keys, onScreen);
            View.Move(Time.unscaledDeltaTime);
            if (Hand != null) Hold(mouse, at, onScreen);
            else if (Tool == Tool.Place) Point(mouse, keys, at, onScreen);
            else Handle(mouse, at, onScreen);
            _screen.Follow();
        }

        private void MoveCamera(Mouse mouse, Keyboard keys, bool onScreen)
        {
            Vector2 moved = mouse.delta.ReadValue();
            if (mouse.rightButton.isPressed) View.Turn(moved * 0.22f);
            if (mouse.middleButton.isPressed) View.Climb(-moved.y * 0.0012f);
            float roll = onScreen ? 0 : Mathf.Clamp(mouse.scroll.ReadValue().y, -3, 3);
            if (keys.shiftKey.isPressed || keys.ctrlKey.isPressed) View.Near(-roll * 0.09f);
            else View.Climb(roll * 0.06f);
            if (_screen.Typing) return;
            float time = Time.unscaledDeltaTime;
            View.Climb((Down(keys.upArrowKey) - Down(keys.downArrowKey)) * 0.7f * time);
            View.Turn(new Vector2((Down(keys.leftArrowKey) - Down(keys.rightArrowKey)) * 100 * time, 0));
            View.Near((Down(keys.minusKey) - Down(keys.equalsKey)) * 1.2f * time);

            static float Down(KeyControl key) => key.isPressed ? 1 : 0;
        }

        private void UseKeys(Keyboard keys, Vector2 at, bool onScreen)
        {
            bool shift = keys.shiftKey.isPressed;
            if (keys.ctrlKey.isPressed || keys.leftCommandKey.isPressed || keys.rightCommandKey.isPressed)
            {
                if (keys.zKey.wasPressedThisFrame && !shift) Undo();
                else if (keys.yKey.wasPressedThisFrame || keys.zKey.wasPressedThisFrame) Redo();
                return;
            }
            if (keys.xKey.wasPressedThisFrame) NextSymmetry(shift ? -1 : 1);
            if (keys.cKey.wasPressedThisFrame) SwitchSnap();
            if (keys.vKey.wasPressedThisFrame) SwitchShells();
            if (keys.digit1Key.wasPressedThisFrame) Use(Tool.Place);
            if (keys.digit2Key.wasPressedThisFrame) Use(Tool.Move);
            if (keys.digit3Key.wasPressedThisFrame) Use(Tool.Turn);
            if (keys.escapeKey.wasPressedThisFrame && !_screen.Back()) PutBack();
            if (keys.deleteKey.wasPressedThisFrame || keys.backspaceKey.wasPressedThisFrame)
            {
                if (Hand != null) ThrowAway();
                else if (Tool != Tool.Place && _selected >= 0) Remove(_selected);
                else if (!onScreen && Under(at) is (CraftPart part, _, _)) Remove(part.Id);
            }
            if (Hand == null) return;
            double turn = (shift ? 5 : 90) * Constants.Degree;
            Vec3d right = Squared(_lens.transform.right), ahead = Squared(_lens.transform.forward);
            if (keys.qKey.wasPressedThisFrame) Twist(Vec3d.UnitY, turn);
            if (keys.eKey.wasPressedThisFrame) Twist(Vec3d.UnitY, -turn);
            if (keys.wKey.wasPressedThisFrame) Twist(right, -turn);
            if (keys.sKey.wasPressedThisFrame) Twist(right, turn);
            if (keys.aKey.wasPressedThisFrame) Twist(ahead, -turn);
            if (keys.dKey.wasPressedThisFrame) Twist(ahead, turn);
            if (keys.spaceKey.wasPressedThisFrame) Hand.Twist = Quatd.Identity;
        }

        private void Twist(Vec3d axis, double angle) => Hand!.Twist = (Quatd.FromAxisAngle(axis, angle) * Hand.Twist).Normalized;

        /// <summary>The level direction nearest to one of the camera's, so turns come out square.</summary>
        private static Vec3d Squared(Vector3 way) => ToUnity.Back(Mathf.Abs(way.x) > Mathf.Abs(way.z) ? new Vector3(Mathf.Sign(way.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(way.z)));

        private (CraftPart part, Vec3d point, Vec3d normal)? Under(Vector2 mouse)
        {
            Ray ray = _lens.ScreenPointToRay(mouse);
            return _model.Under(ToUnity.Back(ray.origin), ToUnity.Back(ray.direction));
        }

        /// <summary>With nothing in hand: light up what a click would pick up.</summary>
        private void Point(Mouse mouse, Keyboard keys, Vector2 at, bool onScreen)
        {
            CraftPart? part = onScreen ? null : Under(at)?.part;
            _model.Light(part == null ? _pointedAt : Craft.Branch(part.Id).Select(own => own.Id).ToArray(), Pointed);
            if (part == null || !mouse.leftButton.wasPressedThisFrame) return;
            Craft before = Craft.Copy();
            Vec3d grip = part.Pose.Own(OnPlane(at, part.Middle));
            if (keys.altKey.isPressed)
            {
                Hand = new Hand(Craft.Branch(part.Id), before, at, false, grip);
                return;
            }
            int around = part.Set == 0 ? 1 : Craft.Together(part).Count(other => other.On == part.On);
            bool start = part.Id == Craft.Rocket[0].Id;
            Hand = new Hand(Craft.TakeOff(part.Id), before, at, start, grip);
            if (Symmetries.Contains(around) && around > 1) _symmetry = Array.IndexOf(Symmetries, around);
            Changed(false);
        }

        /// <summary>With a part in hand: find where it would go, show it there, and put it down on a click.</summary>
        private void Hold(Mouse mouse, Vector2 at, bool onScreen)
        {
            Fit = onScreen ? null : FindFit(at);
            Craft shown = Craft.Copy();
            Fit drawn = Fit ?? Flight.Fit.Loose(Floating(at));
            _inHand.Show(shown.Add(Hand!.Branch, drawn, Copies), false);
            _inHand.LightAll(drawn.On == null ? Free : Joined);
            _model.Light(drawn.On == null ? new int[0] : new[] { drawn.On.Value }, Pointed);
            bool dragged = mouse.leftButton.wasReleasedThisFrame && (at - Hand.From).magnitude > DragsAfter * Screen.height / 1080f;
            if (Fit != null && (mouse.leftButton.wasPressedThisFrame || dragged)) PutDown(Fit);
        }

        private Pose Floating(Vector2 mouse)
        {
            Vec3d at = OnPlane(mouse, ToUnity.Back(View.Middle));
            return new Pose(at - Hand!.Twist.Rotate(Hand.Grip), Hand.Twist);
        }

        /// <summary>The point under the mouse as far away as another point.</summary>
        private Vec3d OnPlane(Vector2 mouse, Vec3d through)
        {
            float away = Vector3.Dot(ToUnity.Vector(through) - _lens.transform.position, _lens.transform.forward);
            return ToUnity.Back(_lens.ScreenToWorldPoint(new Vector3(mouse.x, mouse.y, away)));
        }

        private Fit FindFit(Vector2 mouse)
        {
            Pose floating = Floating(mouse);
            Fit? best = null;
            float nearest = JoinsWithin * Screen.height / 1080f;
            foreach (var (target, held, fit) in Flight.Fit.Ends(Craft, Hand!.Branch, floating))
            {
                float away = Vector2.Distance(OnLens(target.At), OnLens(held.At));
                if (away >= nearest) continue;
                nearest = away;
                best = fit;
            }
            if (best != null) return best;
            if (Under(mouse) is (CraftPart part, Vec3d point, Vec3d normal))
                return Flight.Fit.Surface(part, point, normal, Hand.First.Spec, _shelf.Outline(Hand.First.Spec), Hand.Twist, Snaps);
            return Flight.Fit.Loose(floating);
        }

        public Vector2 OnLens(Vec3d point) => _lens.WorldToScreenPoint(ToUnity.Vector(point));

        /// <summary>With the move or turn tool: pick a part, then pull its handles.</summary>
        private void Handle(Mouse mouse, Vector2 at, bool onScreen)
        {
            CraftPart? selected = Craft.Parts.SingleOrDefault(part => part.Id == _selected);
            if (_handles.Dragging)
            {
                Craft moved = _beforeDrag!.Copy();
                moved.Move(_selected, _handles.Pulled(at, Snaps));
                Craft = moved;
                _model.Show(Craft.Parts, ShellsOn);
                if (mouse.leftButton.wasReleasedThisFrame)
                {
                    _handles.LetGo();
                    Remember(_beforeDrag!);
                    Changed();
                }
                selected = Craft.Find(_selected);
            }
            _handles.Show(selected, Tool == Tool.Turn);
            int handle = _handles.Hover(onScreen ? new Vector2(-1e5f, 0) : at);
            CraftPart? under = onScreen || handle >= 0 ? null : Under(at)?.part;
            _model.Light(selected != null ? new[] { selected.Id } : under != null ? new[] { under.Id } : new int[0], selected != null ? Picked : Pointed);
            if (onScreen || !mouse.leftButton.wasPressedThisFrame) return;
            if (handle < 0)
            {
                _selected = under == null ? -1 : under.Id;
                return;
            }
            _beforeDrag = Craft.Copy();
            _handles.Take(handle, at);
        }

        /// <summary>Takes a new part from the list. The first one goes straight to the middle of the hall.</summary>
        public void Take(PartSpec spec)
        {
            if (Hand != null) PutBack();
            Use(Tool.Place);
            var part = new CraftPart(1, spec, null, Pose.Origin, Quatd.Identity, 0);
            var hand = new Hand(new[] { part }, Craft.Copy(), (OnlyMouse ?? Mouse.current).position.ReadValue(), false);
            Hand = hand;
            if (Craft.Parts.Count == 0) PutDown(Flight.Fit.Loose(new Pose(new Vec3d(0, FirstPartHeight, 0), Quatd.Identity)));
        }

        private void PutDown(Fit fit)
        {
            Remember(Hand!.Before);
            Craft.Add(Hand.Branch, fit, Copies, Hand.WasStart && fit.On == null);
            Hand = null;
            SettingsAtWork.Click();
            Changed();
        }

        /// <summary>Lets go of what's in hand and leaves everything as it was.</summary>
        public void PutBack()
        {
            if (Hand == null) return;
            Craft = Hand.Before;
            Hand = null;
            Changed(false);
        }

        public void ThrowAway()
        {
            if (Hand == null) return;
            // A new part or a copy changed nothing yet.
            if (Craft.Parts.Count < Hand.Before.Parts.Count) Remember(Hand.Before);
            Hand = null;
            Changed();
        }

        private void Remove(int id)
        {
            Remember(Craft.Copy());
            Craft.TakeOff(id);
            Changed();
        }

        public void Use(Tool tool)
        {
            if (tool != Tool.Place) PutBack();
            Tool = tool;
            if (tool == Tool.Place)
            {
                _selected = -1;
                _handles.Show(null, false);
            }
            _screen.Refresh();
        }

        public void NextSymmetry(int step)
        {
            _symmetry = (_symmetry + step + Symmetries.Length) % Symmetries.Length;
            _screen.Refresh();
        }

        public void SwitchSnap()
        {
            Snaps = !Snaps;
            _screen.Refresh();
        }

        public void SwitchShells()
        {
            ShellsOn = !ShellsOn;
            Changed(false);
        }

        /// <summary>Lights up parts from the list of stages.</summary>
        public void PointAt(int[] parts) => _pointedAt = parts;

        /// <summary>Puts the stages in the player's order.</summary>
        public void Arrange(List<List<StageItem>> stages)
        {
            stages.RemoveAll(stage => stage.Count == 0);
            if (Hand != null || Same(stages, Staging.Stages)) return;
            Remember(Craft.Copy());
            Craft.Arrange(stages);
            SettingsAtWork.Click();
            Changed();

            static bool Same(IReadOnlyList<IReadOnlyList<StageItem>> a, IReadOnlyList<IReadOnlyList<StageItem>> b) =>
                a.Count == b.Count && a.Zip(b, (one, other) => one.Count == other.Count && !one.Except(other).Any()).All(same => same);
        }

        private void Remember(Craft before)
        {
            _undo.Add(before);
            _redo.Clear();
        }

        public void Undo() => Step(_undo, _redo);
        public void Redo() => Step(_redo, _undo);

        private void Step(List<Craft> from, List<Craft> to)
        {
            if (Hand != null)
            {
                PutBack();
                return;
            }
            if (from.Count == 0 || _handles.Dragging) return;
            to.Add(Craft.Copy());
            Craft = from[from.Count - 1];
            from.RemoveAt(from.Count - 1);
            Changed();
        }

        /// <summary>Clears the hall for another rocket. Undo brings the last one back.</summary>
        public void Open(Craft craft)
        {
            PutBack();
            Remember(Craft.Copy());
            Stand(craft);
        }

        private void Stand(Craft craft)
        {
            Craft = craft;
            Changed();
            if (craft.Parts.Count == 0) return;
            double bottom = _model.Lowest(craft.Rocket);
            View.LookAt(bottom, bottom + Sums.Height);
        }

        /// <summary>Redraws everything after a change to the rocket.</summary>
        /// <param name="settled">False while a part is in hand, when the rocket shouldn't move.</param>
        private void Changed(bool settled = true)
        {
            Fit = null;
            if (Hand == null) _inHand.Show(new List<CraftPart>(), false);
            if (Craft.Parts.All(part => part.Id != _selected)) _selected = -1;
            _model.Show(Craft.Parts, ShellsOn);
            if (settled && Craft.Parts.Count > 0)
            {
                double up = LowestBottom - _model.Lowest(Craft.Rocket);
                if (up > 0)
                {
                    Craft.Shift(new Vec3d(0, up, 0));
                    View.Shift(up);
                    _model.Show(Craft.Parts, ShellsOn);
                }
                SavedRockets.LeaveStanding(Craft);
            }
            Sums = new CraftSums(Craft);
            Staging = new Staging(Craft);
            _pointedAt = new int[0];
            _screen.Refresh();
        }
    }
}
