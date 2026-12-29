using System;
using System.Collections.Generic;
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
        /// <summary>Covers the way down to the cargo bay for anyone who sees the ship from below.</summary>
        private readonly GameObject _plug;
        /// <summary>The lid in the floor. It's inside this circle and between these heights in the cabin's model, and it's hinged at one side.</summary>
        private Transform? _lid;
        private const float LidRadius = 0.557f, LidLow = -0.06f, LidHigh = 0.075f, LidHinge = 0.56f, LidOpens = 95;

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
            _plug = Attached(" plug").gameObject;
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
            _plug.SetActive(!shows);
        }

        /// <summary>Cuts the lid out of the cabin's model, so it can open.</summary>
        public void CutLid()
        {
            if (_lid != null) return;
            Transform cabin = _inside[0].transform;
            MeshFilter filter = cabin.GetComponent<MeshFilter>();
            var renderer = cabin.GetComponent<MeshRenderer>();
            Mesh floor = UnityEngine.Object.Instantiate(filter.sharedMesh), lid = UnityEngine.Object.Instantiate(filter.sharedMesh);
            Vector3[] points = floor.vertices;
            var isLid = new bool[points.Length];
            for (int i = 0; i < points.Length; i++) isLid[i] = points[i].y > LidLow && points[i].y < LidHigh && new Vector2(points[i].x, points[i].z).magnitude < LidRadius;
            var stays = new List<int>();
            var opens = new List<int>();
            for (int part = 0; part < floor.subMeshCount; part++)
            {
                stays.Clear();
                opens.Clear();
                int[] corners = floor.GetTriangles(part);
                for (int i = 0; i < corners.Length; i += 3)
                {
                    List<int> to = isLid[corners[i]] && isLid[corners[i + 1]] && isLid[corners[i + 2]] ? opens : stays;
                    for (int k = 0; k < 3; k++) to.Add(corners[i + k]);
                }
                floor.SetTriangles(stays, part, false);
                lid.SetTriangles(opens, part, false);
            }
            lid.bounds = new Bounds(Vector3.zero, new Vector3(2 * LidRadius, LidHigh - LidLow, 2 * LidRadius));
            filter.sharedMesh = floor;
            _lid = new GameObject("Lid").transform;
            _lid.SetParent(cabin, false);
            var own = new GameObject("Lid");
            own.transform.SetParent(_lid, false);
            own.transform.localPosition = Vector3.left * LidHinge;
            own.AddComponent<MeshFilter>().sharedMesh = lid;
            own.AddComponent<MeshRenderer>().sharedMaterials = renderer.sharedMaterials;
            OpenLid(0);
        }

        /// <param name="open">From 0 for shut to 1.</param>
        public void OpenLid(float open) => _lid!.SetLocalPositionAndRotation(Vector3.right * LidHinge, Quaternion.Euler(0, 0, -LidOpens * Mathf.SmoothStep(0, 1, open)));

        /// <param name="open">From 0 for shut to 1, both doors.</param>
        public void Open(float open)
        {
            _door.localRotation = Quaternion.Euler(0, -DoorSlides * Mathf.SmoothStep(0, 1, open / DoorFirst), 0);
            _hatch.localRotation = Quaternion.Euler(0, -HatchOpens * Mathf.SmoothStep(0, 1, (open - DoorFirst) / (1 - DoorFirst)), 0);
        }
    }
}
