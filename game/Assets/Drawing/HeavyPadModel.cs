using System;
using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>
    /// The heavy lifter's raised pad and its red tower, from art/outer-banks/heavy_pad.py. Eight clamps hold the rocket and an arm fuels the ship.
    /// Places and turns here are the ones in that file: x toward the tower, z up from the rocket's skirt, and turns seen from above.
    /// </summary>
    public sealed class HeavyPadModel
    {
        /// <summary>Turns the tower to the north, in degrees.</summary>
        private const float Turn = 90;
        /// <summary>The flat ground in the model.</summary>
        private const float Ground = -16;
        private const int Clamps = 8;
        private const float ClampPin = 9.7f, ClampOpens = 38;
        /// <summary>Where the fuel arm hinges, which way it points to reach the ship, and how far it swings away.</summary>
        private static readonly Vector3 FuelHinge = new Vector3(22, -7.2f, 60.6f);
        private const float FuelReaches = -10.1f, FuelSwings = 105;
        /// <summary>Seconds.</summary>
        private const double ClampTime = 0.45, FuelTime = 2.6;
        /// <summary>Where the catch arms hinge, and how far each stands from the middle.</summary>
        private const float Pivot = (float)CatchTower.Hinge, Apart = 6;
        /// <summary>The rams that swing them, from the carriage to the arm, and the cables that lift the carriage.</summary>
        private static readonly Vector3 RamSeat = new Vector3(16.9f, 1.3f, -3.2f), RamEye = new Vector3(-4.5f, -0.1f, -3.2f);
        private const float CablesAt = 17.7f, CablesFrom = 3.6f, CablesTo = 99;
        private static readonly float[] Cables = { -2.6f, -2.2f, 2.2f, 2.6f };

        public readonly Transform Root;
        public readonly WaterModel Water;
        /// <summary>The way up for the large ship's crew, and how it moves.</summary>
        public readonly CrewTowerModel CrewTower;
        public readonly CrewTower Crew = Flight.CrewTower.Heavy();
        private readonly CelestialBody _body;
        private readonly Transform _model;
        private readonly Transform[] _clamps = new Transform[Clamps];
        private readonly Transform _fuelArm;
        private Transform _carriage = null!;
        private readonly Transform[] _arms = new Transform[2], _rams = new Transform[2], _rods = new Transform[2], _cables = new Transform[Cables.Length];
        /// <summary>Seconds since the rocket left, and since a booster was put back.</summary>
        private double _since, _back;

        public HeavyPadModel(CelestialBody body, Paints paints)
        {
            _body = body;
            Root = new GameObject("Heavy pad").transform;
            _model = UnityEngine.Object.Instantiate(paints.HeavyPad, Root).transform;
            _model.SetLocalPositionAndRotation(new Vector3(0, -Ground, 0), Quaternion.Euler(0, Turn, 0));
            Water = new WaterModel(Root, LaunchPad.Raised, paints);
            Transform clamp = Child("Clamp");
            for (int i = 0; i < Clamps; i++) _clamps[i] = i == 0 ? clamp : UnityEngine.Object.Instantiate(clamp, _model);
            _fuelArm = Child("Fuel arm");
            _fuelArm.localPosition = Place(FuelHinge);
            HangArms();
            CrewTower = new CrewTowerModel(Crew, paints.ShipWalkway, Root);
            Swing(CatchTower.Waiting);
            Settle(false);
        }

        private Transform Child(string name)
        {
            Transform child = _model.Find(name);
            return child != null ? child : throw new MissingReferenceException($"The heavy lifter's pad has no {name}.");
        }

        private static Vector3 Place(Vector3 blender) => new Vector3(-blender.x, blender.z, -blender.y);
        private static Quaternion Turned(float degrees) => Quaternion.Euler(0, -degrees, 0);

        /// <summary>Finds what the carriage, the arms and the cables are made of. The first arm is the one to the east.</summary>
        private void HangArms()
        {
            _carriage = Child("Carriage");
            Transform arm = Child("Catch arm"), ram = Child("Swing ram"), rod = Child("Swing rod"), cable = Child("Lift cable");
            for (int i = 0; i < 2; i++) (_arms[i], _rams[i], _rods[i]) = (Copy(arm, i), Copy(ram, i), Copy(rod, i));
            for (int i = 0; i < Cables.Length; i++) _cables[i] = Copy(cable, i);

            Transform Copy(Transform of, int which) => which == 0 ? of : UnityEngine.Object.Instantiate(of, _model);
        }

        /// <summary>Puts the carriage and the catch arms somewhere.</summary>
        public void Swing(CatchTower.Pose pose)
        {
            var up = new Vector3(0, 0, (float)pose.Rail + Ground);
            _carriage.localPosition = Place(up);
            for (int i = 0; i < 2; i++)
            {
                int side = i == 0 ? -1 : 1;
                float open = -side * (float)(i == 0 ? pose.East : pose.West) * Mathf.Deg2Rad;
                Vector3 seat = up + new Vector3(RamSeat.x, side * RamSeat.y, RamSeat.z);
                Vector3 hinge = up + new Vector3(Pivot, side * Apart, 0), reach = new Vector3(RamEye.x, side * RamEye.y, RamEye.z);
                Vector3 eye = hinge + new Vector3(reach.x * Mathf.Cos(open) - reach.y * Mathf.Sin(open), reach.x * Mathf.Sin(open) + reach.y * Mathf.Cos(open), reach.z);
                Quaternion along = Turned(Mathf.Atan2(eye.y - seat.y, eye.x - seat.x) * Mathf.Rad2Deg);
                _arms[i].SetLocalPositionAndRotation(Place(hinge), Turned(open * Mathf.Rad2Deg));
                _rams[i].SetLocalPositionAndRotation(Place(seat), along);
                _rods[i].SetLocalPositionAndRotation(Place(eye), along);
            }
            for (int i = 0; i < Cables.Length; i++)
            {
                _cables[i].localPosition = Place(up + new Vector3(CablesAt, Cables[i], CablesFrom));
                _cables[i].localScale = new Vector3(1, CablesTo - up.z - CablesFrom, 1);
            }
        }

        /// <summary>Puts everything that moves straight where it belongs.</summary>
        /// <param name="crewed">Whether the crew's walkway goes to the ship.</param>
        public void Settle(bool held, bool crewed = false)
        {
            Crew.Put(!crewed);
            CrewTower.Show(Crew);
            _since = held ? 0 : FuelTime;
            _back = 0;
            Pose();
        }

        /// <summary>Swings the crew's walkway away from the ship or back to it, a little more each frame.</summary>
        public void SwingCrewArm(double seconds, bool away)
        {
            if (away ? Crew.Away == 1 : Crew.Docked) return;
            Crew.MoveArm(seconds, away);
            CrewTower.Show(Crew);
        }

        /// <summary>Lets go of the rocket, a little more each frame.</summary>
        public void Release(double seconds)
        {
            if (_since >= FuelTime) return;
            _since += seconds;
            Pose();
        }

        /// <summary>Closes the clamps on a booster that has been put back, or opens them once it's gone, a little more each frame.</summary>
        public void Hold(bool booster, double seconds)
        {
            double back = Math.Clamp(_back + (booster ? seconds : -seconds), 0, ClampTime);
            if (back == _back) return;
            _back = back;
            Pose();
        }

        private void Pose()
        {
            float open = Mathf.SmoothStep(0, 1, (float)(_since / ClampTime)) * (1 - Mathf.SmoothStep(0, 1, (float)(_back / ClampTime))), away = Mathf.SmoothStep(0, 1, (float)(_since / FuelTime));
            for (int i = 0; i < Clamps; i++)
            {
                float turn = 360f / Clamps * (i + 0.5f), radians = turn * Mathf.Deg2Rad;
                _clamps[i].SetLocalPositionAndRotation(Place(new Vector3(ClampPin * Mathf.Cos(radians), ClampPin * Mathf.Sin(radians), 0)),
                    Turned(turn) * Quaternion.AngleAxis(ClampOpens * open, Vector3.forward));
            }
            _fuelArm.localRotation = Turned(FuelReaches + FuelSwings * away);
        }

        public Placement At(double time)
        {
            Vec3d place = LaunchPad.Raised.Middle(_body, time);
            return new Placement(time, place, CelestialBody.Upright(place));
        }
    }
}
