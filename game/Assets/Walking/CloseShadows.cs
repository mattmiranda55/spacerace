using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SpaceRace.Walking
{
    /// <summary>
    /// Sharpens the shadows near the camera. A flight's are spread out for a rocket that's far away, and a person's shadow gets lost in them.
    /// Takes them back to what they were when it's disposed.
    /// </summary>
    public sealed class CloseShadows : IDisposable
    {
        /// <summary>Where each of the first three shadow pictures ends, in meters. The fourth goes as far as in a flight.</summary>
        private static readonly Vector3 Ends = new Vector3(7, 26, 95);

        private readonly UniversalRenderPipelineAsset _pipeline;
        private readonly Vector3 _before;

        public CloseShadows()
        {
            _pipeline = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
            _before = _pipeline.cascade4Split;
            _pipeline.cascade4Split = Ends / _pipeline.shadowDistance;
        }

        public void Dispose() => _pipeline.cascade4Split = _before;
    }
}
