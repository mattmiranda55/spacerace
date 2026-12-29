using System;
using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>
    /// The inside of the large ship's crew section, from art/ship-cabin, with its windows and its two doors. The rest of the outside is in the part's own model.
    /// Places in the cabin are X to the right of someone who looks at the big windows from outside, Y up from the main floor, and Z away from those windows.
    /// </summary>
    public sealed class CrewDeckModel : ICabin
    {
        public const string Part = CrewTower.CrewDeck;
        /// <summary>The upper deck, where the seats are.</summary>
        public const float Deck = 2.70f;
        /// <summary>Where someone's feet are at the bottom of the ladder, on its lowest and highest steps, and once they're on the deck.</summary>
        public static readonly Vector3 LadderFoot = new Vector3(-2.75f, 0, 1.25f), LadderLow = new Vector3(-2.75f, 0, 1.14f), LadderHigh = new Vector3(-2.75f, Deck + 0.03f, 0.34f), LadderTop = new Vector3(-2.75f, Deck, -0.62f);
        /// <summary>The inner door swings in this far, and the outer one slides this far round the ship, in degrees.</summary>
        private const float HatchOpens = 96, DoorSlides = 15.4f;
        /// <summary>The outer one is all the way open when the inner one has only just begun.</summary>
        private const float DoorFirst = 0.45f;

        public Transform Cabin { get; }
        /// <summary>The player's: the left one in the middle, for someone who sits in it.</summary>
        public Seat Seat { get; } = new Seat(new Vector3(-0.4227f, 3.46f, -2.8286f), Quaternion.Euler(0, 8.5f, 0) * Quaternion.Euler(-27, 0, 0) * Quaternion.Euler(0, 180, 0));

        private readonly Transform _hatch, _door;
        private readonly GameObject[] _inside;
        private readonly Renderer _panes;
        private readonly Material _dark, _clear;

        /// <param name="part">The crew section's own part of a rocket's model.</param>
        /// <param name="copy">Makes a copy of something else that's modeled for it.</param>
        public CrewDeckModel(Transform part, Func<string, Transform, Transform> copy, Paints paints)
        {
            Cabin = UnityEngine.Object.Instantiate(paints.ShipCabin, part).transform.GetChild(0);
            _hatch = Child("Hatch");
            _inside = new[] { Child("Cabin").gameObject, Child("Screens").gameObject, _hatch.gameObject };
            Solid = Child("Solid");
            _panes = Attached(" panes").GetComponentInChildren<Renderer>();
            _door = Attached(" door");
            (_dark, _clear) = (_panes.sharedMaterial, paints.CapsuleWindowClear);
            Inside(false);
            Open(0);

            Transform Attached(string name)
            {
                Transform piece = copy(Part + name, part);
                piece.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                return piece;
            }
        }

        /// <summary>Simple shapes to bump into, which are never drawn.</summary>
        public readonly Transform Solid;
        /// <summary>The inner door, which is solid too.</summary>
        public Transform Hatch => _hatch;

        private Transform Child(string name)
        {
            Transform child = Cabin.Find(name);
            return child != null ? child : throw new MissingReferenceException($"The ship's cabin has no {name}.");
        }

        public void Inside(bool shows)
        {
            foreach (GameObject thing in _inside) thing.SetActive(shows);
            _panes.sharedMaterial = shows ? _clear : _dark;
        }

        /// <param name="open">From 0 for shut to 1, both doors.</param>
        public void Open(float open)
        {
            _door.localRotation = Quaternion.Euler(0, -DoorSlides * Mathf.SmoothStep(0, 1, open / DoorFirst), 0);
            _hatch.localRotation = Quaternion.Euler(0, -HatchOpens * Mathf.SmoothStep(0, 1, (open - DoorFirst) / (1 - DoorFirst)), 0);
        }
    }
}
