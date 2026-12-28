using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>The player in the capsule's seat, lying back with the feet toward the hatch, and what they see from there.</summary>
    public sealed class SeatedCrew
    {
        /// <summary>The head leans back this far in the seat, in degrees.</summary>
        private const float LeansBack = 41;
        private const double MostAside = 115 * Constants.Degree, MostUp = 55 * Constants.Degree, MostDown = 72 * Constants.Degree;
        /// <summary>The eyes are this far ahead of the body's, or the suit's collar would fill the view of whoever looks down.</summary>
        private static readonly Vector3 LeansIn = new Vector3(0, 0, 0.04f);

        private readonly AstronautMover _body;
        /// <summary>How far they look to the right and up, in radians. Straight ahead is the middle of the screens.</summary>
        public double Aside, Up;

        public SeatedCrew(AstronautMover body) { _body = body; }

        /// <param name="looked">How far they looked right and up since the last frame, in radians.</param>
        public void Look(Vector2 looked)
        {
            Aside = System.Math.Clamp(Aside + looked.x, -MostAside, MostAside);
            Up = System.Math.Clamp(Up + looked.y, -MostDown, MostUp);
        }

        /// <summary>Puts the body in the seat. It stays there, whatever the capsule does.</summary>
        public void Sit(CapsuleModel capsule)
        {
            Transform root = _body.Model.Root;
            root.SetParent(capsule.Cabin, false);
            root.SetLocalPositionAndRotation(CapsuleModel.Seat, Quaternion.Euler(0, 180, 0));
            _body.Sit();
        }

        /// <summary>Where the eyes are in the cabin, and which way they look.</summary>
        public (Vector3 at, Quaternion look) Eyes()
        {
            Quaternion lies = Quaternion.Euler(0, 180, 0) * Quaternion.Euler(-LeansBack, 0, 0), turn = lies * Quaternion.Euler(0, (float)(Aside / Constants.Degree), 0);
            Vector3 neck = CapsuleModel.Seat + Quaternion.Euler(0, 180, 0) * _body.SeatedNeck;
            return (neck + lies * LeansIn + turn * AstronautMover.EyesFromNeck((float)Up), turn * Quaternion.Euler((float)(-Up / Constants.Degree), 0, 0));
        }
    }
}
