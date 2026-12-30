using System;
using System.Collections.Generic;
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
        private readonly Paints _paints;
        /// <summary>The spacewalk suit, from the first time they put it on, and whichever suit they wear.</summary>
        private AstronautMover? _spacewalk;
        private AstronautMover _worn;
        private readonly SeatedCrew _crew;
        /// <summary>The working screens in front of them.</summary>
        public readonly CrewScreens Screens;
        private Vector3 _head;
        private bool _inside;
        private CloseShadows? _shadows;
        /// <summary>From how far they can get back into the seat, in meters, and how long they take to get in and out.</summary>
        private const float SeatReach = 1.5f, Gets = 0.9f;
        /// <summary>Where they float when they've just got up, from where their eyes were.</summary>
        private static readonly Vector3 GetsUp = new Vector3(0, 0.45f, 0.35f);
        private Afloat? _afloat;
        private FloatingBody? _floating;
        /// <summary>The body isn't in their view while they're this much of the way in or out of the seat.</summary>
        private const float Arrives = 0.85f;
        private readonly PilotHands _hands;
        /// <summary>Where they looked from before they got in or out of the seat, and how long that has been.</summary>
        private (Vector3 at, Quaternion look) _before;
        private float _since = Gets;

        public Cockpit(FlyingModel rocket, ICabin cabin, Paints paints)
        {
            (_rocket, _cabin) = (rocket, cabin);
            _body = new AstronautMover(new AstronautModel(paints.LaunchSuit), paints.LaunchSuit);
            _paints = paints;
            _worn = _body;
            _body.Model.Visor(0);
            _body.SeenFromInside(true);
            _crew = new SeatedCrew(_body);
            _crew.Sit(cabin);
            _body.Model.Root.gameObject.SetActive(false);
            _hands = new PilotHands(_body, cabin);
            _crew.Sit(cabin);
            Screens = new CrewScreens(cabin, paints);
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
                Screens.On = value;
                _worn.Model.Root.gameObject.SetActive(value);
                // For the sunlight that comes in through the windows.
                _shadows?.Dispose();
                _shadows = value ? new CloseShadows() : null;
            }
        }

        public void Look(Vector2 looked)
        {
            if (_afloat != null) _afloat.Look(looked);
            else _crew.Look(looked);
        }

        /// <summary>They're out of their seat, whether the player looks through their eyes or not.</summary>
        public Afloat? Afloat => _afloat;
        /// <summary>The seat is close enough to get back into.</summary>
        public bool AtSeat => _afloat != null && Vector3.Distance(_afloat.At, _crew.Eyes().at) < SeatReach;

        /// <param name="bay">The cargo bay under the cabin, if there's a way down to one.</param>
        public void GetUp(CargoBayModel? bay)
        {
            if (_afloat != null || !(_cabin is CrewDeckModel deck)) return;
            _before = _crew.Eyes();
            _since = 0;
            _afloat = new Afloat(deck, bay, _rocket.Root, _before.at + GetsUp, _before.look * Vector3.forward);
            _hands.LetGo();
            _floating = new FloatingBody(_worn, _cabin, _afloat);
        }

        /// <summary>They're outside the ship.</summary>
        public bool Out => _afloat != null && _afloat.Out;
        /// <summary>The player looks at themselves from behind, outside the ship.</summary>
        public bool FromBehind;
        /// <summary>From where, seen from their eyes.</summary>
        private static readonly Vector3 Behind = new Vector3(0.45f, 0.35f, -2.8f);

        /// <summary>Changes from one suit into the other at the lockers.</summary>
        /// <param name="outside">The ship's outside, for them to bump into.</param>
        public void ChangeSuit(IEnumerable<MeshFilter> outside)
        {
            if (_afloat == null) return;
            Wear(!_afloat.Suited);
            _afloat.Wear(!_afloat.Suited, outside);
            _floating = new FloatingBody(_worn, _cabin, _afloat);
        }

        private void Wear(bool spacewalkSuit)
        {
            if (spacewalkSuit && _spacewalk == null)
            {
                _spacewalk = new AstronautMover(new AstronautModel(_paints.SpacewalkSuit), _paints.SpacewalkSuit);
                _spacewalk.Model.Visor(0);
                _spacewalk.SeenFromInside(true);
            }
            _worn.Model.Root.gameObject.SetActive(false);
            _worn = spacewalkSuit ? _spacewalk! : _body;
        }

        /// <param name="slowly">False to be back in the seat right away.</param>
        public void SitDown(bool slowly)
        {
            if (_afloat == null) return;
            _before = (_afloat.At, _afloat.Looks);
            _since = slowly ? 0 : Gets;
            _afloat.Dispose();
            _afloat = null;
            _floating = null;
            FromBehind = false;
            Wear(false);
            _crew.Sit(_cabin);
        }

        /// <summary>Reaches for something on the panel. Whoever is out of the seat can't.</summary>
        public void Press(PanelButton button)
        {
            if (_inside && _afloat == null) _hands.Press(button);
        }

        /// <summary>How many hands hold on to something, for someone afloat.</summary>
        public int Holding => _floating?.Holding ?? 0;

        /// <summary>Tells the screens what they can't see from the flight itself.</summary>
        public void Tell(Aboard now, Func<IEnumerable<Milestone>> today)
        {
            now.Seated = _afloat == null;
            Screens.Show(now, _rocket.Root, today);
        }

        /// <summary>Puts the camera in the seat, or gives it back.</summary>
        /// <param name="pushed">What the engines and the air do to the rocket, in m/s² along its nose.</param>
        /// <param name="steers">How far the player pushes the stick to the right and ahead, from -1 to 1.</param>
        public void Follow(ChaseCamera chase, double pushed, Vector2 steers, float seconds)
        {
            if (!Inside)
            {
                chase.Eyes = null;
                return;
            }
            // Pressed back into the seat, away from the nose.
            Vector3 goal = Vector3.down * Mathf.Clamp((float)pushed * Gives, -GivesAtMost, GivesAtMost);
            _head = Vector3.Lerp(_head, goal, 1 - Mathf.Exp(-GivesIn * seconds));
            var (at, look) = _afloat == null ? _crew.Eyes() : (_afloat.At, _afloat.Looks);
            _since += seconds;
            if (!Out) FromBehind = false;
            _worn.SeenFromInside(!FromBehind);
            _worn.Model.Root.gameObject.SetActive(_since > Arrives * Gets);
            float indoors = _afloat?.Indoors ?? 1;
            _worn.Model.InRoom(indoors > 0 ? _cabin.Cabin.up : (Vector3?)null, indoors);
            if (_floating != null) _floating.Show(seconds);
            else
            {
                _crew.Sit(_cabin);
                _hands.Show(steers, seconds);
            }
            if (_since < Gets)
            {
                float there = Mathf.SmoothStep(0, 1, _since / Gets);
                (at, look) = (Vector3.Lerp(_before.at, at, there), Quaternion.Slerp(_before.look, look, there));
            }
            if (FromBehind) at += look * Behind.normalized * _afloat!.Room(look * Behind.normalized, 0.25f, Behind.magnitude);
            Transform cabin = _cabin.Cabin, root = _rocket.Root;
            Quaternion turned = Quaternion.Inverse(root.rotation) * cabin.rotation;
            chase.Eyes = (ToUnity.Back(root.InverseTransformPoint(cabin.TransformPoint(at + _head))), ToUnity.Back(turned * look));
        }

        public void Dispose()
        {
            _shadows?.Dispose();
            _afloat?.Dispose();
            Screens.Dispose();
            _body.Dispose();
            _spacewalk?.Dispose();
        }
    }
}
