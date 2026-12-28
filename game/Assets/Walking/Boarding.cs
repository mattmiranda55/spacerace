using System;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Walking
{
    /// <summary>Riding the crew tower's lift, and climbing through the capsule's hatch into a seat.</summary>
    public sealed class Boarding
    {
        /// <summary>Seconds to climb into the seat, for the hatch to shut after that, and until the flight starts.</summary>
        private const float Climbs = 4.2f, Shuts = 1.8f, Settles = 0.7f;
        /// <summary>When they're through the hatch and when they start to turn around, as parts of the climb.</summary>
        private const float AtHatch = 0.3f, Through = 0.62f;
        /// <summary>The cabin only has to be drawn for someone this high up.</summary>
        private const double SeesCabin = CrewTower.Floor - 4;
        /// <summary>On the way in, in the cabin.</summary>
        private static readonly Vector3 Outside = new Vector3(0, 1.2f, -2.5f), Within = new Vector3(0, 1.5f, -1.05f);

        private readonly Site _site;
        private readonly AstronautMover _body;
        private readonly SeatedCrew _crew;
        private readonly TowerSounds _sounds;
        private readonly CrewTower _tower;
        private float _time = -1;
        private bool _shut;

        public Boarding(Site site, AstronautMover body, TowerSounds sounds)
        {
            (_site, _body, _sounds, _tower) = (site, body, sounds, site.Tower);
            _crew = new SeatedCrew(body);
        }

        public Lift Lift => _tower.Lift;
        /// <summary>From the first step through the hatch.</summary>
        public bool Busy => _time >= 0;
        /// <summary>In the seat with the hatch shut.</summary>
        public bool Ready => _time >= Climbs + Shuts + Settles;

        /// <summary>Whether there's something here to use: the lift or the hatch.</summary>
        public bool InReach(Walker walker) => !Busy && (_tower.AtHatch(walker.Feet) || Going(walker.Feet) != null);

        /// <summary>Where the lift would go for someone who stands here, if anywhere.</summary>
        private bool? Going(Vec3d feet)
        {
            if (Lift.Moving) return null;
            if (_tower.InCab(feet)) return Lift.Open == 1 ? !Lift.Up : (bool?)null;
            return CrewTower.AtDoors(feet) is bool top && top != Lift.Up ? top : (bool?)null;
        }

        public void Use(Walker walker)
        {
            if (_tower.AtHatch(walker.Feet)) _time = 0;
            else if (Going(walker.Feet) is bool up) Lift.Send(up);
        }

        /// <summary>Moves the lift, and whoever stands in it.</summary>
        public void Advance(float seconds, Walker walker)
        {
            double open = Lift.Open, height = Lift.Height;
            if (_tower.InTheDoors(walker.Feet)) Lift.Reopen();
            bool rides = _tower.InCab(walker.Feet);
            double rise = Lift.Advance(seconds);
            if (rides) walker.Carry(Vec3d.UnitY * rise);
            if (Lift.Open != open || Lift.Height != height) _site.MoveTower();
            _site.Capsule.Inside(Busy || walker.Feet.Y > SeesCabin);
            _sounds.Follow(Lift, open, (float)(Near(walker) * (rides ? 1 : 0.5)));
        }

        /// <summary>1 beside the lift, and less for someone who hears it from farther away.</summary>
        private double Near(Walker walker)
        {
            Vec3d apart = walker.Feet - CrewTower.OnSite(CrewTower.LiftAt, Lift.Height, 0);
            return 1 / (1 + apart.LengthSquared / 60);
        }

        /// <param name="looked">How far they looked right and up since the last frame, in radians.</param>
        public void Climb(float seconds, Vector2 looked)
        {
            _time += seconds;
            if (_time > Climbs) _crew.Look(looked);
            _site.Capsule.Open(1 - Mathf.SmoothStep(0, 1, (_time - Climbs) / Shuts));
            if (!_shut && _time > Climbs + Shuts)
            {
                _shut = true;
                _sounds.Hatch();
            }
        }

        /// <summary>The camera, on its way from someone standing at the hatch to the seat.</summary>
        public (Vec3d camera, Quaternion look) Eyes((Vec3d camera, Quaternion look) standing)
        {
            // It only says where the eyes are once the body has sat down.
            _crew.Sit(_site.Capsule);
            float part = Mathf.Clamp01(_time / Climbs);
            _body.Model.Root.gameObject.SetActive(part > 0.93f);

            Matrix4x4 cabin = _site.Cabin;
            var (seat, looks) = _crew.Eyes();
            Vector3 from = cabin.inverse.MultiplyPoint3x4(new Vector3((float)standing.camera.X, (float)standing.camera.Y, (float)standing.camera.Z));
            Vector3 at = part < AtHatch ? Vector3.Lerp(from, Outside, Ease(part / AtHatch))
                : part < Through ? Vector3.Lerp(Outside, Within, Ease((part - AtHatch) / (Through - AtHatch)))
                : Vector3.Lerp(Within, seat, Ease((part - Through) / (1 - Through)));

            // First they face the hatch. Inside, they turn around and lie back.
            Quaternion ahead = Quaternion.Slerp(Quaternion.Inverse(cabin.rotation) * standing.look, Quaternion.Euler(8, 0, 0), Ease(part / AtHatch));
            float turned = Ease((part - 0.5f) / 0.45f);
            Quaternion around = Quaternion.Euler(Mathf.Lerp(8, 0, turned), 180 * turned, 0);
            Quaternion look = part < 0.5f ? ahead : Quaternion.Slerp(around, looks, Ease((part - 0.72f) / 0.28f));
            Vector3 camera = cabin.MultiplyPoint3x4(at);
            return (new Vec3d(camera.x, camera.y, camera.z), cabin.rotation * look);

            static float Ease(float t) => Mathf.SmoothStep(0, 1, t);
        }
    }
}
