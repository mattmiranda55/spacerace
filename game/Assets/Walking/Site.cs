using System;
using SpaceRace.Building;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using SpaceRace.Flying;
using UnityEngine;

namespace SpaceRace.Walking
{
    /// <summary>
    /// The launch site to walk around on, with a rocket on each pad, and a way up to each for its crew. Time stands still for the planet, so only the truck and the crews' lifts move.
    /// Places on it are X east, Y up and Z north of the first pad's middle.
    /// </summary>
    public sealed class Site : IDisposable
    {
        private readonly Scenery _scenery;
        private readonly Placement _pad;
        private readonly Quaternion _turn;
        /// <summary>Everything that stands still, with where it stands.</summary>
        private readonly (Transform thing, Placement at)[] _still;

        private readonly Transform _smallRoot, _largeRoot;

        public readonly SiteSolids Solids;
        public readonly TruckModel Truck;
        /// <summary>The ways up to the capsule on the first pad's rocket, and to the large ship.</summary>
        public readonly CrewWay ToCapsule, ToShip;
        public readonly CapsuleModel Capsule;
        public readonly CrewDeckModel Ship;
        /// <summary>What's on their screens while they stand on their pads.</summary>
        public readonly CrewScreens CapsuleScreens, ShipScreens;
        /// <summary>Where the capsule's cabin and the ship's are on the site.</summary>
        public readonly Matrix4x4 InCapsule, InShip;

        public Site(Scenery scenery, Paints paints)
        {
            _scenery = scenery;
            _pad = scenery.Pad.At(0);
            _turn = ToUnity.Rotation(_pad.Attitude);

            Rocket small = CareerGame.Parts.Build(RocketPlan.Crew);
            var smallModel = new RocketModel(small, paints);
            var smallFlight = new Flight.Flight(small, CelestialBody.Earth, LaunchPad.Trench.Site);
            Placement smallAt = Stand(smallModel, smallFlight);
            var large = new BuiltRocket(SavedRockets.OpenStock(RocketPlan.Heavy));
            var largeModel = (BuiltModel)BuiltModel.Of(large, new PartShelf(paints), paints)[0];
            var largeFlight = new BuiltFlight(large, CelestialBody.Earth, LaunchPad.Raised.Site);
            Placement largeAt = Stand(largeModel, largeFlight);
            scenery.Pad.Settle(smallModel.Height, smallModel.Width, crewed: true);
            Capsule = smallModel.Capsule!;
            Capsule.Open(1);
            Ship = largeModel.Cabin!.Value.cabin;
            Ship.Open(1);
            CapsuleScreens = new CrewScreens(Capsule, paints);
            CapsuleScreens.Follow(smallFlight);
            ShipScreens = new CrewScreens(Ship, paints);
            ShipScreens.Follow(largeFlight);
            (_smallRoot, _largeRoot) = (smallModel.Root, largeModel.Root);
            scenery.HeavyPad.Settle(true, crewed: true);
            Placement heavyAt = scenery.HeavyPad.At(0);

            Truck = scenery.Truck;
            Truck.Root.SetParent(null);
            scenery.Pad.Grass.Under = Truck.Root;
            _still = new[] { (scenery.Pad.Root, _pad), (scenery.HeavyPad.Root, heavyAt), (smallModel.Root, smallAt), (largeModel.Root, largeAt) };
            Solids = new SiteSolids(GroundModel.HeightAt, PadModel.Covers);
            foreach (var (thing, at) in _still) Solids.Add(thing, OnSite(at), thing == scenery.Pad.Root ? scenery.Pad.CrewTower.Root : thing == scenery.HeavyPad.Root ? scenery.HeavyPad.CrewTower.Root : null);
            ToCapsule = new CrewWay(scenery.Pad.Crew, scenery.Pad.CrewTower, Solids, piece => PlaceOf(piece, scenery.Pad.Root, _pad));
            Vector3 middle = OnSite(heavyAt).GetPosition();
            scenery.HeavyPad.Crew.Middle = new Vec3d(middle.x, middle.y, middle.z);
            ToShip = new CrewWay(scenery.HeavyPad.Crew, scenery.HeavyPad.CrewTower, Solids, piece => PlaceOf(piece, scenery.HeavyPad.Root, heavyAt));
            InCapsule = PlaceOf(Capsule.Cabin, smallModel.Root, smallAt);
            InShip = PlaceOf(Ship.Cabin, largeModel.Root, largeAt);
            // People walk into the ship, so its floors and walls are solid too.
            foreach (Transform piece in new[] { Ship.Solid, Ship.Hatch }) Solids.AddOne(piece, PlaceOf(piece, largeModel.Root, largeAt));
            // The way in is through the hatch, but not on foot.
            Solids.Block(InCapsule * Matrix4x4.Translate(CapsuleModel.Doorstep), new Vector3(1.6f, 2.6f, 0.1f));
            Physics.SyncTransforms();
        }

        /// <summary>Draws the screens that someone can see. Nothing has happened yet, so their timelines are empty.</summary>
        /// <param name="seated">Someone sits in the seat in front of them.</param>
        public void ShowScreens(bool inCapsule, bool inShip, bool seated)
        {
            CapsuleScreens.On = inCapsule;
            ShipScreens.On = inShip;
            var now = new Aboard { Seated = seated, Stowed = true, Propellant = 1 };
            if (inCapsule) CapsuleScreens.Show(now, _smallRoot, Array.Empty<Milestone>);
            if (inShip) ShipScreens.Show(now, _largeRoot, Array.Empty<Milestone>);
        }

        public void Dispose()
        {
            CapsuleScreens.Dispose();
            ShipScreens.Dispose();
        }

        /// <summary>Where a piece of something is on the site.</summary>
        private Matrix4x4 PlaceOf(Transform piece, Transform thing, Placement at) => OnSite(at) * thing.worldToLocalMatrix * piece.localToWorldMatrix;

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
