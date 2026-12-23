using System;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Base
{
    /// <summary>The rocket being put together, standing on the pad on the right of the screen.</summary>
    public sealed class RocketStand
    {
        private const float ScreenLeft = 0.58f;
        private const double Distance = 26;
        private static readonly Color Sky = new Color(0.45f, 0.6f, 0.75f);

        private readonly Camera _lens;
        private readonly Paints _paints;
        private readonly PadModel _pad;
        private readonly GroundModel _ground;
        private RocketModel? _model;

        public RocketStand(Camera lens, Light sun, Paints paints)
        {
            _lens = lens;
            _paints = paints;
            _lens.backgroundColor = Sky;
            _lens.rect = new Rect(ScreenLeft, 0, 1 - ScreenLeft, 1);
            _pad = new PadModel(CelestialBody.Earth, GroundSite.Homebase, paints);
            _ground = new GroundModel(CelestialBody.Earth, GroundSite.Homebase, paints);
            Vec3d way = _pad.At(0).Attitude.Rotate(new Vec3d(0.5, 1, 0.6));
            sun.transform.rotation = Quaternion.LookRotation(-ToUnity.Vector(way));
        }

        public void Show(Rocket rocket)
        {
            if (_model != null) UnityEngine.Object.Destroy(_model.Root.gameObject);
            _model = new RocketModel(rocket, _paints);
            var flight = new Flight.Flight(rocket, CelestialBody.Earth, GroundSite.Homebase);
            var view = new SoloView(new FlightClock(flight), _model, _pad, _ground, _lens);
            view.Chase.Focus = _model.Middle(flight.State);
            view.Chase.Distance = Distance;
            view.Chase.Pitch = 0.12;
            view.Frame(0);
        }
    }
}
