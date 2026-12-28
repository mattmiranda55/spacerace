using System;
using System.Linq;
using SpaceRace.Flight;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceRace.Drawing
{
    /// <summary>
    /// A capsule's parachutes, drawn from the same numbers that slow it down. The cover flies off, the drogues shoot out, the mains fill in two
    /// steps, and once it's down they sink into the sea next to it.
    /// </summary>
    public sealed class Parachutes
    {
        /// <summary>Where the straps are on the capsule, in the cabin's own frame: the cover's upper corners, and one on the other side.</summary>
        private static readonly Vector3[] Corners = { new Vector3(-0.4f, 2.6f, -1.47f), new Vector3(0.4f, 2.6f, -1.47f), new Vector3(0, 3.22f, 1.28f) };
        private static readonly Vector3 CoverMiddle = new Vector3(0, 2.25f, -1.6f);
        /// <summary>Seconds until the straps are pulled out, and how long the cover and the loose drogues are drawn after they've gone.</summary>
        private const double Pulls = 0.4, CoverSeen = 5, LooseSeen = 9;
        /// <summary>How quickly they come round behind the wind.</summary>
        private const float Follows = 1.6f;
        /// <summary>Seconds from splashdown until they lie in the water, and until there's no air left in them.</summary>
        private const float Sink = 11, GoLimp = 12;
        private static readonly int Shape = Shader.PropertyToID("_Shape"), Cut = Shader.PropertyToID("_Cut"), Sea = Shader.PropertyToID("_Sea");

        private readonly Transform _root;
        private readonly CapsuleModel _capsule;
        private readonly ChuteSpec _spec;
        private readonly float _bottom;
        private readonly Set _drogues, _mains;
        private readonly Transform[] _bridle;
        private readonly Transform _cover;
        /// <summary>Which way they pull, in the world.</summary>
        private Vector3 _pull;
        private float _loose, _down;

        /// <param name="bottom">Height of the capsule's part on the rocket.</param>
        public Parachutes(Transform root, CapsuleModel capsule, ChuteSpec spec, double bottom, Paints paints)
        {
            _root = root; _capsule = capsule; _spec = spec; _bottom = (float)bottom;
            Mesh strap = CanopyMesh.Strap();
            _drogues = new Set("Drogue", spec.Drogues, CanopyMesh.Drogue(spec.Drogues.Diameter, spec.Drogues.Lines), CanopyMesh.DrogueGores, 0.009f, strap, root, paints);
            _mains = new Set("Main", spec.Mains, CanopyMesh.Main(spec.Mains.Diameter, spec.Mains.Lines), CanopyMesh.MainGores, 0.016f, strap, root, paints);
            _bridle = Corners.Select(_ => Piece("Bridle", strap, root, paints)).ToArray();
            _cover = capsule.LooseCover(root);
            Hide();
        }

        private static Transform Piece(string name, Mesh mesh, Transform root, Paints paints)
        {
            var thing = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            thing.transform.SetParent(root, false);
            thing.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = thing.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = new Material(paints.Cloth);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return thing.transform;
        }

        /// <summary>Several of one kind, each with its own strap.</summary>
        private sealed class Set
        {
            public readonly CanopySpec Spec;
            public readonly Transform[] Canopies, Risers;
            private readonly Material[] _paints;

            public Set(string name, CanopySpec spec, Mesh mesh, int gores, float line, Mesh strap, Transform root, Paints paints)
            {
                Spec = spec;
                Canopies = Enumerable.Range(0, spec.Count).Select(_ => Piece(name, mesh, root, paints)).ToArray();
                Risers = Enumerable.Range(0, spec.Count).Select(_ => Piece(name + " riser", strap, root, paints)).ToArray();
                _paints = Canopies.Select(canopy => canopy.GetComponent<MeshRenderer>().sharedMaterial).ToArray();
                for (int i = 0; i < spec.Count; i++) _paints[i].SetVector(Cut, new Vector4((float)spec.Diameter / 2, i * 0.37f + 0.1f, line, gores));
            }

            public void Hide()
            {
                foreach (Transform thing in Canopies.Concat(Risers)) thing.gameObject.SetActive(false);
            }

            /// <param name="knot">Where its straps start, in the rocket's own axes like everything here.</param>
            /// <param name="pull">Which way they pull.</param>
            /// <param name="aside">Any direction that stays put on the capsule.</param>
            /// <param name="width">How far open, as a share.</param>
            /// <param name="sunk">How far down into the sea they've come, and which way they drift.</param>
            public void Show(Vector3 knot, Vector3 pull, Vector3 aside, double since, double time, double width, float sunk, Vector3 drift, float limp, Vector4 sea, Func<Vector3, Vector3> afloat)
            {
                float reefed = (float)Spec.Reefed, wide = (float)width, open = Mathf.Clamp01((wide - reefed) / (1 - reefed)), scale = reefed > 0 ? Mathf.Clamp(wide / reefed, 0.12f, 1) : 1;
                float stretch = Mathf.SmoothStep(0.05f, 1, (float)(since / Spec.Stretch)), long1 = (float)(Spec.Riser + Spec.Lines);
                aside = Vector3.ProjectOnPlane(aside, pull).normalized;
                float swings = Mathf.Sqrt((float)Constants.StandardGravity / long1), t = (float)(time % 10_000);
                for (int i = 0; i < Canopies.Length; i++)
                {
                    float own = i * 2.4f + 0.7f, sway = Mathf.Deg2Rad * 2.1f * stretch * (1 - sunk);
                    Vector3 out1 = Quaternion.AngleAxis(360f * i / Canopies.Length + 4 * Mathf.Sin(t * swings * 0.61f + own), pull) * aside;
                    float lean = Mathf.Lerp(0.42f, 1, reefed > 0 ? open : 1) * (float)Spec.Lean * Mathf.Deg2Rad + sway * Mathf.Sin(t * swings * 1.3f + own * 1.7f);
                    out1 = Vector3.Slerp(out1, (drift + out1 * 0.45f).normalized, sunk);
                    lean = Mathf.Lerp(lean, 87 * Mathf.Deg2Rad, sunk);
                    Vector3 way = (pull * Mathf.Cos(lean) + out1 * Mathf.Sin(lean)).normalized, foot = knot + way * ((float)Spec.Riser * stretch);
                    Canopies[i].gameObject.SetActive(true);
                    Canopies[i].SetLocalPositionAndRotation(foot, Quaternion.FromToRotation(Vector3.up, way) * Quaternion.AngleAxis(own * 40, Vector3.up));
                    Between(Risers[i], knot, afloat(foot), 0.07f);
                    float breathes = 1 + 0.02f * Mathf.Sin(t * 1.9f + own * 3) * open;
                    _paints[i].SetVector(Shape, new Vector4(Mathf.Lerp(open, open * 0.8f, limp), scale * breathes, stretch, limp));
                    _paints[i].SetVector(Sea, sea);
                }
            }
        }

        private static void Between(Transform strap, Vector3 from, Vector3 to, float wide)
        {
            strap.gameObject.SetActive(true);
            Vector3 along = to - from;
            strap.SetLocalPositionAndRotation(from, Quaternion.FromToRotation(Vector3.up, along.normalized));
            strap.localScale = new Vector3(wide, along.magnitude, 0.022f);
        }

        public void Hide()
        {
            _drogues.Hide();
            _mains.Hide();
            foreach (Transform strap in _bridle) strap.gameObject.SetActive(false);
            _cover.gameObject.SetActive(false);
            _capsule.Cover(true);
            _pull = Vector3.zero;
            _loose = _down = 0;
        }

        public void Show(Flight.Flight flight, Placement now, double seconds)
        {
            if (!flight.UnderParachutes)
            {
                if (_pull != Vector3.zero) Hide();
                return;
            }
            FlightState s = flight.State;
            double drogues = now.Time - s.DroguesOutAt, mains = now.Time - s.MainsOutAt;
            Vector3 up = ToUnity.Vector(CelestialBody.Up(now.Base)), wind = -ToUnity.Vector(flight.SurfaceVelocity);
            bool flying = s.Phase == FlightPhase.Flying;
            Vector3 goal = flying && wind.magnitude > 2 ? wind.normalized : up;
            _pull = _pull == Vector3.zero ? goal : Vector3.Slerp(_pull, goal, 1 - Mathf.Exp(-Follows * (float)seconds)).normalized;
            if (!flying) _down += (float)seconds;
            _capsule.Cover(false);

            Quaternion back = Quaternion.Inverse(_root.rotation);
            Vector3 pull = back * _pull, opens = ToUnity.Vector(_spec.Opens);
            Vector3 tight = new Vector3(0, _bottom + (float)_spec.Knot, 0) + opens * (float)_spec.KnotOut, cover = InRocket(CoverMiddle);
            Vector3 knot = Vector3.Lerp(cover, tight, Mathf.SmoothStep(0, 1, (float)(drogues / Pulls)));
            float falls = Mathf.Clamp01(_down / 3), sunk = Mathf.Pow(Mathf.Clamp01(_down / Sink), 1.5f), limp = Mathf.SmoothStep(0, 1, (_down - 4) / (GoLimp - 4));
            knot = Vector3.Lerp(knot, new Vector3(0, _bottom + 0.9f, 0) + opens * 4.4f, falls * falls);
            // Points are measured from the camera, so the sea is this far under it.
            var sea = new Vector4(up.x, up.y, up.z, (flying ? 1e5f : (float)flight.Body.Altitude(now.Base)) - Vector3.Dot(up, _root.position));
            Vector3 Afloat(Vector3 place) => place + back * up * Mathf.Max(0.05f - Vector3.Dot(up, _root.TransformPoint(place)) - sea.w, 0);
            knot = Afloat(knot);
            Vector3 drift = back * Vector3.ProjectOnPlane(ToUnity.Vector(CelestialBody.East(now.Base)), up).normalized;

            for (int i = 0; i < _bridle.Length; i++)
            {
                // Lying down, the one from the other side would go right through the capsule.
                if (i == 2 && !flying) _bridle[i].gameObject.SetActive(false);
                else Between(_bridle[i], InRocket(Corners[i]), knot, 0.09f);
            }
            if (mains < 0) _drogues.Show(knot, pull, opens, drogues, now.Time, _spec.Drogues.Width(drogues), sunk, drift, limp, sea, Afloat);
            else if (mains < LooseSeen && flying)
            {
                // Without a capsule under them they stop almost at once, so it falls away from them.
                _loose += Mathf.Max(wind.magnitude - 6, 0) * (float)seconds;
                _drogues.Show(knot + pull * _loose, pull, opens, drogues, now.Time, 0.55 + 0.15 * Math.Sin(mains * 5), 0, drift, 0, sea, Afloat);
            }
            else _drogues.Hide();
            if (mains >= 0) _mains.Show(knot, pull, opens, mains, now.Time, _spec.Mains.Width(mains), sunk, drift, limp, sea, Afloat);
            else _mains.Hide();
            FlyOff((float)drogues, opens, pull);
        }

        private Vector3 InRocket(Vector3 inCabin) => _root.InverseTransformPoint(_capsule.Cabin.TransformPoint(inCabin));

        /// <summary>The cover is thrown to the side, and the wind takes it.</summary>
        private void FlyOff(float since, Vector3 opens, Vector3 pull)
        {
            bool seen = since < CoverSeen;
            _cover.gameObject.SetActive(seen);
            if (!seen) return;
            Vector3 middle = InRocket(CoverMiddle);
            Quaternion turned = Quaternion.AngleAxis(260 * since, new Vector3(0.6f, 0.2f, 0.75f)), still = Quaternion.Inverse(_root.rotation) * _capsule.Cabin.rotation;
            Vector3 flown = opens * (9 * since) + pull * (22 * since * since);
            _cover.SetLocalPositionAndRotation(middle + flown - turned * still * CoverMiddle, turned * still);
        }
    }
}
