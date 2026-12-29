using System;
using System.Linq;
using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>
    /// The lift and the walkway that a crew takes to their rocket, on the first pad's own crew tower or on the heavy pad's red one. The model has X from the rocket
    /// toward the tower, Y up from the walkway's floor, and Z to the left of someone who looks from the rocket.
    /// </summary>
    public sealed class CrewTowerModel
    {
        /// <summary>How flat the hood folds.</summary>
        private const float HoodFolds = 0.4f;
        /// <summary>The doors are modeled open. This is how far each half slides.</summary>
        private const float DoorSlides = 0.56f;
        /// <summary>How far the dials' hands go from the walkway down to the ground, in degrees.</summary>
        private const float DialTurns = 156;
        /// <summary>The ram that swings the arm, from the tower to the arm, with the arm out to the rocket.</summary>
        private static readonly Vector3 RamFrom = new Vector3(16.2f, -3.3f, -0.9f), RamTo = new Vector3(13.9f, -2.5f, -0.8f);

        public readonly Transform Root;
        private readonly Transform _arm, _hood, _cab, _cabHand;
        /// <summary>Only the first pad's has a ram. The other one turns with a motor.</summary>
        private readonly Transform? _ram, _ramBody;
        private readonly Transform[] _cabDoors, _stopHands;
        /// <summary>For each stop from the top down.</summary>
        private readonly Transform[][] _shaftDoors;
        private const float LiningBack = 0.003f;
        private readonly Vector3 _hinge, _cabAt;
        /// <summary>How the lift is turned from one with its doors toward the rocket.</summary>
        private readonly Quaternion _faces;

        /// <summary>What can be walked on and moves, for whoever keeps track of what's solid.</summary>
        public readonly Transform[] Moving;
        /// <summary>What can be walked on and stands still.</summary>
        public readonly Transform[] Still;

        public CrewTowerModel(CrewTower tower, GameObject model, Transform pad)
        {
            Root = UnityEngine.Object.Instantiate(model, pad).transform;
            Root.name = "Crew tower";
            Root.SetLocalPositionAndRotation(new Vector3(0, (float)tower.Floor, 0), Quaternion.Euler(0, (float)(-tower.Turn / Constants.Degree), 0));
            _arm = Child("Arm_LOD0");
            _hinge = _arm.localPosition;
            (_hood, _cab, _cabHand, _ram, _ramBody) = (Child("Hood"), Child("Cab"), Child("Cab hand"), Root.Find("Ram"), Root.Find("Ram body"));
            _cabAt = _cab.localPosition;
            _faces = tower.FacesRocket ? Quaternion.identity : Quaternion.Euler(0, -90, 0);
            int stops = 0;
            while (Root.Find("Stop hand " + stops) != null) stops++;
            Transform inside = Child("Arm inside_LOD0");
            foreach (Transform part in new[] { inside, Child("Arm_LOD1"), _hood }) part.SetParent(_arm, true);
            // The walkway's lining ends exactly where its outside does, and the two would flicker.
            if (!tower.FacesRocket) inside.localPosition += Vector3.left * LiningBack;
            // It folds along its own x, whichever way the door is.
            _hood.localRotation = Quaternion.Euler(0, -(float)tower.DoorTurn, 0);
            _cabDoors = Halves("Cab door");
            _shaftDoors = Enumerable.Range(0, stops).Select(stop => Halves("Shaft door", " " + stop)).ToArray();
            _stopHands = Enumerable.Range(0, stops).Select(stop => Child("Stop hand " + stop)).ToArray();
            foreach (Transform part in _cabDoors.Append(_cabHand)) part.SetParent(_cab, true);
            Moving = new[] { _arm, inside, _hood, _cab }.Concat(_cabDoors).Concat(_shaftDoors.SelectMany(halves => halves)).ToArray();
            Still = new[] { Root.Find("Tower_LOD0"), Root.Find("Landing_LOD0") }.Where(piece => piece != null).ToArray();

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
            Quaternion swung = Quaternion.Euler(0, -(float)(tower.SwingsBy * tower.Away), 0);
            _arm.localRotation = swung;
            _hood.localScale = new Vector3(Mathf.Lerp(1, HoodFolds, (float)tower.Folded), 1, 1);
            if (_ram != null && _ramBody != null) Push(_ram, _ramBody, swung);
            Move(tower.Lift);
        }

        private void Push(Transform ram, Transform body, Quaternion swung)
        {
            Vector3 eye = _hinge + swung * (RamTo - _hinge);
            Quaternion along = Quaternion.LookRotation(eye - RamFrom) * Quaternion.Inverse(Quaternion.LookRotation(RamTo - RamFrom));
            ram.SetLocalPositionAndRotation(eye, along);
            body.SetLocalPositionAndRotation(RamFrom, along);
        }

        private void Move(Lift lift)
        {
            float down = 1 - (float)(lift.Height / lift.Rise);
            _cab.localPosition = _cabAt + Vector3.up * (float)(lift.Height - lift.Rise);
            Slide(_cabDoors, (float)lift.Open);
            bool top = lift.Height == lift.Rise, ground = lift.Height == 0;
            for (int stop = 0; stop < _shaftDoors.Length; stop++)
                Slide(_shaftDoors[stop], stop == 0 && top || stop == _shaftDoors.Length - 1 && ground ? (float)lift.Open : 0);
            Point(_cabHand, down);
            foreach (Transform hand in _stopHands) Point(hand, down);
        }

        private void Slide(Transform[] halves, float open)
        {
            float shut = DoorSlides * (1 - Mathf.SmoothStep(0, 1, open));
            for (int i = 0; i < 2; i++)
            {
                // The lift's own doors move with it, so their place is seen from the cab.
                Vector3 at = halves[i].parent == _cab ? Vector3.zero : new Vector3(_cabAt.x, halves[i].localPosition.y, _cabAt.z);
                halves[i].localPosition = at + _faces * Vector3.forward * (i == 0 ? shut : -shut);
            }
        }

        /// <summary>The hands are modeled at the walkway's end of the dial, and go over the top to the ground's end.</summary>
        private void Point(Transform hand, float down)
        {
            float side = (Quaternion.Inverse(_faces) * hand.GetComponent<MeshFilter>().sharedMesh.bounds.center).z > 0 ? -1 : 1;
            hand.localRotation = Quaternion.AngleAxis(side * DialTurns * down, _faces * Vector3.right);
        }
    }
}
