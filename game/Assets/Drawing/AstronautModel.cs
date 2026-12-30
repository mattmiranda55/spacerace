using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace SpaceRace.Drawing
{
    /// <summary>An astronaut in one of the suits, who holds a pose. The feet are at 0 and it looks along +Z.</summary>
    public sealed class AstronautModel
    {
        /// <summary>How far the visor swings up, in degrees.</summary>
        private const float VisorOpen = 78;

        public readonly Transform Root;
        private readonly Suit _suit;
        internal readonly Animator Animator;
        private readonly Transform _visor;
        private readonly Quaternion _visorShut;
        /// <summary>The visor's hinge, seen from the bone it hangs on.</summary>
        private readonly Vector3 _hinge;
        private float _open;
        private static readonly int Indoors = Shader.PropertyToID("_Indoors"), RoomUp = Shader.PropertyToID("_RoomUp");
        /// <summary>About what the lamps in the cabins and the cargo bay give, which the rooms themselves have baked in.</summary>
        private static readonly Vector4 LampLight = new Vector4(0.46f, 0.42f, 0.36f, 1);
        private MaterialPropertyBlock? _light;
        private Renderer[] _skins = { };

        public AstronautModel(Suit suit)
        {
            _suit = suit;
            Root = UnityEngine.Object.Instantiate(suit.Model).transform;
            Animator = Root.GetComponent<Animator>();
            // Otherwise a pose set before the first time it's on screen does nothing.
            Animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            _visor = Array.Find(Root.GetComponentsInChildren<Transform>(), t => t.name == "Visor");
            if (_visor == null) throw new MissingReferenceException($"{suit.Model.name} has no visor.");
            _visorShut = _visor.localRotation;
            _hinge = Quaternion.Inverse(_visor.parent.rotation) * Root.right;
        }

        public void Pose(string name)
        {
            AnimationClip clip = Array.Find(_suit.Poses, pose => pose.name == name) ?? throw new ArgumentException($"{_suit.Model.name} has no pose called {name}.");
            AnimationPlayableUtilities.PlayClip(Animator, clip, out PlayableGraph graph);
            graph.Evaluate();
            graph.Destroy();
            Visor(_open);
        }

        /// <summary>Lights the suit by the lamps of a room, or by the sky again.</summary>
        /// <param name="up">Which way is up in the room, in the scene. Null outdoors.</param>
        /// <param name="much">How much of the lamps' light gets there, from 0 to 1.</param>
        public void InRoom(Vector3? up, float much = 1)
        {
            if (_light == null)
            {
                if (up == null) return;
                _light = new MaterialPropertyBlock();
                Wears();
            }
            InRoom(_skins, _light, up, much);
        }

        /// <summary>Lights anything that way that isn't part of the room itself.</summary>
        internal static void InRoom(Renderer[] things, MaterialPropertyBlock light, Vector3? up, float much)
        {
            light.SetVector(Indoors, up == null ? Vector4.zero : LampLight * much);
            light.SetVector(RoomUp, up ?? Vector3.up);
            foreach (Renderer thing in things) thing.SetPropertyBlock(light);
        }

        /// <summary>Lights what they have on them from now on too.</summary>
        internal void Wears()
        {
            if (_light != null) _skins = Root.GetComponentsInChildren<SkinnedMeshRenderer>(true).Concat<Renderer>(Root.GetComponentsInChildren<MeshRenderer>(true).Where(one => one.sharedMaterial.shader.name == "Space Race/Surface")).ToArray();
        }

        /// <summary>Puts the visor back where it was, after the body moved.</summary>
        internal void Refresh() => Visor(_open);

        /// <param name="open">From 0 for shut to 1 for all the way up.</param>
        public void Visor(float open)
        {
            _open = open;
            _visor.localRotation = Quaternion.AngleAxis(-VisorOpen * open, _hinge) * _visorShut;
        }
    }
}
