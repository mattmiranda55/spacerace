using System;
using System.Linq;
using SpaceRace.Flight;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;

namespace SpaceRace.Drawing
{
    /// <summary>Moves an astronaut's body on foot, mixed the way a <see cref="Stride"/> says, and knows where the eyes are.</summary>
    public sealed class AstronautMover : IDisposable
    {
        /// <summary>What art/astronaut/moves.py calls them, in the order of <see cref="FootMove"/>.</summary>
        private static readonly string[] Names = { "Idle", "Walk", "Walk back", "Walk left", "Walk right", "Run", "Run left", "Run right", "Jump", "Fall", "Land" };
        /// <summary>The parts of the skeleton that would be in front of the eyes.</summary>
        private static readonly string[] AroundTheEyes = { "Neck", "Head", "Visor" };

        /// <summary>The base of the neck on someone who stands still, in meters from the feet.</summary>
        public static readonly Vector3 NeckAtRest = new Vector3(0, 1.503f, -0.017f);
        /// <summary>How far the eyes are ahead of and above the base of the neck.</summary>
        private const float EyesAhead = 0.112f, EyesAbove = 0.197f;
        /// <summary>How much of a look up or down comes from the neck. The rest is the eyes turning.</summary>
        private const float FromTheNeck = 0.8f;
        /// <summary>How much of the body's swaying reaches the eyes, sideways, up and forward. People steady their heads.</summary>
        private static readonly Vector3 Sways = new Vector3(0.5f, 0.75f, 1);
        /// <summary>How a look to the side is shared out over the back. The head does the rest.</summary>
        private const float SpineTurns = 0.22f, ChestTurns = 0.3f;

        /// <summary>
        /// A runner's hands stay just under what the eyes see. Through the astronaut's own eyes each arm swings this much higher as it comes
        /// forward, in degrees at the shoulder and the elbow, so the hands come into view.
        /// </summary>
        private const float ShoulderLifts = 42, ElbowLifts = 5;
        /// <summary>How far ahead of the shoulder a hand is when it's all the way up, in meters.</summary>
        private const float AllTheWayUp = 0.26f;
        /// <summary>Someone who looks this far down sees their hands anyway, in radians.</summary>
        private const float SeesHands = 0.9f;

        public readonly AstronautModel Model;
        private readonly PlayableGraph _graph;
        private readonly AnimationMixerPlayable _mixer;
        private readonly AnimationClipPlayable[] _moves;
        /// <summary>In the capsule's seat. Only the launch suit has it, and it comes after the moves.</summary>
        private const string Seat = "Seat";
        private readonly bool _canSit;
        /// <summary>At rest without weight. It comes after the seat.</summary>
        private const string Drift = "Float";
        private readonly AnimationClipPlayable _drift;
        /// <summary>With the hands on a jet pack's sticks: at rest, and pushing ahead, back, to both sides, up and down. Only the spacewalk suit has them, and they come last.</summary>
        private static readonly string[] FlyNames = { "Fly", "Fly forward", "Fly back", "Fly left", "Fly right", "Fly up", "Fly down" };
        private readonly AnimationClipPlayable[] _fly;
        /// <summary>From the model's own place to the chest's bone, at rest.</summary>
        private readonly Matrix4x4 _toChest;
        private readonly Transform _spine, _chest, _neck, _head;
        private readonly (Transform shoulder, Transform elbow, Transform hand)[] _arms;
        private readonly LODGroup _levels;
        private readonly Renderer[] _glass;
        /// <summary>The body without a head, for the astronaut's own eyes, and the whole one that throws the shadow.</summary>
        private readonly SkinnedMeshRenderer _own, _shadow;
        private readonly SkinnedMeshRenderer[] _farther;
        private readonly Transform[] _bones, _bonesInside;
        /// <summary>The spacewalk suit's helmet is part of the suit, so the astronaut's own eyes get a body without it. It's all within this far of the visor's hinge, in meters.</summary>
        private readonly Mesh _whole, _noHelmet;
        private const float HelmetReach = 0.235f;
        private bool? _inside;

