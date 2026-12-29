using System;
using System.Collections.Generic;
using SpaceRace.Flight;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceRace.Drawing
{
    /// <summary>
    /// The round ground out to the horizon, finest under the rocket. It stays fixed to the planet and is rebuilt
    /// when the rocket has moved far enough. Its colors belong to the planet, so a rebuild doesn't move them.
    /// </summary>
    public sealed class GroundModel
    {
        // The simulation's ground is level with the pad's top. The site's sand is lower than that, so this is too until it's well past the site.
        private const double NearDrop = 0.3, FarDrop = 0.02, NearUntil = 600, FarFrom = 900;
        private const double FirstRing = 25, RingGrowth = 1.12;
        private const int Sides = 96;
        private const double Tile = 100;
        /// <summary>How many tiles the noise in the colors takes to repeat.</summary>
        private const int Repeat = 200;

        public readonly Transform Root;
        private readonly CelestialBody _body;
        private readonly GroundSite _origin;
        private readonly Mesh _mesh = new Mesh { name = "Ground" };
        private GroundSite _center;

        public GroundModel(CelestialBody body, GroundSite origin, Paints paints)
        {
            _body = body;
            _origin = origin;
            var thing = new GameObject("Ground", typeof(MeshFilter), typeof(MeshRenderer));
            Root = thing.transform;
            thing.GetComponent<MeshFilter>().sharedMesh = _mesh;
            var renderer = thing.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = paints.Planet;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            // Unity doesn't look as far as the planet goes, so this always draws it.
            renderer.localBounds = new Bounds(Vector3.zero, Vector3.one * 1e7f);
            Build(origin);
        }

        public Placement At(double time)
        {
            Vec3d place = _body.PointAbove(_center, 0, time);
            return new Placement(time, place, CelestialBody.Upright(place));
        }

        public void Follow(Vec3d position, double time)
        {
            double moved = Vec3d.Angle(position, _body.PointAbove(_center, 0, time)) * _body.Radius;
            if (moved > Math.Max(500, _body.Altitude(position) * 0.05)) Build(_body.SiteUnder(position, time));
        }

        private void Build(GroundSite center)
        {
            _center = center;
            Quatd frame = CelestialBody.Upright(_body.PointAbove(center, 0, 0));
            // Whole tiles are taken off, because a 32-bit texture coordinate gets coarse far from the pad.
            var (east, north) = Painted(center);
            double wholeEast = Math.Floor(east / Repeat) * Repeat, wholeNorth = Math.Floor(north / Repeat) * Repeat;

            var points = new List<Vector3> { Vector3.down * (float)Drop(east, north) };
            var normals = new List<Vector3> { Vector3.up };
            var paint = new List<Vector2> { new Vector2((float)(east - wholeEast), (float)(north - wholeNorth)) };
            var map = new List<Vector2> { Kilometers(east, north) };
            var corners = new List<int>();
            for (double distance = FirstRing; distance < _body.Radius * Math.PI / 2; distance *= RingGrowth)
            {
                double angle = distance / _body.Radius, half = Math.Sin(angle / 2);
                int ring = points.Count, inner = ring - Sides;
                for (int i = 0; i < Sides; i++)
                {
                    double turn = 2 * Math.PI * i / Sides;
                    var up = new Vec3d(Math.Sin(angle) * Math.Cos(turn), Math.Cos(angle), Math.Sin(angle) * Math.Sin(turn));
                    var (e, n) = Painted(_body.SiteUnder(frame.Rotate(up), 0));
                    points.Add(ToUnity.Vector(new Vec3d(up.X, -2 * half * half, up.Z) * _body.Radius - up * Drop(e, n)));
                    normals.Add(ToUnity.Vector(up));
                    paint.Add(new Vector2((float)(e - wholeEast), (float)(n - wholeNorth)));
                    map.Add(Kilometers(e, n));

                    int next = (i + 1) % Sides;
                    if (ring == 1) corners.AddRange(new[] { 0, ring + i, ring + next });
                    else corners.AddRange(new[] { inner + i, ring + i, ring + next, inner + i, ring + next, inner + next });
                }
            }
            _mesh.Clear();
            _mesh.SetVertices(points);
            _mesh.SetNormals(normals);
            _mesh.SetUVs(0, paint);
            _mesh.SetUVs(1, map);
            _mesh.SetTriangles(corners, 0);
        }

        /// <summary>A round piece of ground with a crater in it.</summary>
        public sealed class Patch
        {
            internal readonly List<Vector3> Points = new List<Vector3>(), Normals = new List<Vector3>();
            internal readonly List<Vector2> Paint = new List<Vector2>(), Map = new List<Vector2>();
            internal readonly List<int> Corners = new List<int>();
            /// <summary>Its middle on the map in kilometers, and two rows that turn meters from there into a circle of 1.</summary>
            public Vector4 OnMap, AcrossMap;

            public void Fill(Mesh mesh)
            {
                mesh.Clear();
                mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(Points);
                mesh.SetNormals(Normals);
                mesh.SetUVs(0, Paint);
                mesh.SetUVs(1, Map);
                mesh.SetTriangles(Corners, 0);
            }
        }

        /// <summary>Works on any thread. Its middle goes where the crater's is, standing upright.</summary>
        public Patch PatchFor(Crater crater)
        {
            const int rings = 48, sides = 128;
            var patch = new Patch();
            Quatd frame = CelestialBody.Upright(crater.At);
            var (east, north) = Painted(_body.SiteUnder(crater.At, 0));
            double wholeEast = Math.Floor(east / Repeat) * Repeat, wholeNorth = Math.Floor(north / Repeat) * Repeat, step = crater.HalfWide * 0.02;
            for (int i = 0; i <= rings; i++)
                for (int k = 0; k < (i == 0 ? 1 : sides); k++)
                {
                    double away = Crater.Ends * i / rings, turn = 2 * Math.PI * k / sides, along = away * crater.HalfLong * Math.Cos(turn), across = away * crater.HalfWide * Math.Sin(turn);
                    Vec3d up = CelestialBody.Up(crater.At + crater.Along * along + crater.Across * across);
                    var (e, n) = Painted(_body.SiteUnder(up, 0));
                    double height = crater.HeightAt(along, across);
                    patch.Points.Add(ToUnity.Vector(frame.InverseRotate(up * (_body.Radius - Drop(e, n) + height) - crater.At)));
                    Vec3d normal = up - crater.Along * ((crater.HeightAt(along + step, across) - height) / step) - crater.Across * ((crater.HeightAt(along, across + step) - height) / step);
                    patch.Normals.Add(ToUnity.Vector(frame.InverseRotate(i == rings ? up : normal.Normalized)));
                    patch.Paint.Add(new Vector2((float)(e - wholeEast), (float)(n - wholeNorth)));
                    patch.Map.Add(Kilometers(e, n));
                    if (i == 0) continue;
                    int next = (k + 1) % sides, ring = 1 + (i - 1) * sides, inner = ring - sides;
                    if (i == 1) patch.Corners.AddRange(new[] { 0, ring + next, ring + k });
                    else patch.Corners.AddRange(new[] { inner + k, ring + next, ring + k, inner + k, inner + next, ring + next });
                }
            // The map is stretched far from the pad, so its ends are looked up on it.
            Vector2 middle = Kilometers(east, north), a = End(crater.Along * crater.HalfLong), b = End(crater.Across * crater.HalfWide);
            float area = a.x * b.y - a.y * b.x;
            patch.OnMap = middle;
            patch.AcrossMap = new Vector4(b.y / area, -b.x / area, -a.y / area, a.x / area);
            return patch;

            Vector2 End(Vec3d way)
            {
                var (e, n) = Painted(_body.SiteUnder(crater.At + way * Crater.Ends, 0));
                return new Vector2((float)((e - east) * Tile), (float)((n - north) * Tile));
            }
        }

        /// <summary>How high the drawn ground is above a flat plane through the pad, this many meters from it.</summary>
        public static double HeightAt(double away) => -Drop(away / Tile, 0) - away * away / (2 * CelestialBody.Earth.Radius);

        /// <summary>How far under the simulation's ground it's drawn, in meters.</summary>
        private static double Drop(double east, double north)
        {
            double away = Math.Sqrt(east * east + north * north) * Tile;
            return NearDrop + (FarDrop - NearDrop) * Math.Clamp((away - NearUntil) / (FarFrom - NearUntil), 0, 1);
        }

        private static Vector2 Kilometers(double east, double north) => new Vector2((float)(east * Tile / 1000), (float)(north * Tile / 1000));

        /// <summary>Where a spot falls on the map, in tiles east and north of the pad.</summary>
        private (double east, double north) Painted(GroundSite site)
        {
            double east = Math.IEEERemainder(site.Longitude - _origin.Longitude, 2 * Math.PI) * Math.Cos(_origin.Latitude);
            return (east * _body.Radius / Tile, (site.Latitude - _origin.Latitude) * _body.Radius / Tile);
        }
    }
}
