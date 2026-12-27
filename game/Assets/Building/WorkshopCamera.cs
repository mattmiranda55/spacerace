using SpaceRace.Flight;
using SpaceRace.Drawing;
using UnityEngine;

namespace SpaceRace.Building
{
    /// <summary>Goes round the rocket and up and down the hall, and never through a wall.</summary>
    public sealed class WorkshopCamera
    {
        private const float Nearest = 2.5f, Farthest = 100, Soft = 0.09f, FromDoor = 1.6f;

        /// <summary>The lens in degrees: up close, and from the far wall, so a tall rocket still fits.</summary>
        private const float Lens = 46, WideLens = 60, WidensFrom = 37;

        /// <summary>How far across the screen the rocket stands: near the middle of what the parts and stages leave free.</summary>
        private const float Across = 0.52f;

        private readonly Camera _camera;
        private readonly Transform _lens;
        private float _yaw = 200, _pitch = 8, _distance = 15, _height = 15;
        private float _yawNow = 180, _pitchNow = 2, _distanceNow = 37, _heightNow = 4;
        private float _entered;

        public float Yaw => _yaw;

        public WorkshopCamera(Camera lens)
        {
            _camera = lens;
            _lens = lens.transform;
            Move(0);
        }

        public Vector3 Middle => new Vector3(0, _heightNow, 0);

        public void Turn(Vector2 by)
        {
            _yaw += by.x;
            _pitch = Mathf.Clamp(_pitch - by.y, -75, 85);
        }

        public void Climb(float by) => _height = Mathf.Clamp(_height + by * _distance, 0.5f, WorkshopRoom.Height - 8);
        public void Near(float by) => _distance = Mathf.Clamp(_distance * Mathf.Exp(by), Nearest, Farthest);

        /// <summary>Goes along with a rocket that was lifted, so it doesn't seem to move.</summary>
        public void Shift(double up) { _height += (float)up; _heightNow += (float)up; }

        /// <summary>Backs off until a rocket fits.</summary>
        public void LookAt(double bottom, double top)
        {
            _distance = Mathf.Clamp((float)(top - bottom) * 1.4f, 8, Farthest);
            // A little low, so the buttons at the bottom don't cover the engines.
            _height = (float)(bottom + top) / 2 - _distance * 0.05f;
            _pitch = 4;
        }

        public void Move(float seconds)
        {
            _entered += seconds;
            float soft = Mathf.Lerp(0.7f, Soft, _entered / FromDoor), part = 1 - Mathf.Exp(-seconds / soft);
            _yawNow = Mathf.Lerp(_yawNow, _yaw, part);
            _pitchNow = Mathf.Lerp(_pitchNow, _pitch, part);
            _distanceNow = Mathf.Lerp(_distanceNow, _distance, part);
            _heightNow = Mathf.Lerp(_heightNow, _height, part);
            Quaternion turn = Quaternion.Euler(_pitchNow, _yawNow, 0);
            Vector3 at = Middle - turn * Vector3.forward * _distanceNow;
            at.y = Mathf.Clamp(at.y, 0.6f, WorkshopRoom.Height - 9);
            _lens.SetPositionAndRotation(at, Quaternion.LookRotation(Middle - at, Vector3.up));
            _camera.ResetProjectionMatrix();
            _camera.fieldOfView = Mathf.Lerp(Lens, WideLens, Mathf.InverseLerp(WidensFrom, Farthest, _distanceNow));
            Matrix4x4 projection = _camera.projectionMatrix;
            projection.m02 = 1 - 2 * Across;
            _camera.projectionMatrix = projection;
        }
    }
}