        public AstronautMover(AstronautModel model, Suit suit)
        {
            Model = model;
            _graph = PlayableGraph.Create("On foot");
            _graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            _mixer = AnimationMixerPlayable.Create(_graph, Names.Length + 2 + FlyNames.Length);
            _moves = Array.ConvertAll(Names, name => AnimationClipPlayable.Create(_graph, suit.Moves.Single(clip => clip.name == name)));
            for (int i = 0; i < _moves.Length; i++)
            {
                _moves[i].SetApplyFootIK(false);
                _graph.Connect(_moves[i], 0, _mixer, i);
            }
            AnimationClip seat = Array.Find(suit.Moves, clip => clip.name == Seat);
            _canSit = seat != null;
            if (_canSit) _graph.Connect(AnimationClipPlayable.Create(_graph, seat), 0, _mixer, Names.Length);
            _drift = AnimationClipPlayable.Create(_graph, suit.Moves.Single(clip => clip.name == Drift));
            _graph.Connect(_drift, 0, _mixer, Names.Length + 1);
            bool flies = suit.Moves.Any(clip => clip.name == FlyNames[0]);
            _fly = !flies ? Array.Empty<AnimationClipPlayable>() : Array.ConvertAll(FlyNames, name => AnimationClipPlayable.Create(_graph, suit.Moves.Single(clip => clip.name == name)));
            for (int i = 0; i < _fly.Length; i++) _graph.Connect(_fly[i], 0, _mixer, Names.Length + 2 + i);
            AnimationPlayableOutput.Create(_graph, "Body", model.Animator).SetSourcePlayable(_mixer);

            Transform[] all = model.Root.GetComponentsInChildren<Transform>();
            Transform Bone(string name) => all.Single(bone => bone.name == name);
            (_spine, _chest, _neck, _head) = (Bone("Spine"), Bone("Chest"), Bone("Neck"), Bone("Head"));

            _arms = Array.ConvertAll(new[] { "Left", "Right" }, side => (Bone(side + "UpperArm"), Bone(side + "LowerArm"), Bone(side + "Hand")));

            _levels = model.Root.GetComponent<LODGroup>();
            SkinnedMeshRenderer[] skins = model.Root.GetComponentsInChildren<SkinnedMeshRenderer>();
            _own = skins.Single(skin => skin.name.EndsWith("suit_LOD0", StringComparison.Ordinal));
            _glass = skins.Where(skin => skin != _own && skin.name.EndsWith("_LOD0", StringComparison.Ordinal)).ToArray<Renderer>();
            _farther = skins.Where(skin => !skin.name.EndsWith("_LOD0", StringComparison.Ordinal)).ToArray();
            _own.updateWhenOffscreen = true;
            _shadow = UnityEngine.Object.Instantiate(_own, _own.transform.parent);
            _shadow.name = "Shadow";
            _shadow.shadowCastingMode = ShadowCastingMode.ShadowsOnly;

            // Everything that hangs on these bones shrinks to a point at the base of the neck.
            var nothing = new GameObject("Nothing").transform;
            nothing.SetParent(_chest, false);
            nothing.position = _neck.position;
            nothing.localScale = Vector3.one * 0.001f;
            _bones = _own.bones;
            _bonesInside = Array.ConvertAll(_bones, bone => AroundTheEyes.Contains(bone.name) ? nothing : bone);
            _whole = _noHelmet = _own.sharedMesh;
            _toChest = _whole.bindposes[Array.IndexOf(_bones, _chest)] * (model.Root.worldToLocalMatrix * _own.transform.localToWorldMatrix).inverse;
            int hinge = Array.FindIndex(_bones, bone => bone.name == "Visor");
            if (_bones[hinge].parent.name != "Head") _noHelmet = Bare(_whole, _bones[hinge].localToWorldMatrix * _whole.bindposes[hinge], _bones[hinge].position);
        }

