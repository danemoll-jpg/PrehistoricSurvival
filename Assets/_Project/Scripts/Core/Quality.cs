using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Prehistoric
{
    // The lighter picture, for the Steam Deck (found by its device name) or with -low.
    public static class Quality
    {
        public static bool Low { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init()
        {
            string n = (SystemInfo.deviceModel + " " + SystemInfo.graphicsDeviceName).ToLowerInvariant(); Low = GameArgs.Has("-low") || n.Contains("jupiter") || n.Contains("galileo") || n.Contains("vangogh") || n.Contains("steam deck");
            if (!Low) return; var u = Object.Instantiate((UniversalRenderPipelineAsset)QualitySettings.renderPipeline); u.renderScale = .85f; u.upscalingFilter = UpscalingFilterSelection.Linear; /* the cleverer ones are left out of the build and give a black screen */ u.shadowDistance = 160; u.mainLightShadowmapResolution = 2048; u.shadowCascadeCount = 3; QualitySettings.renderPipeline = u; QualitySettings.lodBias = 1.3f;
        }
    }
}
