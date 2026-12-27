using System;
using System.Collections.Generic;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using SpaceRace.Flying;
using SpaceRace.Menus;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SpaceRace.Walking
{
    /// <summary>Walking around the launch site in the launch suit, seen through the astronaut's eyes.</summary>
    public sealed class OnFoot : MonoBehaviour
    {
        public const string Scene = "On foot";
        private const float FieldOfView = 66, NearestDrawn = 0.05f;
        /// <summary>Past the horizon, even from the top of a tower. With the 2,000 km that a flight sees, Unity gets the shadows wrong.</summary>
        private const float FarthestDrawn = 20_000;
        /// <summary>How far the eyes turn up and down, in radians.</summary>
        private const double MostUp = 80 * Constants.Degree, MostDown = 82 * Constants.Degree;
        /// <summary>On the road, looking up at the first rocket.</summary>
        private static readonly Vec3d FirstSpot = new Vec3d(-39, 1, -20);
        private const double Fell = -30;

        [SerializeField] private Camera _lens = null!;
        [SerializeField] private Light _sun = null!;
        [SerializeField] private Paints _paints = null!;

        private Site _site = null!;
        private AstronautMover _body = null!;
        private CloseShadows _shadows = null!;
        private Footsteps _sounds = null!;
        private MenuPages? _pause;

        public Walker Walker { get; private set; } = null!;
        public Stride Stride { get; private set; } = null!;
        /// <summary>How far up they look, in radians.</summary>
        public double Pitch;
        /// <summary>For measuring runs: where to watch the astronaut from instead, seen from their feet.</summary>
        public Vec3d? Watch;

        private void Start()
        {
            _lens.fieldOfView = FieldOfView;
            _lens.nearClipPlane = NearestDrawn;
            _lens.farClipPlane = FarthestDrawn;
            _shadows = new CloseShadows();
            _site = new Site(new Scenery(_lens, _sun, _paints), _paints);
            _body = new AstronautMover(new AstronautModel(_paints.LaunchSuit), _paints.LaunchSuit);
            _body.Model.Visor(1);
            _sounds = _lens.gameObject.AddComponent<Footsteps>();
            Put(FirstSpot, Math.Atan2(-FirstSpot.X, -FirstSpot.Z));
            MouseLook.Hold();
        }

        private void OnDestroy()
        {
            _body?.Dispose();
            _shadows?.Dispose();
        }

        /// <summary>Stands the astronaut somewhere on the site.</summary>
        /// <param name="turn">In radians from north toward east.</param>
        public void Put(Vec3d feet, double turn)
        {
            Walker = new Walker(_site.Solids, feet, turn);
            Stride = new Stride(turn);
            Pitch = 0;
            // Down to the ground before anyone sees it.
            for (int i = 0; i < 60; i++) Walker.Advance(1 / 60.0, 0, 0, false, false);
        }

        private void LateUpdate()
        {
            Keyboard keys = MeasureRun.Going == null ? Keyboard.current : MeasureRun.Going.PretendKeyboard;
            if (LoadingScreen.Showing)
            {
                Draw();
                return;
            }
            if (keys.escapeKey.wasPressedThisFrame)
            {
                if (_pause == null) Pause();
                else if (!_pause.Back()) Resume();
            }
            if (_pause != null) return;
            if (keys.Pressed(Act.Leave))
            {
                LoadingScreen.Go(CareerGame.TitleScene);
                return;
            }
            if (keys.Pressed(Act.Sound)) Settings.Sound.On = !Settings.Sound.On;
            if (keys.Pressed(Act.TryAgain) || Walker.Feet.Y < Fell) Put(FirstSpot, Math.Atan2(-FirstSpot.X, -FirstSpot.Z));

            Vector2 looked = MouseLook.Read(Mouse.current);
            Walker.Turn = Math.IEEERemainder(Walker.Turn + looked.x, 2 * Math.PI);
            Pitch = Math.Clamp(Pitch + looked.y, -MostDown, MostUp);
            Walker.Advance(Time.deltaTime, keys.Between(Act.Left, Act.Right), keys.Between(Act.Back, Act.Forward), keys.Held(Act.Run), keys.Pressed(Act.Up));
            Stride.Advance(Time.deltaTime, Walker);
            Sound();
            Draw();
        }

        private void Sound()
        {
            _sounds.Blow(Walker.Feet.Y);
            if (!Stride.Stepped && Walker.Landed < 1.5) return;
            Footing footing = _site.Solids.Under(Walker.Feet + Vec3d.UnitY * Walker.Step, 2 * Walker.Step)?.Footing ?? Walker.Footing;
            if (Walker.Landed >= 1.5) _sounds.Land(footing, Walker.Landed);
            else _sounds.Step(footing, Walker.Velocity.Length);
        }

        private void Draw()
        {
            double aside = Math.IEEERemainder(Walker.Turn - Stride.Facing, 2 * Math.PI);
            _body.SeenFromInside(Watch == null);
            _body.Show(Stride, (float)aside, (float)Pitch);

            Vec3d feet = Walker.Feet + Vec3d.UnitY * Walker.Smoothing;
            Quaternion hips = Quaternion.Euler(0, (float)(Stride.Facing / Constants.Degree), 0);
            Quaternion look = Quaternion.Euler((float)(-Pitch / Constants.Degree), (float)(Walker.Turn / Constants.Degree), 0);
            Vec3d camera;
            if (Watch is Vec3d from)
            {
                camera = feet + from;
                Vec3d to = Vec3d.UnitY - from;
                look = Quaternion.LookRotation(new Vector3((float)to.X, (float)to.Y, (float)to.Z));
            }
            else
            {
                Vector3 eyes = hips * _body.Neck + Quaternion.Euler(0, (float)(Walker.Turn / Constants.Degree), 0) * AstronautMover.EyesFromNeck((float)Pitch);
                camera = feet + new Vec3d(eyes.x, eyes.y, eyes.z);
            }
            _site.Show(camera, look);
            _body.Model.Root.SetPositionAndRotation(_site.Drawn(feet, camera), _site.Turned(hips));
        }

        private void Pause()
        {
            Time.timeScale = 0;
            AudioListener.pause = true;
            Cursor.lockState = CursorLockMode.None;
            var leaving = new List<(string, string, Action)> { ("Back to title", "", () => LoadingScreen.Go(CareerGame.TitleScene)), ("Quit", "", Application.Quit) };
            _pause = new MenuPages("Pause");
            _pause.Open(new PausePage(_pause, "", Resume, null, leaving));
        }

        private void Resume()
        {
            _pause!.Close();
            _pause = null;
            Time.timeScale = 1;
            AudioListener.pause = false;
            MouseLook.Hold();
        }
    }
}