        /// <summary>The mesh without everything that's close to a place.</summary>
        private static Mesh Bare(Mesh whole, Matrix4x4 toWorld, Vector3 place)
        {
            bool[] near = Array.ConvertAll(whole.vertices, point => (toWorld.MultiplyPoint3x4(point) - place).magnitude < HelmetReach);
            Mesh bare = UnityEngine.Object.Instantiate(whole);
            for (int part = 0; part < whole.subMeshCount; part++)
            {
                int[] corners = whole.GetTriangles(part);
                bare.SetTriangles(corners.Where((corner, i) => !(near[corners[i - i % 3]] && near[corners[i - i % 3 + 1]] && near[corners[i - i % 3 + 2]])).ToArray(), part, false);
            }
            return bare;
        }

        /// <summary>Takes the head out of the way for a camera that's inside it. The shadow keeps it.</summary>
        public void SeenFromInside(bool inside)
        {
            if (_inside == inside) return;
            _inside = inside;
            _levels.enabled = !inside;
            foreach (Renderer glass in _glass) glass.enabled = !inside;
            foreach (SkinnedMeshRenderer farther in _farther) farther.enabled = !inside;
            _shadow.enabled = inside;
            _own.sharedMesh = inside ? _noHelmet : _whole;
            _own.bones = inside ? _bonesInside : _bones;
            _own.shadowCastingMode = inside ? ShadowCastingMode.Off : ShadowCastingMode.On;
        }

        /// <summary>At ease, for someone else to pose from there.</summary>
        internal void StandStill()
        {
            _moves[(int)FootMove.Idle].SetTime(0);
            Only((int)FootMove.Idle);
        }

        /// <summary>Sits in the capsule's seat, with the seat's place at the model's own.</summary>
        internal void Sit()
        {
            if (!_canSit) throw new InvalidOperationException("Nobody sits in the capsule in this suit.");
            Only(_moves.Length);
            SeatedNeck = Model.Root.InverseTransformPoint(_neck.position);
        }

        /// <summary>Hangs in the air, and never quite still.</summary>
        /// <param name="seconds">How long they've been at it.</param>
        /// <returns>The base of the neck, seen from the model's own place.</returns>
        public Vector3 Float(double seconds)
        {
            _drift.SetTime(seconds);
            Only(_moves.Length + 1);
            return Model.Root.InverseTransformPoint(_neck.position);
        }

        /// <summary>Hangs in a jet pack with the hands on its sticks.</summary>
        /// <param name="push">Where the sticks push: right, up and ahead, up to one long.</param>
        /// <returns>The base of the neck, seen from the model's own place.</returns>
        public Vector3 Fly(double seconds, Vector3 push)
        {
            if (_fly.Length == 0) throw new InvalidOperationException("Nobody flies a jet pack in this suit.");
            for (int i = 0; i < _mixer.GetInputCount(); i++) _mixer.SetInputWeight(i, 0);
            var weights = new[] { 0, push.z, -push.z, -push.x, push.x, push.y, -push.y };
            float most = Mathf.Max(Mathf.Abs(push.x) + Mathf.Abs(push.y) + Mathf.Abs(push.z), 1), rest = 1;
            for (int i = _fly.Length - 1; i >= 0; i--)
            {
                float weight = i == 0 ? rest : Mathf.Max(weights[i], 0) / most;
                rest -= weight;
                _fly[i].SetTime(seconds);
                _mixer.SetInputWeight(_moves.Length + 2 + i, weight);
            }
            _graph.Evaluate();
            Model.Refresh();
            return Model.Root.InverseTransformPoint(_neck.position);
        }

        /// <summary>Hangs something on the back that was made for someone at rest, with its place at their feet and the front at -Z.</summary>
        public void PutOn(Transform thing)
        {
            Matrix4x4 at = _toChest * Matrix4x4.Rotate(Quaternion.Euler(0, 180, 0));
            thing.SetParent(_chest, false);
            thing.SetLocalPositionAndRotation(at.GetPosition(), at.rotation);
            thing.localScale = at.lossyScale;
            Model.Wears();
        }

