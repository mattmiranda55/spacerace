using System;
using System.Linq;
using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>
    /// The crew tower from art/crew-tower, standing on the first pad. Its model has X from the rocket toward the tower, Y up from the walkway's floor,
    /// and Z to the left of someone who looks from the rocket.
    /// </summary>
    public sealed class CrewTowerModel
    {
        /// <summary>How far the arm swings, in degrees, and how flat the hood folds.</summary>
        private const float ArmSwings = 100, HoodFolds = 0.4f;
        /// <summary>The doors are modeled open. This is how far each half slides.</summary>
        private const float DoorSlides = 0.56f;
        /// <summary>How far the dials' hands go from the walkway down to the ground, in degrees.</summary>
        private const float DialTurns = 156;
        /// <summary>The ram that swings the arm, from the tower to the arm, with the arm out to the rocket.</summary>
        private static readonly Vector3 RamFrom = new Vector3(16.2f, -3.3f, -0.9f), RamTo = new Vector3(13.9f, -2.5f, -0.8f);

        public readonly Transform Root;
        private readonly Transform _arm, _hood, _cab, _cabHand, _ram, _ramBody;
        private readonly Transform[] _cabDoors, _stopHands;
        /// <summary>For each stop from the top down.</summary>
        private readonly Transform[][] _shaftDoors;
        private readonly Vector3 _hinge;

        /// <summary>What can be walked on and moves, for whoever keeps track of what's solid.</summary>
        public readonly Transform[] Moving;
        /// <summary>What can be walked on and stands still.</summary>
        public readonly Transform[] Still;

        public CrewTowerModel(Transform pad, Paints paints)
        {
            Root = UnityEngine.Object.Instantiate(paints.CrewTower, pad).transform;
            Root.name = "Crew tower";
            Root.SetLocalPositionAndRotation(new Vector3(0, (float)CrewTower.Floor, 0), Quaternion.Euler(0, (float)(-CrewTower.Turn / Constants.Degree), 0));
            _arm = Child("Arm_LOD0");
            _hinge = _arm.localPosition;
            (_hood, _cab, _cabHand, _ram, _ramBody) = (Child("Hood"), Child("Cab"), Child("Cab hand"), Child("Ram"), Child("Ram body"));
            Transform inside = Child("Arm inside_LOD0");
            foreach (Transform part in new[] { inside, Child("Arm_LOD1"), _hood }) part.SetParent(_arm, true);
            _cabDoors = Halves("Cab door");
            _shaftDoors = Enumerable.Range(0, 4).Select(stop => Halves("Shaft door", " " + stop)).ToArray();
            _stopHands = Enumerable.Range(0, 4).Select(stop => Child("Stop hand " + stop)).ToArray();
            foreach (Transform part in _cabDoors.Append(_cabHand)) part.SetParent(_cab, true);
            Moving = new[] { _arm, inside, _hood, _cab }.Concat(_cabDoors).Concat(_shaftDoors.SelectMany(halves => halves)).ToArray();
            Still = new[] { Child("Tower_LOD0"), Child("Landing_LOD0") };

            Transform[] Halves(string name, string stop = "") => new[] { Child(name + " a" + stop), Child(name + " b" + stop) };
        }

        private Transform Child(string name)
        {
            Transform child = Root.Find(name);
            return child != null ? child : throw new MissingReferenceException($"The crew tower has no {name}.");
        }

        public void Show(CrewTower tower)
        {
            // Seen from above it swings against the clock, away from the pad's own tower.
            Quaternion swung = Quaternion.Euler(0, -ArmSwings * (float)tower.Away, 0);
            _arm.localRotation = swung;
            _hood.localScale = new Vector3(Mathf.Lerp(1, HoodFolds, (float)tower.Folded), 1, 1);
            Vector3 eye = _hinge + swung * (RamTo - _hinge);
            Quaternion along = Quaternion.LookRotation(eye - RamFrom) * Quaternion.Inverse(Quaternion.LookRotation(RamTo - RamFrom));
            _ram.SetLocalPositionAndRotation(eye, along);
            _ramBody.SetLocalPositionAndRotation(RamFrom, along);

            Lift lift = tower.Lift;
            float down = 1 - (float)(lift.Height / lift.Rise);
            _cab.localPosition = new Vector3(_cab.localPosition.x, (float)(lift.Height - lift.Rise), 0);
            Slide(_cabDoors, (float)lift.Open, 0);
            bool top = lift.Height == lift.Rise, ground = lift.Height == 0;
            for (int stop = 0; stop < _shaftDoors.Length; stop++)
                Slide(_shaftDoors[stop], stop == 0 && top || stop == _shaftDoors.Length - 1 && ground ? (float)lift.Open : 0, null);
            Point(_cabHand, down);
            foreach (Transform hand in _stopHands) Point(hand, down);
        }

        private static void Slide(Transform[] halves, float open, float? height)
        {
            float shut = DoorSlides * (1 - Mathf.SmoothStep(0, 1, open));
            for (int i = 0; i < 2; i++)
            {
                Vector3 at = halves[i].localPosition;
                halves[i].localPosition = new Vector3(at.x, height ?? at.y, i == 0 ? shut : -shut);
            }
        }

        /// <summary>The hands are modeled at the walkway's end of the dial, and go over the top to the ground's end.</summary>
        private static void Point(Transform hand, float down)
        {
            float side = hand.GetComponent<MeshFilter>().sharedMesh.bounds.center.z > 0 ? -1 : 1;
            hand.localRotation = Quaternion.Euler(side * DialTurns * down, 0, 0);
        }
    }
}
