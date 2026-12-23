using System;
using SpaceRace.Flight;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceRace.Drawing
{
    /// <summary>
    /// The sun, the sky and the light they throw. It's always late afternoon under the camera, wherever that is. The
    /// light fades from the painted sky's at the ground to bare sunlight in space.
    /// </summary>
    public sealed class Daylight
    {
        private static readonly int SkyFromWorld = Shader.PropertyToID("_SkyFromWorld"), Height = Shader.PropertyToID("_Height"),
            Below = Shader.PropertyToID("_Below"), GroundSun = Shader.PropertyToID("_GroundSun"), SkyPicture = Shader.PropertyToID("_SkyPicture"),
            ClearSky = Shader.PropertyToID("_ClearSky"), SkyLight = Shader.PropertyToID("_SkyLight");

        // The sun's place in the Blender scene the sky was painted in: x and y over the ground, z up.
        private const float SunTurn = 128 * Mathf.Deg2Rad, SunHeight = 13 * Mathf.Deg2Rad;
        private static readonly Vector3 SunInSky = new Vector3(Mathf.Sin(SunTurn) * Mathf.Cos(SunHeight), Mathf.Cos(SunTurn) * Mathf.Cos(SunHeight), Mathf.Sin(SunHeight));
        private static readonly Color AtGround = new Color(1, 0.745f, 0.51f).linear * (4.8f / Mathf.PI), InSpace = new Color(1, 0.96f, 0.9f).linear * 2.2f;
        private static readonly Color FromGround = new Color(0.3f, 0.25f, 0.2f);

        // From the site's own axes in Unity to Blender's.
        private static readonly Matrix4x4 SkyFromSite = new Matrix4x4(new Vector4(-1, 0, 0, 0), new Vector4(0, 0, 1, 0), new Vector4(0, -1, 0, 0), new Vector4(0, 0, 0, 1));

        private readonly CelestialBody _body;
        private readonly Light _sun;

        public Daylight(CelestialBody body, Camera lens, Light sun, Paints paints)
        {
            _body = body;
            _sun = sun;
            lens.clearFlags = CameraClearFlags.Skybox;
            RenderSettings.skybox = paints.Sky;
            RenderSettings.sun = sun;
            RenderSettings.fog = false;
            // The shaders work out the sky's light and reflections themselves, because up turns as the rocket flies.
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.black;
            RenderSettings.reflectionIntensity = 0;
            Shader.SetGlobalTexture(SkyPicture, paints.SkyPicture);
            Shader.SetGlobalTexture(ClearSky, paints.ClearSky);
            Shader.SetGlobalTexture(SkyLight, paints.SkyLight);
            Shader.SetGlobalVector(GroundSun, AtGround);
        }

        public void Follow(Vec3d camera)
        {
            Matrix4x4 fromWorld = SkyFromSite * Matrix4x4.Rotate(Quaternion.Inverse(ToUnity.Rotation(CelestialBody.Upright(camera)) * Quaternion.Euler(0, PadModel.Turn, 0)));
            double height = Math.Max(_body.Altitude(camera), 0), thick = _body.Air.ScaleHeight, farther = _body.Radius / (_body.Radius + height);
            float air = (float)Math.Exp(-height / thick);
            Shader.SetGlobalMatrix(SkyFromWorld, fromWorld);
            Shader.SetGlobalVector(Height, new Vector4((float)height, (float)_body.Radius, (float)thick, air));
            Shader.SetGlobalVector(Below, FromGround * (float)(farther * farther));

            Color light = Color.Lerp(InSpace, AtGround, air);
            float strength = light.maxColorComponent;
            _sun.color = (light / strength).gamma;
            _sun.intensity = strength;
            _sun.transform.rotation = Quaternion.LookRotation(-fromWorld.transpose.MultiplyVector(SunInSky));
        }
    }
}