        /// <summary>Stands still, and turns to look around without moving the feet.</summary>
        /// <param name="seconds">How long they've been standing there.</param>
        /// <param name="aside">How far to the right of the toes they look, in radians.</param>
        /// <param name="up">How far up they look, in radians.</param>
        public void Stand(double seconds, float aside, float up)
        {
            _moves[(int)FootMove.Idle].SetTime(seconds);
            Only((int)FootMove.Idle);
            LookAround(aside, up);
        }

        /// <summary>Turns the back and the head to where they look.</summary>
        private void LookAround(float aside, float up)
        {
            Transform root = Model.Root;
            float degrees = aside * Mathf.Rad2Deg;
            Turn(_spine, degrees * SpineTurns, root.up);
            Turn(_chest, degrees * ChestTurns, root.up);
            Turn(_head, degrees * (1 - SpineTurns - ChestTurns), root.up);
            Turn(_head, -up * Mathf.Rad2Deg * FromTheNeck, Quaternion.AngleAxis(degrees, root.up) * root.right);
        }

        private void Only(int input)
        {
            for (int i = 0; i < _mixer.GetInputCount(); i++) _mixer.SetInputWeight(i, i == input ? 1 : 0);
            _graph.Evaluate();
            Model.Refresh();
        }

        /// <summary>The base of the neck in the seat.</summary>
        public Vector3 SeatedNeck { get; private set; }

        /// <param name="aside">How far to the right of the hips the astronaut looks, in radians.</param>
        /// <param name="up">How far up they look, in radians.</param>
        public void Show(Stride stride, float aside, float up)
        {
            for (int i = 0; i < _moves.Length; i++)
            {
                _moves[i].SetTime(stride.TimeIn((FootMove)i));
                _mixer.SetInputWeight(i, (float)stride.Weight((FootMove)i));
            }
            for (int i = _moves.Length; i < _mixer.GetInputCount(); i++) _mixer.SetInputWeight(i, 0);
            _graph.Evaluate();
            Model.Refresh();

            Transform root = Model.Root;
            Vector3 swayed = root.InverseTransformPoint(_neck.position) - NeckAtRest;
            Neck = NeckAtRest + Vector3.Scale(swayed, Sways);
            LookAround(aside, up);
            if (_inside == true) LiftHands(stride, up);
        }

        private void LiftHands(Stride stride, float up)
        {
            float running = (float)(stride.Weight(FootMove.Run) + stride.Weight(FootMove.RunLeft) + stride.Weight(FootMove.RunRight)) * Mathf.Clamp01(1 + up / SeesHands);
            if (running <= 0) return;
            foreach (var (shoulder, elbow, hand) in _arms)
            {
                float lift = running * Mathf.SmoothStep(0, 1, Vector3.Dot(hand.position - shoulder.position, Model.Root.forward) / AllTheWayUp);
                Turn(shoulder, -ShoulderLifts * lift, Model.Root.right);
                Turn(elbow, -ElbowLifts * lift, Model.Root.right);
            }
        }

        private static void Turn(Transform bone, float degrees, Vector3 axis) => bone.rotation = Quaternion.AngleAxis(degrees, axis) * bone.rotation;

        /// <summary>Where the neck starts for the eyes, seen from the feet. It sways less than the body.</summary>
        public Vector3 Neck { get; private set; } = NeckAtRest;

        /// <summary>Where the eyes are from there: X right, Y up and Z ahead.</summary>
        /// <param name="up">How far up they look, in radians.</param>
        public static Vector3 EyesFromNeck(float up)
        {
            float down = -up * FromTheNeck, cos = Mathf.Cos(down), sin = Mathf.Sin(down);
            return new Vector3(0, EyesAbove * cos - EyesAhead * sin, EyesAhead * cos + EyesAbove * sin);
        }

        public void Dispose() => _graph.Destroy();
    }
}
