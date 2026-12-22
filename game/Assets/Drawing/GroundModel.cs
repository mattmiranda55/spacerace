using System;
using System.Collections.Generic;
using SpaceRace.Flight;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceRace.Drawing
{
    /// <summary>
    /// The round ground out to the horizon, finest under the rocket. It stays fixed to the planet and is rebuilt
    /// when the rocket has moved far enough. The painted grid belongs to the planet, so a rebuild doesn't move it.
    /// </summary>
    public sealed class GroundModel
    {
        // The simulation's ground is level with the pad's top. Drawn this much lower, the two never share a plane.
        private const double Drop = 0.02;
        private const double FirstRing = 25, RingGrowth = 1.12;
        private const int Sides = 96;
        private const double Tile = 100;
        private const int TilePixels = 2048;
        /// <summary>How many tiles the big squares take to repeat. They're what shows from high up.</summary>
        private const int BigTiles = 200;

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
            var paint = new Material(paints.Ground) { mainTexture = Grid() };
            paint.SetTexture("_DetailAlbedoMap", BigSquares());
            paint.SetTextureScale("_DetailAlbedoMap", Vector2.one / BigTiles);
            renderer.sharedMaterial = paint;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            Build(origin);
        }

        public Placement At(double time)
        {
            Vec3d place = _body.PointAbove(_center, -Drop, time);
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
            double wholeEast = Math.Floor(east / BigTiles) * BigTiles, wholeNorth = Math.Floor(north / BigTiles) * BigTiles;

            var points = new List<Vector3> { Vector3.zero };
            var normals = new List<Vector3> { Vector3.up };
            var paint = new List<Vector2> { new Vector2((float)(east - wholeEast), (float)(north - wholeNorth)) };
            var corners = new List<int>();
            for (double distance = FirstRing; distance < _body.Radius * Math.PI / 2; distance *= RingGrowth)
            {
                double angle = distance / _body.Radius, half = Math.Sin(angle / 2);
                int ring = points.Count, inner = ring - Sides;
                for (int i = 0; i < Sides; i++)
                {
                    double turn = 2 * Math.PI * i / Sides;
                    var up = new Vec3d(Math.Sin(angle) * Math.Cos(turn), Math.Cos(angle), Math.Sin(angle) * Math.Sin(turn));
                    points.Add(ToUnity.Vector(new Vec3d(up.X, -2 * half * half, up.Z) * _body.Radius));
                    normals.Add(ToUnity.Vector(up));
                    var (e, n) = Painted(_body.SiteUnder(frame.Rotate(up), 0));
                    paint.Add(new Vector2((float)(e - wholeEast), (float)(n - wholeNorth)));

                    int next = (i + 1) % Sides;
                    if (ring == 1) corners.AddRange(new[] { 0, ring + i, ring + next });
                    else corners.AddRange(new[] { inner + i, ring + i, ring + next, inner + i, ring + next, inner + next });
                }
            }
            _mesh.Clear();
            _mesh.SetVertices(points);
            _mesh.SetNormals(normals);
            _mesh.SetUVs(0, paint);
            _mesh.SetTriangles(corners, 0);
        }

        /// <summary>Where a spot falls on the painted grid, in tiles east and north of the pad.</summary>
        private (double east, double north) Painted(GroundSite site)
        {
            double east = Math.IEEERemainder(site.Longitude - _origin.Longitude, 2 * Math.PI) * Math.Cos(_origin.Latitude);
            return (east * _body.Radius / Tile, (site.Latitude - _origin.Latitude) * _body.Radius / Tile);
        }

        /// <summary>A line every 10 m, a wide one every 100 m, and 50 m squares in two greys.</summary>
        private static Texture2D Grid()
        {
            const byte line = 90, light = 190, dark = 165;
            double meters = Tile / TilePixels;
            var pixels = new Color32[TilePixels * TilePixels];
            for (int y = 0; y < TilePixels; y++)
                for (int x = 0; x < TilePixels; x++)
                {
                    double east = x * meters, north = y * meters;
                    bool painted = OnLine(east, 10, 0.1) || OnLine(north, 10, 0.1) || OnLine(east, 100, 0.4) || OnLine(north, 100, 0.4);
                    byte grey = painted ? line : (east < 50) == (north < 50) ? light : dark;
                    pixels[y * TilePixels + x] = new Color32(grey, grey, grey, 255);
                }
            var texture = new Texture2D(TilePixels, TilePixels, TextureFormat.RGBA32, true)
            {
                wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 16
            };
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }

        /// <summary>1 km and 10 km squares. The ground's color is multiplied by twice this, so half leaves it alone.</summary>
        private static Texture2D BigSquares()
        {
            const int kilometers = (int)(Tile * BigTiles / 1000), pixelsPerKilometer = 32, size = kilometers * pixelsPerKilometer;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int east = x / pixelsPerKilometer, north = y / pixelsPerKilometer;
                    int grey = 128 + ((east + north) % 2 == 0 ? 14 : -14) + ((east / 10 + north / 10) % 2 == 0 ? 22 : -22);
                    pixels[y * size + x] = new Color32((byte)grey, (byte)grey, (byte)grey, 255);
                }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true, true)
            {
                wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 16
            };
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }

        private static bool OnLine(double at, double every, double halfWidth) =>
            Math.Abs(Math.IEEERemainder(at, every)) <= halfWidth;
    }
}
