using System;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Base
{
    /// <summary>A rocket standing still on the pad, behind a menu.</summary>
    public sealed class RocketStand
    {
        private readonly Paints _paints;
        private readonly double _yaw, _pitch, _distance;
        private readonly Scenery _scenery;
        private RocketModel? _model;

        /// <param name="yaw">Where the camera stands, in radians round the rocket.</param>
        public RocketStand(Camera lens, Light sun, Paints paints, double yaw, double pitch, double distance)
        {
            _paints = paints;
            _yaw = yaw; _pitch = pitch; _distance = distance;
            _scenery = new Scenery(lens, sun, paints);
        }

        public void Show(Rocket rocket)
        {
            if (_model != null) UnityEngine.Object.Destroy(_model.Root.gameObject);
            _model = new RocketModel(rocket, _paints);
            var flight = new Flight.Flight(rocket, CelestialBody.Earth, GroundSite.Homebase);
            var view = new SoloView(new FlightClock(flight), _model, _scenery, held: true);
            view.Chase.Focus = _model.Middle(flight);
            view.Chase.Distance = _distance;
            view.Chase.Yaw = _yaw;
            view.Chase.Pitch = _pitch;
            view.Frame(0);
        }

        /// <summary>Fits the picture to the window, which can change.</summary>
        /// <param name="across">Where the rocket stands across the screen, from 0 to 1.</param>
        public void Aim(float across = 0.5f)
        {
            _scenery.Slide = 2 * across - 1;
            _scenery.Aim();
        }
    }
}
