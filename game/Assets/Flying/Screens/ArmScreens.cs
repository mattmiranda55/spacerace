using System;
using System.Linq;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
using Pose = SpaceRace.Flight.Pose;

namespace SpaceRace.Flying
{
    /// <summary>The three working screens in front of a station's big window: its robot arm from the side, and what the arm's two cameras see. They only work while someone is in there.</summary>
    public sealed class ArmScreens : IDisposable
    {
        private static readonly int Lamps = Shader.PropertyToID("_Lamps");
        /// <summary>Seconds between two pictures of any of the three. They take turns, so each gets a new one three times as rarely.</summary>
        private const float Every = 1 / 30f;
        /// <summary>How wide the pictures of the cameras are, and how far up and down they see, in degrees.</summary>
        private const int Pixels = 640;
        private const float HandSees = 62, ElbowSees = 50, Nearest = 0.05f;

        private readonly Scenery _scenery;
        private readonly Renderer _panes;
        private readonly Material[] _before, _own;
        private readonly ArmSheet _arm;
        private readonly ArmCameraSheet _hand, _elbow;
        private readonly Sheet[] _all;
        private readonly Camera[] _cameras;
        private float _nextAt;
        private int _turn;
        private bool? _on;

        public ArmScreens(Renderer panes, Scenery scenery)
        {
            (_panes, _scenery) = (panes, scenery);
            _all = new Sheet[] { _arm = new ArmSheet(scenery.Paints), _hand = new ArmCameraSheet("arm-hand", "HAND", true, Pixels), _elbow = new ArmCameraSheet("arm-elbow", "ELBOW", false, Pixels) };
            string[] names = { "Screen arm", "Screen arm-hand", "Screen arm-elbow" };
            _before = panes.sharedMaterials;
            Material[] now = Array.ConvertAll(_before, paint =>
            {
                int which = Array.IndexOf(names, paint.name);
                if (which < 0) return paint;
                var own = new Material(paint);
                own.SetTexture(Lamps, _all[which].Picture);
                return own;
            });
            panes.sharedMaterials = now;
            _own = now.Except(_before).ToArray();
            _cameras = new[] { scenery.Another("Hand camera", _hand.Seen, HandSees), scenery.Another("Elbow camera", _elbow.Seen, ElbowSees) };
            RenderPipelineManager.beginCameraRendering += Before;
            RenderPipelineManager.endCameraRendering += After;
            On = false;
        }

        private void Before(ScriptableRenderContext _, Camera camera) => Swap(camera, true);
        private void After(ScriptableRenderContext _, Camera camera) => Swap(camera, false);

        /// <summary>The cameras are outside, and the player isn't.</summary>
        private void Swap(Camera camera, bool outside)
        {
            if (Array.IndexOf(_cameras, camera) >= 0) _scenery.Station?.FromOutside(outside);
        }

        /// <summary>Someone sees them.</summary>
        public bool On
        {
            set
            {
                if (_on == value) return;
                _on = value;
                (_nextAt, _turn) = (0, 0);
                foreach (Sheet sheet in _all) sheet.On = value;
                foreach (Camera camera in _cameras) camera.enabled = false;
            }
        }

        /// <param name="target">As in <see cref="ArmControls.Target"/>.</param>
        public void Show(Station station, RobotArm arm, (Vec3d at, double far)? target)
        {
            foreach (Camera camera in _cameras) camera.enabled = false;
            if (_on != true || Time.unscaledTime < _nextAt) return;
            _nextAt = Time.unscaledTime + Every;
            int turn = _turn++ % 3;
            if (turn == 0)
            {
                _arm.Show(station, arm, target);
                return;
            }
            Camera one = _cameras[turn - 1];
            Pose at = RobotArmModel.Camera(arm, 1, turn == 1);
            Transform root = _scenery.Station!.Root;
            Vector3 place = root.TransformPoint(ToUnity.Vector(at.At));
            one.transform.SetPositionAndRotation(place, root.rotation * ToUnity.Rotation(at.Turn));
            _scenery.Lend(one, Nearest);
            one.enabled = true;
            (turn == 1 ? _hand : _elbow).Show(target?.far);
        }

        public void Dispose()
        {
            RenderPipelineManager.beginCameraRendering -= Before;
            RenderPipelineManager.endCameraRendering -= After;
            foreach (Camera camera in _cameras) if (camera != null) Object.Destroy(camera.gameObject);
            if (_panes != null) _panes.sharedMaterials = _before;
            foreach (Material own in _own) Object.Destroy(own);
            foreach (Sheet sheet in _all) sheet.Dispose();
        }
    }
}
