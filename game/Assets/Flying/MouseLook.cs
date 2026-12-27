using System;
using SpaceRace.Measuring;
using SpaceRace.Menus;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SpaceRace.Flying
{
    /// <summary>Looking around with the mouse, by the player's settings.</summary>
    public static class MouseLook
    {
        private const double Speed = 0.0025;
        /// <summary>This much more on the mouse setting looks around twice as fast.</summary>
        private const double Doubles = 25;

        /// <summary>Not in a measuring run, because someone else is using the computer.</summary>
        public static void Hold()
        {
            if (RunInfo.PathAfter("-measure") == null) Cursor.lockState = CursorLockMode.Locked;
        }

        public static bool Held => Cursor.lockState == CursorLockMode.Locked;

        /// <summary>How far to look right and up since the last frame, in radians.</summary>
        public static Vector2 Read(Mouse mouse)
        {
            if (mouse.leftButton.wasPressedThisFrame) Hold();
            if (!Held) return Vector2.zero;
            Vector2 moved = mouse.delta.ReadValue() * (float)(Speed * Math.Pow(2, (Settings.MouseSpeed.Value - Settings.MouseSpeed.Normal) / Doubles));
            return Settings.InvertMouse.On ? new Vector2(moved.x, -moved.y) : moved;
        }
    }
}
