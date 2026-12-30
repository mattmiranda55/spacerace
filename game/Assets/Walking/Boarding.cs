using System;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Walking
{
    /// <summary>Riding the lifts up to the rockets, climbing through the capsule's hatch into a seat, and in the large ship up the ladder and into one of its seats.</summary>
    public sealed class Boarding
    {
        private enum Move { None, IntoCapsule, UpLadder, DownLadder, IntoShipSeat }

        /// <summary>Seconds to climb into a seat, for the door to shut after that, and until the flight starts.</summary>
        private const float Climbs = 4.2f, SitsDown = 2.8f, Shuts = 1.8f, Settles = 0.7f;
        /// <summary>When they're through the hatch and when they start to turn around, as parts of the climb.</summary>
        private const float AtHatch = 0.3f, Through = 0.62f;
        /// <summary>A cabin only has to be drawn for someone this close to its walkway's height, in meters, and this close to its tower. The ship's doors open on the way up.</summary>
        private const double SeesCabin = 4, OnTower = 60, OpensBelow = 16, OpenBelow = 7;
        /// <summary>On the way into the capsule, in the cabin.</summary>
        private static readonly Vector3 Outside = new Vector3(0, 1.2f, -2.5f), Within = new Vector3(0, 1.5f, -1.05f);
        /// <summary>Seconds to get on the ladder and off it, and how fast they climb.</summary>
        private const float GetsOn = 0.7f, ClimbSpeed = 0.95f;
        /// <summary>How much each of the ladder's steps shows in someone's view, in meters.</summary>
        private const float Bobs = 0.018f;
        /// <summary>From how far they can take hold of the ladder or sit down, in meters.</summary>
        private const float LadderReach = 0.95f, SeatReach = 1.5f;
        /// <summary>On the way into the seat the eyes go over here, seen from where they'll be.</summary>
        private static readonly Vector3 OverTheSeat = new Vector3(0, 0.38f, 0.42f);

        /// <summary>From the middle of the ship's cabin to its walls, in meters.</summary>
        private const float ShipWide = 4.3f;

        private readonly Site _site;
        private readonly AstronautMover _body;
        private readonly SeatedCrew _crew;
        private readonly LadderClimber _climber;
        /// <summary>Where they stand on the ladder, in the cabin, and from 0 to 1 how much they're on it.</summary>
        private Vector3 _climbs;
        private float _on;
        private readonly TowerSounds _sounds;
        private Move _move;
        private float _time;
        private Vector3 _from;
        private double _turnedFrom;
        private bool _shut;

        public Boarding(Site site, AstronautMover body, TowerSounds sounds)
        {
            (_site, _body, _sounds) = (site, body, sounds);
            _crew = new SeatedCrew(body);
            _climber = new LadderClimber(body);
        }

        /// <summary>The way up that someone is closest to.</summary>
        public CrewWay Closest { get; private set; } = null!;
        /// <summary>In the middle of a move that nobody steers.</summary>
        public bool Busy => _move != Move.None;
        public bool OnLadder => _move == Move.UpLadder || _move == Move.DownLadder;
        public bool InShip => _move == Move.IntoShipSeat;
        private float Sits => InShip ? SitsDown : Climbs;
        /// <summary>In the seat with the door shut.</summary>
        public bool Ready => Busy && !OnLadder && _time >= Sits + Shuts + Settles;

        /// <summary>Whether there's something here to use: a lift, a hatch, the ladder or a seat.</summary>
        public bool InReach(Walker walker) => !Busy && (Next(walker.Feet) != Move.None || Going(walker.Feet) != null);

        private CrewWay Near(Vec3d feet) => _site.ToShip.From(feet) < _site.ToCapsule.From(feet) ? _site.ToShip : _site.ToCapsule;

        /// <summary>What someone who stands here can climb or sit in.</summary>
        private Move Next(Vec3d feet)
        {
            if (_site.ToCapsule.Tower.AtHatch(feet)) return Move.IntoCapsule;
            Vector3 at = _site.InShip.inverse.MultiplyPoint3x4(Of(feet));
            if (Reaches(CrewDeckModel.LadderFoot, LadderReach)) return Move.UpLadder;
            Vector3 seat = _site.Ship.Seat.At;
            if (Reaches(new Vector3(seat.x, CrewDeckModel.Deck, seat.z), SeatReach)) return Move.IntoShipSeat;
            return Reaches(CrewDeckModel.LadderTop, LadderReach) ? Move.DownLadder : Move.None;

            bool Reaches(Vector3 spot, float far) => Math.Abs(at.y - spot.y) < 0.4f && new Vector2(at.x - spot.x, at.z - spot.z).magnitude < far;
        }

        /// <summary>Where the lift would go for someone who stands here, if anywhere.</summary>
        private bool? Going(Vec3d feet)
        {
            CrewTower tower = Near(feet).Tower;
            Lift lift = tower.Lift;
            if (lift.Moving) return null;
            if (tower.InCab(feet)) return lift.Open == 1 ? !lift.Up : (bool?)null;
            return tower.AtDoors(feet) is bool top && top != lift.Up ? top : (bool?)null;
        }

        public void Use(Walker walker)
        {
            Move next = Next(walker.Feet);
            if (next == Move.None)
            {
                if (Going(walker.Feet) is bool up) Near(walker.Feet).Tower.Lift.Send(up);
                return;
            }
            (_move, _time, _shut) = (next, 0, false);
            _from = _site.InShip.inverse.MultiplyPoint3x4(Of(walker.Feet));
            _turnedFrom = walker.Turn;
        }

        /// <summary>Moves the lifts, and whoever stands in one.</summary>
        public void Advance(float seconds, Walker walker)
        {
            Closest = Near(walker.Feet);
            foreach (CrewWay way in new[] { _site.ToCapsule, _site.ToShip })
            {
                Lift lift = way.Tower.Lift;
                double open = lift.Open, height = lift.Height;
                if (way.Tower.InTheDoors(walker.Feet)) lift.Reopen();
                bool rides = way.Tower.InCab(walker.Feet);
                double rise = lift.Advance(seconds);
                if (rides) walker.Carry(Vec3d.UnitY * rise);
                if (lift.Open != open || lift.Height != height) way.Move();
                // 1 beside the lift, and less for someone who hears it from farther away.
                double far = way.From(walker.Feet);
                if (way == Closest) _sounds.Follow(lift, open, (float)((rides ? 1 : 0.5) / (1 + far * far / 60)));
            }
            bool capsule = _move == Move.IntoCapsule || Sees(_site.ToCapsule), ship = Sees(_site.ToShip);
            _site.Capsule.Inside(capsule);
            _site.Ship.Inside(ship);
            _site.ShowScreens(capsule, ship, Busy && !OnLadder && _time > Sits);
            double below = Closest == _site.ToShip ? _site.ToShip.Tower.Floor - walker.Feet.Y : OpensBelow;
            if (!InShip) _site.Ship.Open((float)((OpensBelow - below) / (OpensBelow - OpenBelow)));

            bool Sees(CrewWay way) => walker.Feet.Y > way.Tower.Floor - SeesCabin && way.From(walker.Feet) < OnTower;
        }

        /// <param name="looked">How far they looked right and up since the last frame, in radians.</param>
        public void Climb(float seconds, Vector2 looked, Walker walker)
        {
            _time += seconds;
            if (OnLadder)
            {
                ClimbLadder(walker);
                return;
            }
            if (_time > Sits) _crew.Look(looked);
            float open = 1 - Mathf.SmoothStep(0, 1, (_time - Sits) / Shuts);
            if (InShip) _site.Ship.Open(open);
            else _site.Capsule.Open(open);
            if (!_shut && _time > Sits + Shuts)
            {
                _shut = true;
                _sounds.Hatch();
            }
        }

        private void ClimbLadder(Walker walker)
        {
            bool up = _move == Move.UpLadder;
            Vector3 on = up ? CrewDeckModel.LadderLow : CrewDeckModel.LadderHigh, off = up ? CrewDeckModel.LadderHigh : CrewDeckModel.LadderLow, to = up ? CrewDeckModel.LadderTop : CrewDeckModel.LadderFoot;
            float climbs = (off - on).magnitude / ClimbSpeed, climbed = Mathf.Clamp01((_time - GetsOn) / climbs);
            Vector3 at = _time < GetsOn ? Vector3.Lerp(_from, on, Mathf.SmoothStep(0, 1, _time / GetsOn))
                : climbed < 1 ? Vector3.Lerp(on, off, climbed) : Vector3.Lerp(off, to, Mathf.SmoothStep(0, 1, (_time - GetsOn - climbs) / GetsOn));
            // Each step is a pull and a rest.
            if (climbed > 0 && climbed < 1) at.y -= Bobs * Mathf.Sin(2 * Mathf.PI * at.y / LadderClimber.Rung);
            _climbs = at;
            _on = Mathf.SmoothStep(0, 1, Mathf.Min(_time, 2 * GetsOn + climbs - _time) / GetsOn);
            walker.Carry(Of(_site.InShip.MultiplyPoint3x4(at)) - walker.Feet);
            // They face it both ways.
            Vector3 ahead = _site.InShip.MultiplyVector(Vector3.back);
            double turn = Math.IEEERemainder(Math.Atan2(ahead.x, ahead.z) - _turnedFrom, 2 * Math.PI);
            walker.Turn = _turnedFrom + turn * Mathf.SmoothStep(0, 1, _time / GetsOn);
            if (_time >= 2 * GetsOn + climbs) _move = Move.None;
        }

        /// <summary>Which way is up in the cabin that someone is in, on the site, or null for anyone who isn't in one.</summary>
        public Vector3? RoomUp(Walker walker)
        {
            if (_move == Move.IntoCapsule) return _site.InCapsule.MultiplyVector(Vector3.up);
            Vector3 at = _site.InShip.inverse.MultiplyPoint3x4(Of(walker.Feet));
            return InShip || at.y > -0.3f && at.y < 6 && new Vector2(at.x, at.z).magnitude < ShipWide ? _site.InShip.MultiplyVector(Vector3.up) : (Vector3?)null;
        }

        /// <summary>Puts the body's hands and feet on the ladder, once it's where it belongs in the scene.</summary>
        public void OnRungs() => _climber.Climb(_climbs, _on);

        /// <summary>The camera, on its way from someone standing at the hatch or behind the seat to where they'll sit.</summary>
        public (Vec3d camera, Quaternion look) Eyes((Vec3d camera, Quaternion look) standing)
        {
            // It only says where the eyes are once the body has sat down.
            _crew.Sit(InShip ? _site.Ship : (ICabin)_site.Capsule);
            float part = Mathf.Clamp01(_time / Sits);
            _body.Model.Root.gameObject.SetActive(part > 0.93f);

            Matrix4x4 cabin = InShip ? _site.InShip : _site.InCapsule;
            var (seat, looks) = _crew.Eyes();
            Vector3 from = cabin.inverse.MultiplyPoint3x4(Of(standing.camera));
            Quaternion ahead = Quaternion.Inverse(cabin.rotation) * standing.look;
            var (at, look) = InShip ? OverTheBack(part, from, ahead, seat, looks) : ThroughTheHatch(part, from, ahead, seat, looks);
            return (Of(cabin.MultiplyPoint3x4(at)), cabin.rotation * look);
        }

        private static (Vector3, Quaternion) ThroughTheHatch(float part, Vector3 from, Quaternion ahead, Vector3 seat, Quaternion looks)
        {
            Vector3 at = part < AtHatch ? Vector3.Lerp(from, Outside, Ease(part / AtHatch))
                : part < Through ? Vector3.Lerp(Outside, Within, Ease((part - AtHatch) / (Through - AtHatch)))
                : Vector3.Lerp(Within, seat, Ease((part - Through) / (1 - Through)));

            // First they face the hatch. Inside, they turn around and lie back.
            Quaternion facing = Quaternion.Slerp(ahead, Quaternion.Euler(8, 0, 0), Ease(part / AtHatch));
            float turned = Ease((part - 0.5f) / 0.45f);
            Quaternion around = Quaternion.Euler(Mathf.Lerp(8, 0, turned), 180 * turned, 0);
            return (at, part < 0.5f ? facing : Quaternion.Slerp(around, looks, Ease((part - 0.72f) / 0.28f)));
        }

        /// <summary>They get in from behind, over the arm rest.</summary>
        private static (Vector3, Quaternion) OverTheBack(float part, Vector3 from, Quaternion ahead, Vector3 seat, Quaternion looks)
        {
            Vector3 over = seat + OverTheSeat;
            Vector3 at = Vector3.Lerp(Vector3.Lerp(from, over, Ease(part / 0.55f)), seat, Ease((part - 0.4f) / 0.6f));
            return (at, Quaternion.Slerp(ahead, looks, Ease(part / 0.85f)));
        }

        private static float Ease(float t) => Mathf.SmoothStep(0, 1, t);
        private static Vector3 Of(Vec3d v) => new Vector3((float)v.X, (float)v.Y, (float)v.Z);
        private static Vec3d Of(Vector3 v) => new Vec3d(v.x, v.y, v.z);
    }
}
