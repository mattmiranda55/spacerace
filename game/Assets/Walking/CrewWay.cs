using System;
using System.Linq;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Walking
{
    /// <summary>One tower's way up on the site: its lift and doors as they're drawn, and what's solid about each.</summary>
    public sealed class CrewWay
    {
        public readonly CrewTower Tower;
        private readonly CrewTowerModel _model;
        private readonly Func<Transform, Matrix4x4> _place;
        private readonly (Transform drawn, Transform solid)[] _moving;

        /// <param name="place">Where a drawn piece of its pad is on the site.</param>
        public CrewWay(CrewTower tower, CrewTowerModel model, SiteSolids solids, Func<Transform, Matrix4x4> place)
        {
            (Tower, _model, _place) = (tower, model, place);
            foreach (Transform piece in model.Still) solids.AddOne(piece, place(piece));
            _moving = model.Moving.Select(piece => (piece, solids.AddOne(piece, place(piece)))).ToArray();
        }

        /// <summary>Shows it as it is now, and makes it solid there.</summary>
        public void Move()
        {
            _model.Show(Tower);
            foreach (var (drawn, solid) in _moving)
            {
                Matrix4x4 at = _place(drawn);
                solid.SetPositionAndRotation(at.GetPosition(), at.rotation);
            }
            Physics.SyncTransforms();
        }

        /// <summary>How far someone is from the lift, in meters.</summary>
        public double From(Vec3d feet) => (feet - Tower.AtLift(0, Tower.Lift.Height, 0)).Length;
    }
}
