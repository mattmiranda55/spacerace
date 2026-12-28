using System;
using System.Linq;
using SpaceRace.Building;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using SpaceRace.Flying;
using UnityEngine;

namespace SpaceRace.Walking
{
    /// <summary>
    /// The launch site to walk around on, with a rocket on each pad, and a crew capsule on the first one. Time stands still for the planet, so only the truck and the crew's lift move.
    /// Places on it are X east, Y up and Z north of the first pad's middle.
    /// </summary>
    public sealed class Site
    {
        private readonly Scenery _scenery;
        private readonly Placement _pad;
        private readonly Quaternion _turn;
        /// <summary>Everything that stands still, with where it stands.</summary>
        private readonly (Transform thing, Placement at)[] _still;

        public readonly SiteSolids Solids;
        public readonly TruckModel Truck;
        /// <summary>The way up to the capsule on the first pad's rocket.</summary>
        public CrewTower Tower => _scenery.Pad.Crew;
        public readonly CapsuleModel Capsule;
        /// <summary>Where the capsule's cabin is on the site.</summary>
        public readonly Matrix4x4 Cabin;
        /// <summary>The lift and its doors, and what's solid about each.</summary>
        private readonly (Transform drawn, Transform solid)[] _moving;

        public Site(Scenery scenery, Paints paints)
        {
            _scenery = scenery;
            _pad = scenery.Pad.At(0);
            _turn = ToUnity.Rotation(_pad.Attitude);

            Rocket small = CareerGame.Parts.Build(RocketPlan.Crew);
            var smallModel = new RocketModel(small, paints);
            Placement smallAt = Stand(smallModel, new Flight.Flight(small, CelestialBody.Earth, LaunchPad.Trench.Site));
            var large = new BuiltRocket(SavedRockets.OpenStock(RocketPlan.Heavy));
            FlyingModel largeModel = BuiltModel.Of(large, new PartShelf(paints), paints)[0];
            Placement largeAt = Stand(largeModel, new BuiltFlight(large, CelestialBody.Earth, LaunchPad.Raised.Site));
            scenery.Pad.Settle(smallModel.Height, smallModel.Width, crewed: true);
            Capsule = smallModel.Capsule!;
            Capsule.Open(1);
            scenery.HeavyPad.Settle(true);

            Truck = scenery.Truck;
            Truck.Root.SetParent(null);
            scenery.Pad.Grass.Under = Truck.Root;
            _still = new[] { (scenery.Pad.Root, _pad), (scenery.HeavyPad.Root, scenery.HeavyPad.At(0)), (smallModel.Root, smallAt), (largeModel.Root, largeAt) };
            Solids = new SiteSolids(GroundModel.HeightAt, PadModel.Covers);
            CrewTowerModel tower = scenery.Pad.CrewTower;
            foreach (var (thing, at) in _still) Solids.Add(thing, OnSite(at), tower.Root);
            foreach (Transform piece in tower.Still) Solids.AddOne(piece, OnPad(piece));
            _moving = tower.Moving.Select(piece => (piece, Solids.AddOne(piece, OnPad(piece)))).ToArray();
            Cabin = OnSite(smallAt) * smallModel.Root.worldToLocalMatrix * Capsule.Cabin.localToWorldMatrix;
            // The way in is through the hatch, but not on foot.
            Solids.Block(Cabin * Matrix4x4.Translate(CapsuleModel.Doorstep), new Vector3(1.6f, 2.6f, 0.1f));
            Physics.SyncTransforms();
        }

        /// <summary>Where a piece of the first pad is on the site.</summary>
        private Matrix4x4 OnPad(Transform piece) => _scenery.Pad.Root.worldToLocalMatrix * piece.localToWorldMatrix;

        /// <summary>Shows the crew tower as it is now, and makes it solid there.</summary>
        public void MoveTower()
        {
            _scenery.Pad.CrewTower.Show(Tower);
            foreach (var (drawn, solid) in _moving)
            {
                Matrix4x4 at = OnPad(drawn);
                solid.SetPositionAndRotation(at.GetPosition(), at.rotation);
            }
            Physics.SyncTransforms();
        }

        private static Placement Stand(FlyingModel model, Flight.Flight flight)
        {
            Placement now = Placement.Of(flight);
            model.Settle(flight);
            model.Show(flight, now, 0, false);
            return now;
        }

        private Matrix4x4 OnSite(Placement at)
        {
            Vector3 place = ToUnity.Vector(_pad.Attitude.InverseRotate(at.Base - _pad.Base));
            return Matrix4x4.TRS(place, Quaternion.Inverse(_turn) * ToUnity.Rotation(at.Attitude), Vector3.one);
        }

        /// <summary>Which way something on the site is turned in the drawn world.</summary>
        public Quaternion Turned(Quaternion onSite) => _turn * onSite;

        /// <summary>Where a spot on the site is drawn, seen from another one.</summary>
        public Vector3 Drawn(Vec3d spot, Vec3d camera)
        {
            Vec3d apart = spot - camera;
            return _turn * new Vector3((float)apart.X, (float)apart.Y, (float)apart.Z);
        }

        /// <summary>Draws all of it as seen from somewhere on it.</summary>
        /// <param name="feet">Where the grass is trodden down.</param>
        public void Show(Vec3d camera, Quaternion look, Vec3d? feet = null)
        {
            Vec3d place = _pad.Base + _pad.Attitude.Rotate(new Vec3d(camera.X, camera.Y, -camera.Z));
            _scenery.Lens.transform.SetPositionAndRotation(Vector3.zero, _turn * look);
            _scenery.Follow(place);
            foreach (var (thing, at) in _still) Put(thing, at, place);
            _scenery.Pad.Grass.Trodden = feet is Vec3d stand ? Drawn(stand, camera) : (Vector3?)null;
            _scenery.Pad.Grass.Draw(_scenery.Lens);
            _scenery.Ground.Follow(place, 0);
            Put(_scenery.Ground.Root, _scenery.Ground.At(0), place);
        }

        private static void Put(Transform thing, Placement at, Vec3d camera) =>
            thing.SetPositionAndRotation(ToUnity.Position(at.Base, camera), ToUnity.Rotation(at.Attitude));
    }
}
