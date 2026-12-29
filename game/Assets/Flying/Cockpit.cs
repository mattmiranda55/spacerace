using System;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Flying
{
    /// <summary>The player's seat in a crewed rocket. They can look at the flight from there or from outside.</summary>
    public sealed class Cockpit : IDisposable
    {
        /// <summary>How far the head gives way, in meters for each m/s², how far at most, and how quickly.</summary>
        private const float Gives = 0.0008f, GivesAtMost = 0.03f, GivesIn = 5;

        private readonly FlyingModel _rocket;
        private readonly ICabin _cabin;
        private readonly AstronautMover _body;
        private readonly SeatedCrew _crew;
        private Vector3 _head;
        private bool _inside;
        private CloseShadows? _shadows;

        public Cockpit(FlyingModel rocket, ICabin cabin, Paints paints)
        {
            (_rocket, _cabin) = (rocket, cabin);
            _body = new AstronautMover(new AstronautModel(paints.LaunchSuit), paints.LaunchSuit);
            _body.Model.Visor(0);
            _body.SeenFromInside(true);
            _crew = new SeatedCrew(_body);
            _crew.Sit(cabin);
            _body.Model.Root.gameObject.SetActive(false);
        }

        /// <summary>How far they look up and to the right, in radians.</summary>
        public (double up, double aside) Looks { get => (_crew.Up, _crew.Aside); set => (_crew.Up, _crew.Aside) = value; }

        /// <summary>Whether they look out of their own eyes.</summary>
        public bool Inside
        {
            get => _inside;
            set
            {
                if (_inside == value) return;
                _inside = value;
                _cabin.Inside(value);
                _body.Model.Root.gameObject.SetActive(value);
                if (value) _crew.Sit(_cabin);
                // For the sunlight that comes in through the windows.
                _shadows?.Dispose();
                _shadows = value ? new CloseShadows() : null;
            }
        }

        public void Look(Vector2 looked) => _crew.Look(looked);

        /// <summary>Puts the camera in the seat, or gives it back.</summary>
        /// <param name="pushed">What the engines and the air do to the rocket, in m/s² along its nose.</param>
        public void Follow(ChaseCamera chase, double pushed, float seconds)
        {
            if (!Inside)
            {
                chase.Eyes = null;
                return;
            }
            // Pressed back into the seat, away from the nose.
            Vector3 goal = Vector3.down * Mathf.Clamp((float)pushed * Gives, -GivesAtMost, GivesAtMost);
            _head = Vector3.Lerp(_head, goal, 1 - Mathf.Exp(-GivesIn * seconds));
            var (at, look) = _crew.Eyes();
            Transform cabin = _cabin.Cabin, root = _rocket.Root;
            Quaternion turned = Quaternion.Inverse(root.rotation) * cabin.rotation;
            chase.Eyes = (ToUnity.Back(root.InverseTransformPoint(cabin.TransformPoint(at + _head))), ToUnity.Back(turned * look));
        }

        public void Dispose()
        {
            _shadows?.Dispose();
            _body.Dispose();
        }
    }
}
