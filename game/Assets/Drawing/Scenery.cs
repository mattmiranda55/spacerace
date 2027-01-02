using System;
using SpaceRace.Flight;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace SpaceRace.Drawing
{
    /// <summary>What every view of a rocket shares: the launch site, the planet, the light and the camera.</summary>
    public sealed class Scenery
    {
        /// <summary>Hills this far past the horizon still show over it, in meters.</summary>
        private const double PastHorizon = 20_000;
        /// <summary>The camera sees this many times as far as the horizon, because the sky covers whatever is close to the farthest it sees.</summary>
        private const double RoomToSpare = 2;
        /// <summary>
        /// It sees at most this many times farther than its nearest point. Past about 3 million, Unity's shadows spread out and then disappear.
        /// </summary>
        private const double SeesTimes = 5e5;

        public readonly PadModel Pad;
        public readonly HeavyPadModel HeavyPad;
        /// <summary>Parked near the pad, until someone takes it.</summary>
        public readonly TruckModel Truck;
        public readonly GroundModel Ground;
        public readonly CraterModel Craters;
        public readonly Daylight Daylight;
        private StationModel? _station;
        /// <summary>The station, from the first time it's near.</summary>
        public StationModel? Station => _station;
        public readonly Camera Lens;
        public readonly Paints Paints;
        private readonly double _nearest;
        /// <summary>For someone inside a rocket, who sees things right in front of them, in meters.</summary>
        private const float Closest = 0.05f;
        private const double CloseSeesTimes = 1.5e7;
        /// <summary>
        /// Unity looks for things to draw, and for what throws shadows, no farther than this, in meters. It's much less than the camera sees,
        /// because rounding made Unity leave out every shadow at some heights when it looked all the way. Only the planet is farther away.
        /// </summary>
        private const double LooksAtLeast = 20_000, LooksAtMost = 100_000, LooksPastHeight = 1.25;

        /// <summary>Whether the camera is inside a rocket.</summary>
        public bool Close;
        /// <summary>How far the picture slides to the right, in halves of the screen, without turning the camera.</summary>
        public float Slide;
        private float _near, _sees, _looks;

        /// <summary>Shows a station. Null hides it.</summary>
        /// <param name="dock">What's on its way to it. Null without that.</param>
        /// <param name="inside">The camera is in it, or in a docked capsule with its hatch open.</param>
        /// <param name="between">How far the picture is from the last step but one to the last.</param>
        internal Transform? ShowStation(Station? station, Dock? dock, bool inside, double between)
        {
            if (station != null) _station ??= new StationModel(Paints);
            if (_station == null) return null;
            if (_station.Root.gameObject.activeSelf != (station != null)) _station.Root.gameObject.SetActive(station != null);
            if (station != null) _station.Show(station, dock, inside, between);
            return _station.Root;
        }

        private void ShowSite(bool shows)
        {
            if (Pad.Root.gameObject.activeSelf == shows) return;
            Pad.Show(shows);
            HeavyPad.Root.gameObject.SetActive(shows);
        }


        public Scenery(Camera lens, Light sun, Paints paints)
        {
            Lens = lens;
            Paints = paints;
            _nearest = lens.nearClipPlane;
            Pad = new PadModel(CelestialBody.Earth, GroundSite.Homebase, paints);
            HeavyPad = new HeavyPadModel(CelestialBody.Earth, paints);
            Truck = new TruckModel(paints);
            Truck.Root.SetParent(Pad.Root, false);
            Truck.Root.SetLocalPositionAndRotation(TruckModel.Parked, Quaternion.Euler(0, TruckModel.ParkedTurn, 0));
            Ground = new GroundModel(CelestialBody.Earth, GroundSite.Homebase, paints);
            Craters = new CraterModel(CelestialBody.Earth, GroundSite.Homebase, Ground, Pad.Model, paints);
            Daylight = new Daylight(CelestialBody.Earth, lens, sun, paints);
        }

        /// <summary>Lights the place where the camera is, and lets it see past the horizon, but no farther than it has to.</summary>
        public void Follow(Vec3d camera)
        {
            Daylight.Follow(camera);
            double height = Math.Max(CelestialBody.Earth.Altitude(camera), 0);
            double farthest = Math.Sqrt(height * (2 * CelestialBody.Earth.Radius + height)) * RoomToSpare + PastHorizon;
            _sees = (float)farthest;
            _looks = (float)Math.Min(farthest, Math.Clamp(height * LooksPastHeight, LooksAtLeast, LooksAtMost));
            _near = Close ? (float)Math.Max(Closest, farthest / CloseSeesTimes) : (float)Math.Max(_nearest, farthest / SeesTimes);
            ShowSite(height * LooksPastHeight < LooksAtMost);
            Aim();
        }

        /// <summary>Fits the picture to the window again. Following does it too.</summary>
        public void Aim()
        {
            Lens.nearClipPlane = _near;
            Lens.farClipPlane = _looks;
            Lens.projectionMatrix = Through(_sees);
            Lens.cullingMatrix = Through(_looks) * Lens.worldToCameraMatrix;
        }

        /// <summary>Another camera, for a picture on a screen in the game. It's off at first.</summary>
        /// <param name="sees">How far up and down it sees, in degrees.</param>
        public Camera Another(string name, RenderTexture picture, float sees)
        {
            var camera = new GameObject(name).AddComponent<Camera>();
            camera.enabled = false;
            (camera.targetTexture, camera.fieldOfView, camera.clearFlags, camera.cullingMask) = (picture, sees, CameraClearFlags.Skybox, Lens.cullingMask);
            UniversalAdditionalCameraData data = camera.GetUniversalAdditionalCameraData();
            (data.renderPostProcessing, data.renderShadows, data.requiresDepthTexture) = (false, true, false);
            return camera;
        }

        /// <summary>Lets another camera near this one see as far.</summary>
        /// <param name="nearest">In meters.</param>
        public void Lend(Camera other, float nearest)
        {
            (other.nearClipPlane, other.farClipPlane) = (nearest, _looks);
            other.projectionMatrix = Matrix4x4.Perspective(other.fieldOfView, other.aspect, nearest, _sees);
            other.cullingMatrix = Matrix4x4.Perspective(other.fieldOfView, other.aspect, nearest, _looks) * other.worldToCameraMatrix;
        }

        private Matrix4x4 Through(float farthest)
        {
            Matrix4x4 lens = Matrix4x4.Perspective(Lens.fieldOfView, Lens.aspect, _near, farthest);
            lens.m02 = -Slide;
            return lens;
        }
    }
}
