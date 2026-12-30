using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>The player in their seat, leaning back, and what they see from there.</summary>
    public sealed class SeatedCrew
    {
        /// <summary>The head leans back this far from the seat's own upright, in degrees.</summary>
        private const float LeansBack = 41;
        private const double MostAside = 115 * Constants.Degree, MostUp = 55 * Constants.Degree, MostDown = 72 * Constants.Degree;
        /// <summary>The eyes are this far ahead of the body's, or the suit's collar would fill the view of whoever looks down.</summary>
        private static readonly Vector3 LeansIn = new Vector3(0, 0, 0.04f);

        private readonly AstronautMover _body;
        private Seat _seat;
        /// <summary>How far they look to the right and up, in radians. Straight ahead is the middle of the screens.</summary>
        public double Aside, Up;

        public SeatedCrew(AstronautMover body) { _body = body; }

        /// <param name="looked">How far they looked right and up since the last frame, in radians.</param>
        public void Look(Vector2 looked)
        {
            Aside = System.Math.Clamp(Aside + looked.x, -MostAside, MostAside);
            Up = System.Math.Clamp(Up + looked.y, -MostDown, MostUp);
        }

        /// <summary>Puts the body in the seat. It stays there, whatever the ship does.</summary>
        public void Sit(ICabin ship)
        {
            Transform root = _body.Model.Root;
            _seat = ship.Seat;
            root.SetParent(ship.Cabin, false);
            root.SetLocalPositionAndRotation(_seat.At, _seat.Turn);
            _body.Sit();
        }

        /// <summary>The way the head of someone in a cabin's seat points, for whoever looks straight ahead.</summary>
        public static Vector3 HeadUp(ICabin ship) => ship.Seat.Turn * Quaternion.Euler(-LeansBack, 0, 0) * Vector3.up;

        /// <summary>Where the eyes are in the cabin, and which way they look.</summary>
        public (Vector3 at, Quaternion look) Eyes()
        {
            Quaternion lies = _seat.Turn * Quaternion.Euler(-LeansBack, 0, 0), turn = lies * Quaternion.Euler(0, (float)(Aside / Constants.Degree), 0);
            Vector3 neck = _seat.At + _seat.Turn * _body.SeatedNeck;
            return (neck + lies * LeansIn + turn * AstronautMover.EyesFromNeck((float)Up), turn * Quaternion.Euler((float)(-Up / Constants.Degree), 0, 0));
        }
    }
}
