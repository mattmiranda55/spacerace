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

        private readonly Paints _paints;
        private readonly Scenery _scenery;
        private RocketModel? _model;

        public RocketStand(Camera lens, Light sun, Paints paints)
        {
            _paints = paints;
            lens.rect = new Rect(ScreenLeft, 0, 1 - ScreenLeft, 1);
            _scenery = new Scenery(lens, sun, paints);
        }

        public void Show(Rocket rocket)
        {
            if (_model != null) UnityEngine.Object.Destroy(_model.Root.gameObject);
            _model = new RocketModel(rocket, _paints);
            var flight = new Flight.Flight(rocket, CelestialBody.Earth, GroundSite.Homebase);
            var view = new SoloView(new FlightClock(flight), _model, _scenery, held: true);
            view.Chase.Focus = _model.Middle(flight.State);
            view.Chase.Distance = Distance;
            view.Chase.Pitch = 0.12;
            view.Frame(0);
        }
    }
}
