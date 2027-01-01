using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>What moves on the panel of an airlock: the gauge's hand, the valves' lever, and the lamps that tell if there's air to breathe.</summary>
    internal sealed class AirPanel
    {
        /// <summary>Where the hand is without air, in degrees from straight up, and how far it turns for each pascal.</summary>
        private const float NoAir = -135, ForEach = 27 / 12_000f;
        /// <summary>How far the lever turns to let air out or in, in degrees, and how quickly it follows.</summary>
        private const float LeverTurns = 60, Follows = 6;

        private readonly Transform _hand, _lever;
        private readonly GameObject _go, _stop;
        private float _lean;

        public AirPanel(Transform hand, Transform lever, Transform go, Transform stop) => (_hand, _lever, _go, _stop) = (hand, lever, go.gameObject, stop.gameObject);

        /// <param name="flows">Below 0 while air goes out, and above while it comes in.</param>
        public void Show(AirRoom air, int flows, float seconds)
        {
            _hand.localRotation = Quaternion.Euler(NoAir + ForEach * (float)air.Pressure, 0, 0);
            _lean = Mathf.Lerp(_lean, flows * LeverTurns, 1 - Mathf.Exp(-Follows * seconds));
            _lever.localRotation = Quaternion.Euler(_lean, 0, 0);
            bool safe = air.Pressure > AirRoom.Breathable;
            _go.SetActive(safe);
            _stop.SetActive(!safe);
        }
    }
}
