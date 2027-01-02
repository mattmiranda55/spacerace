using SpaceRace.Drawing;
using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Flying
{
    /// <summary>
    /// The body of someone afloat, hanging from their own eyes. It comes along late when they turn, trails behind when they move, and swings out of the way of floors and walls.
    /// Their hands take hold of what they pull themselves along by.
    /// </summary>
    public sealed class FloatingBody
    {
        /// <summary>How quickly the body comes round after the eyes, and how far behind it can be, in degrees.</summary>
        private const float ComesRound = 3.6f, Behind = 48;
        /// <summary>How far it leans ahead at rest, how much more at full speed, and at most, in degrees. It gets there this quickly.</summary>
        private const float Leans = 14, Trails = 48, LeansMost = 95, LeansIn = 1.8f;
        /// <summary>The legs need this much room below the eyes, and are this thick.</summary>
        private const float Legs = 1.35f, Thick = 0.15f;
        /// <summary>Outside the jets push at the back, so the legs trail behind the push this far, in degrees.</summary>
        private const float LeansOutside = 9, Lags = 20;
        /// <summary>A hand gets this far, in meters, and is back at the body this close.</summary>
        private const float Farthest = 0.62f, Closest = 0.16f;
        /// <summary>How quickly a hand gets hold of something and comes off it, how long it holds on after they've stopped, and how long it's free before it looks for the next thing.</summary>
        private const float Grabs = 6, HoldsFor = 1.4f, FreeFor = 0.25f;
        /// <summary>The palm stays this far off, for the glove.</summary>
        private const float Glove = 0.03f;
        /// <summary>The ways a hand feels for something, in degrees to its own side and up from where they look.</summary>
        private static readonly Vector2[] Feels =
        {
            new Vector2(8, -12), new Vector2(8, -42), new Vector2(38, -12), new Vector2(38, -45), new Vector2(75, -15), new Vector2(75, -45), new Vector2(20, 22), new Vector2(60, 25), new Vector2(15, -72), new Vector2(105, -30),
        };

        private sealed class Grip
        {
            public Limbs.Side Side = null!;
            public Vector3 At, Out;
            public bool On;
            public float How, Free;
        }

        private readonly AstronautMover _body;
        private readonly Afloat _afloat;
        private readonly Grip[] _grips;
        private float _turn, _lean = Leans, _still;
        private double _time;
        /// <summary>Where the hands push a jet pack's sticks, a moment behind the player's keys.</summary>
        private Vector3 _sticks;
        private const float SticksFollow = 9;

        public FloatingBody(AstronautMover body, ICabin cabin, Afloat afloat)
        {
            (_body, _afloat) = (body, afloat);
            var limbs = new Limbs(body);
            _grips = new[] { new Grip { Side = limbs.Left }, new Grip { Side = limbs.Right } };
            _turn = afloat.Turn * Mathf.Rad2Deg;
            body.Model.Root.SetParent(cabin.Cabin, false);
        }

        /// <summary>Half as wide as the plate they ride on, in meters.</summary>
        private const float PlateHalf = 0.31f;

        /// <summary>How many hands have hold of something.</summary>
        public int Holding { get { int count = 0; foreach (Grip grip in _grips) if (grip.On && grip.How > 0.9f) count++; return count; } }

        public void Show(float seconds)
        {
            _time += seconds;
            if (_afloat.Strapped)
            {
                // Their boots stay where they are on the plate.
                var (at, up_, toes) = _afloat.Ride!.Place(_afloat.Part);
                _body.Model.Root.SetLocalPositionAndRotation(at, Quaternion.LookRotation(toes, up_));
                _body.Stand(_time, _afloat.Turn, _afloat.Up);
                (_turn, _lean) = (_afloat.Turn * Mathf.Rad2Deg, 0);
                foreach (Grip grip in _grips) (grip.On, grip.How) = (false, 0);
                return;
            }
            float looks = _afloat.Turn * Mathf.Rad2Deg, up = _afloat.Up * Mathf.Rad2Deg;
            Vector3 speed = _afloat.Velocity;
            _turn = Mathf.LerpAngle(_turn, looks, 1 - Mathf.Exp(-ComesRound * seconds));
            float aside = Mathf.Clamp(Mathf.DeltaAngle(_turn, looks), -Behind, Behind);
            _turn = looks - aside;
            float ahead = Vector3.Dot(speed, _afloat.Stands * Quaternion.Euler(0, _turn, 0) * Vector3.forward) / (float)Floater.Speed;
            _lean = Mathf.Lerp(_lean, FindRoom(_afloat.Gliding || _afloat.Console != null || _afloat.Carries ? 0 : _afloat.Flies ? LeansOutside + Lags * _afloat.Wanted.z : Leans + Trails * Mathf.Clamp(ahead, -0.4f, 1)), 1 - Mathf.Exp(-LeansIn * seconds));

            Transform root = _body.Model.Root;
            Quaternion turned = _afloat.Stands * Quaternion.Euler(_lean, _turn, 0);
            root.localRotation = turned;
            _sticks = Vector3.Lerp(_sticks, _afloat.Wanted, 1 - Mathf.Exp(-SticksFollow * seconds));
            Vector3 neck = _afloat.Pack >= 0 ? _body.Fly(_time, _sticks) : _body.Float(_time);
            // The neck bends for what the body leans.
            Vector3 eyes = Quaternion.Euler(0, aside, 0) * AstronautMover.EyesFromNeck(Mathf.Clamp(up + _lean, -75, 75) * Mathf.Deg2Rad);
            root.localPosition = _afloat.At - turned * (neck + eyes);

            bool pulls = _afloat.Wanted.sqrMagnitude > 0.01f;
            _still = pulls || speed.magnitude > 0.12f ? 0 : _still + seconds;
            foreach (Grip grip in _grips) Reach(grip, root.parent, seconds, looks, up);
        }

        /// <summary>The closest lean to the one they'd like that keeps their legs out of things.</summary>
        private float FindRoom(float wanted)
        {
            float best = wanted, most = -1;
            for (int i = 0; i < 13; i++)
            {
                // First the one they'd like, and then farther and farther to both sides.
                float lean = wanted + (i + 1) / 2 * 12 * (i % 2 == 1 ? 1 : -1);
                if (lean < -30 || lean > LeansMost) continue;
                float free = _afloat.Rooms.Free(_afloat.At, _afloat.Stands * Quaternion.Euler(lean, _turn, 0) * Vector3.down, Thick, Legs) - 0.0015f * Mathf.Abs(lean - _lean);
                if (free <= most) continue;
                (best, most) = (lean, free);
                if (free > Legs - 0.05f) break;
            }
            return best;
        }

        private void Reach(Grip grip, Transform cabin, float seconds, float looks, float up)
        {
            Limbs.Side side = grip.Side;
            Vector3 from = cabin.InverseTransformPoint(side.ArmAt);
            float curls = 12, thumb = 6;
            if (_afloat.Console is Rooms.Console console)
            {
                // The left hand lies on a knob, and the right one is round a stick.
                bool left = side.Way < 0;
                (grip.On, grip.At, grip.Out, curls, thumb) = (!_afloat.Gliding, left ? console.Left : console.Right, left ? console.Up : console.Stands * Vector3.right, left ? 24 : 48, left ? 14 : 30);
                _still = 0;
            }
            else if (_afloat.Carries)
            {
                // By its two edges.
                var (at, up_, toes) = _afloat.Ride!.Place(_afloat.Part);
                Vector3 edge = Vector3.Cross(up_, toes);
                if (Vector3.Dot(edge, _afloat.Looks * Vector3.right) * side.Way < 0) edge = -edge;
                (grip.On, grip.At, grip.Out, curls, thumb) = (true, at + edge * PlateHalf, edge, 30, 20);
            }
            else if (grip.On)
            {
                Vector3 to = grip.At - from;
                bool behind = Vector3.Dot(to, _afloat.Stands * Quaternion.Euler(0, _turn, 0) * Vector3.forward) < -0.15f;
                // What they hold can move away too, like a tray that slides out.
                if (!_afloat.Holds || to.magnitude > Farthest + 0.06f || to.magnitude < Closest || behind || _still > HoldsFor) (grip.On, grip.Free) = (false, 0);
            }
            else if ((grip.Free += seconds) > FreeFor && grip.How < 0.3f && _afloat.Holds && _still < 0.1f)
            {
                float best = 0;
                foreach (Vector2 feels in Feels)
                {
                    Vector3 way = _afloat.Stands * Quaternion.Euler(-Mathf.Clamp(up, -60, 60) - feels.y, looks + side.Way * feels.x, 0) * Vector3.forward;
                    if (!_afloat.Rooms.Feel(from, way, Farthest, out Vector3 at, out Vector3 outward)) continue;
                    // Rather far ahead of them than close by, so there's a pull in it.
                    float good = Vector3.Distance(from, at) / Farthest + 0.6f * Vector3.Dot(way, _afloat.Looks * Vector3.forward) + 1;
                    if (good <= best || Vector3.Distance(from, at) < Closest * 1.5f) continue;
                    (best, grip.At, grip.Out, grip.On) = (good, at, outward, true);
                }
            }
            grip.How = Mathf.MoveTowards(grip.How, grip.On ? 1 : 0, Grabs * seconds * (grip.On ? 1 : 0.6f));
            if (grip.How <= 0) return;
            Vector3 palm = -grip.Out, reaches = (grip.At - from).normalized, along = Vector3.ProjectOnPlane(reaches + _afloat.Stands * Vector3.up * 0.35f, palm);
            if (along.sqrMagnitude < 0.01f) along = Vector3.ProjectOnPlane(_body.Model.Root.localRotation * Vector3.up, palm);
            along.Normalize();
            Limbs.Hold(side, cabin.TransformPoint(grip.At + grip.Out * Glove), cabin.TransformDirection(along), cabin.TransformDirection(palm),
                cabin.TransformDirection(_afloat.Stands * Quaternion.Euler(0, _turn, 0) * new Vector3(side.Way * 0.8f, -0.8f, -0.2f)), curls, thumb, Mathf.SmoothStep(0, 1, grip.How));
        }
    }
}
