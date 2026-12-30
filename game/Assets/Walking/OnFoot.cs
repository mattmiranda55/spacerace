using System;
using System.Collections.Generic;
using SpaceRace.Building;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using SpaceRace.Flying;
using SpaceRace.Menus;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SpaceRace.Walking
{
    /// <summary>Walking around the launch site in the launch suit, seen through the astronaut's eyes. The kei truck is there to drive, and lifts go up to a capsule and a large ship to fly.</summary>
    public sealed class OnFoot : MonoBehaviour
    {
        public const string Scene = "On foot";
        private const float FieldOfView = 66, NearestDrawn = 0.05f;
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
        private KeyHint _hint = null!;
        private MenuPages? _pause;

        public Walker Walker { get; private set; } = null!;
        public Stride Stride { get; private set; } = null!;
        public Driving Driving { get; private set; } = null!;
        public Boarding Boarding { get; private set; } = null!;
        public Site Site => _site;
        /// <summary>How far up they look, in radians.</summary>
        public double Pitch;
        /// <summary>For measuring runs: where to watch the astronaut from instead, seen from their feet.</summary>
        public Vec3d? Watch;

        private void Start()
        {
            _lens.fieldOfView = FieldOfView;
            _lens.nearClipPlane = NearestDrawn;
            _shadows = new CloseShadows();
            _site = new Site(new Scenery(_lens, _sun, _paints), _paints);
            _body = new AstronautMover(new AstronautModel(_paints.LaunchSuit), _paints.LaunchSuit);
            _body.Model.Visor(1);
            _sounds = _lens.gameObject.AddComponent<Footsteps>();
            Driving = new Driving(_site, _body, _lens.gameObject.AddComponent<TruckSounds>());
            Boarding = new Boarding(_site, _body, _lens.gameObject.AddComponent<TowerSounds>());
            _hint = new KeyHint();
            Put(FirstSpot, Math.Atan2(-FirstSpot.X, -FirstSpot.Z));
            MouseLook.Hold();
        }

        private void OnDestroy()
        {
            _body?.Dispose();
            _site?.Dispose();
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

        /// <summary>How high the ground is, or whatever stands on it.</summary>
        public double GroundAt(double east, double north) => 30 - (_site.Solids.Under(new Vec3d(east, 30, north), 60)?.Distance ?? 30);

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
            Vector2 looked = MouseLook.Read(Mouse.current);
            Boarding.Advance(Time.deltaTime, Walker);
            if (Boarding.Busy)
            {
                Climb(looked);
                return;
            }
            bool walks = !Driving.Busy, near = walks && Driving.InReach(Walker), rides = walks && !near && Boarding.InReach(Walker);
            _hint.Show(near || rides ? Act.Engines : (Act?)null);
            if (rides && keys.Pressed(Act.Engines)) Boarding.Use(Walker);
            if (near && keys.Pressed(Act.Engines)) Driving.GetIn(Walker);
            else if (Driving.Advance(Time.deltaTime, keys, looked) is var (feet, turn)) Put(feet, turn);
            if (walks) Walk(keys, looked);
            else _sounds.Blow(Driving.Truck.Place.Y);
            Draw();
        }

        /// <summary>Up or down the ship's ladder, or into a seat and off to the launch.</summary>
        private void Climb(Vector2 looked)
        {
            _hint.Show(null);
            if (Boarding.OnLadder) Pitch = Math.Clamp(Pitch + looked.y, -MostDown, MostUp);
            Boarding.Climb(Time.deltaTime, looked, Walker);
            _sounds.Blow(0);
            Draw();
            if (!Boarding.Ready) return;
            if (Boarding.InShip)
            {
                VabFlight.Aboard = true;
                VabFlight.Go(new BuiltRocket(SavedRockets.OpenStock(RocketPlan.Heavy)), Scene);
                return;
            }
            LaunchFlight.Design = RocketPlan.Crew;
            LaunchFlight.Aboard = true;
            CareerGame.Home = Scene;
            LoadingScreen.Go(LaunchFlight.Scene);
        }

        private void Walk(Keyboard keys, Vector2 looked)
        {
            if (keys.Pressed(Act.TryAgain) || Walker.Feet.Y < Fell) Put(FirstSpot, Math.Atan2(-FirstSpot.X, -FirstSpot.Z));
            Walker.Turn = Math.IEEERemainder(Walker.Turn + looked.x, 2 * Math.PI);
            Pitch = Math.Clamp(Pitch + looked.y, -MostDown, MostUp);
            Walker.Advance(Time.deltaTime, keys.Between(Act.Left, Act.Right), keys.Between(Act.Back, Act.Forward), keys.Held(Act.Run), keys.Pressed(Act.Up));
            Stride.Advance(Time.deltaTime, Walker);
            Sound();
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
            if (Driving.Busy)
            {
                Drive();
                return;
            }
            bool sits = Boarding.Busy && !Boarding.OnLadder;
            if (!sits) _body.Show(Stride, (float)aside, (float)Pitch);
            if (!sits) _body.Model.Root.gameObject.SetActive(true);
            _body.Model.InRoom(Boarding.RoomUp(Walker) is Vector3 up ? _site.Turned(Quaternion.identity) * up : (Vector3?)null);

            Vec3d feet = Walker.Feet + Vec3d.UnitY * Walker.Smoothing;
            Quaternion hips = Quaternion.Euler(0, (float)((Boarding.OnLadder ? Walker.Turn : Stride.Facing) / Constants.Degree), 0);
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
            if (sits) (camera, look) = Boarding.Eyes((camera, look));
            _site.Show(camera, look, feet);
            Driving.Draw(_site, camera);
            if (!sits) _body.Model.Root.SetPositionAndRotation(_site.Drawn(feet, camera), _site.Turned(hips));
            if (Boarding.OnLadder) Boarding.OnRungs();
        }

        private void Drive()
        {
            Vector3 eyes = Quaternion.Euler(0, (float)(Walker.Turn / Constants.Degree), 0) * (_body.Neck + AstronautMover.EyesFromNeck((float)Pitch));
            Vec3d standing = Walker.Feet + new Vec3d(eyes.x, eyes.y, eyes.z);
            var (camera, look) = Driving.Eyes((standing, Quaternion.Euler((float)(-Pitch / Constants.Degree), (float)(Walker.Turn / Constants.Degree), 0)));
            if (Watch is Vec3d from)
            {
                Vec3d middle = Driving.Truck.Place + Driving.Truck.Turn.Rotate(new Vec3d(0, 0.9, -0.7));
                camera = middle + Driving.Truck.Turn.Rotate(from);
                Vec3d to = middle - camera;
                look = Quaternion.LookRotation(new Vector3((float)to.X, (float)to.Y, (float)to.Z));
            }
            _site.Show(camera, look);
            Driving.Draw(_site, camera);
            // Nobody sees a body on its way through the door.
            if (!Driving.Sits()) _body.Model.Root.position = Vector3.down * 1_000;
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
