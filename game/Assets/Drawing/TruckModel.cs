using System;
using System.Linq;
using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>The kei truck from Blender. Its place is on the ground under the front axle, and it looks along +Z.</summary>
    public sealed class TruckModel
    {
        /// <summary>Its middle ahead of its place, and half its size, in meters.</summary>
        public const float Middle = -1.12f, HalfLong = 1.95f, HalfWide = 1.1f;
        /// <summary>Beside the road, facing whoever comes from the pad, with the driver's door on the road's side.</summary>
        public static readonly Vector3 Parked = new Vector3(-29.1f, 0.03f, -19.6f);
        public const float ParkedTurn = -117;

        private const float DoorOpens = 62;
        /// <summary>The steering wheel's middle, and straight out of it toward the driver.</summary>
        public static readonly Vector3 WheelAt = new Vector3(0.345f, 1.035f, 0.265f), WheelAxis = new Vector3(0, 0.7431f, -0.6691f);
        public const float WheelRadius = 0.182f;
        /// <summary>How far the steering wheel turns, in degrees.</summary>
        private const float WheelTurns = 150;
        /// <summary>Straight out of the dials, how far a hand goes round them, and what they show when it's all the way.</summary>
        private static readonly Vector3 DialAxis = new Vector3(0, 0.2419f, -0.9703f);
        private const float DialTurns = 270, MostKmh = 120, MostRevs = 8_000, RevsInBlender = 0.35f;
        /// <summary>The beacon's flashes a second, and how much of the time it's lit.</summary>
        private const float Flashes = 1.4f, LitPart = 0.35f;

        public readonly Transform Root;
        private readonly Paints _paints;
        private readonly Transform[][] _wheels, _doors;
        private readonly Vector3[] _wheelsAt;
        private readonly Transform[] _steering, _speedHand, _revHand;
        private readonly Renderer[] _beacon, _brakes;
        private readonly Material _beaconDark, _brakesDark;

        public TruckModel(Paints paints)
        {
            _paints = paints;
            Root = UnityEngine.Object.Instantiate(paints.Truck).transform;
            Root.name = "Kei truck";
            _wheels = new[] { Piece("Wheel front left"), Piece("Wheel front right"), Piece("Wheel back left"), Piece("Wheel back right") };
            _wheelsAt = Array.ConvertAll(_wheels, wheel => wheel[0].localPosition);
            _doors = new[] { Piece("Door left"), Piece("Door right") };
            (_steering, _speedHand, _revHand) = (Piece("Steering wheel"), Piece("Speed hand"), Piece("Rev hand"));
            _beacon = Array.ConvertAll(Piece("Beacon"), piece => piece.GetComponent<Renderer>());
            _brakes = Array.ConvertAll(Piece("Brake lamps"), piece => piece.GetComponent<Renderer>());
            (_beaconDark, _brakesDark) = (_beacon[0].sharedMaterial, _brakes[0].sharedMaterial);
        }

        /// <summary>A piece up close and from farther away. Both move together.</summary>
        private Transform[] Piece(string name)
        {
            Transform[] both = Root.Cast<Transform>().Where(child => child.name.StartsWith(name + "_LOD", StringComparison.Ordinal)).ToArray();
            return both.Length == 2 ? both : throw new MissingReferenceException($"The truck has {both.Length} pieces called {name}.");
        }

        /// <summary>How far the steering wheel is turned to the right, in degrees.</summary>
        public float Steered { get; private set; }

        /// <param name="driven">Whether someone's driving it.</param>
        public void Show(Truck truck, bool driven, float time)
        {
            for (int i = 0; i < _wheels.Length; i++)
            {
                Wheel wheel = truck.Wheels[i];
                Quaternion turn = Quaternion.Euler(0, (float)truck.SteerOf(wheel) * Mathf.Rad2Deg, 0) * Quaternion.Euler((float)(wheel.Turned % (2 * Math.PI)) * Mathf.Rad2Deg, 0, 0);
                foreach (Transform piece in _wheels[i]) piece.SetLocalPositionAndRotation(_wheelsAt[i] + Vector3.up * (float)wheel.Up, turn);
            }
            Steered = (float)(truck.Steer / Truck.MostSteer) * WheelTurns;
            Turn(_steering, Steered, WheelAxis);
            Turn(_speedHand, DialTurns * Mathf.Clamp01((float)Math.Abs(truck.Speed) * 3.6f / MostKmh), DialAxis);
            Turn(_revHand, DialTurns * ((driven ? (float)truck.Gearbox.Revs / MostRevs : 0) - RevsInBlender), DialAxis);
            bool flash = driven && Mathf.Repeat(time * Flashes, 1) < LitPart;
            foreach (Renderer piece in _beacon) piece.sharedMaterial = flash ? _paints.BeaconLit : _beaconDark;
            foreach (Renderer piece in _brakes) piece.sharedMaterial = driven && truck.Braking ? _paints.BrakesLit : _brakesDark;
        }

        /// <param name="open">From 0 for shut to 1.</param>
        public void Door(bool right, float open) => Turn(_doors[right ? 1 : 0], right ? -DoorOpens * open : DoorOpens * open, Vector3.up);

        private static void Turn(Transform[] piece, float degrees, Vector3 axis)
        {
            foreach (Transform one in piece) one.localRotation = Quaternion.AngleAxis(degrees, axis);
        }
    }
}
