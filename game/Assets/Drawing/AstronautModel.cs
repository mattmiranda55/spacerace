using System;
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
