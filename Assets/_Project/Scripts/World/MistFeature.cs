using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace Prehistoric
{
    // Mist and shafts of light (Shaders/Mist.shader): half-size march, then laid over the opaque picture. Values come from Daylight.
    public sealed class MistFeature : ScriptableRendererFeature
    {
        public Shader shader;
        Material mat; Pass pass;
        public override void Create()
        {
            if (shader == null) shader = Shader.Find("Hidden/PS/Mist");
            if (shader != null) mat = CoreUtils.CreateEngineMaterial(shader);
            pass = new Pass { renderPassEvent = RenderPassEvent.BeforeRenderingTransparents };
        }
        public override void AddRenderPasses(ScriptableRenderer r, ref RenderingData d)
        {
            if (mat == null || d.cameraData.cameraType == CameraType.Preview || d.cameraData.cameraType == CameraType.Reflection) return;
            pass.mat = mat; pass.ConfigureInput(ScriptableRenderPassInput.Depth); r.EnqueuePass(pass);
        }
        protected override void Dispose(bool d) => CoreUtils.Destroy(mat);

        sealed class Pass : ScriptableRenderPass
        {
            public Material mat;
            class Data { public Material mat; public TextureHandle src; }
            public override void RecordRenderGraph(RenderGraph g, ContextContainer frame)
            {
                var res = frame.Get<UniversalResourceData>();
                if (res.isActiveTargetBackBuffer) return; // the small icon pictures
                var desc = g.GetTextureDesc(res.activeColorTexture);
                desc.width = Mathf.Max(1, desc.width / 2); desc.height = Mathf.Max(1, desc.height / 2); desc.format = UnityEngine.Experimental.Rendering.GraphicsFormat.R16G16B16A16_SFloat;
                desc.name = "_Mist"; desc.clearBuffer = false; desc.msaaSamples = MSAASamples.None; desc.filterMode = FilterMode.Bilinear;
                var mist = g.CreateTexture(desc);
                using (var b = g.AddRasterRenderPass<Data>("Mist march", out var data))
                {
                    data.mat = mat; b.UseTexture(res.cameraDepthTexture); if (res.mainShadowsTexture.IsValid()) b.UseTexture(res.mainShadowsTexture);
                    b.UseAllGlobalTextures(true); b.SetRenderAttachment(mist, 0);
                    b.SetRenderFunc(static (Data d, RasterGraphContext c) => { Blitter.BlitTexture(c.cmd, new Vector4(1, 1, 0, 0), d.mat, 0); });
                }
                using (var b = g.AddRasterRenderPass<Data>("Mist lay", out var data))
                {
                    data.mat = mat; data.src = mist; b.UseTexture(mist); b.UseTexture(res.cameraDepthTexture); b.UseAllGlobalTextures(true);
                    b.SetRenderAttachment(res.activeColorTexture, 0, AccessFlags.ReadWrite);
                    b.SetRenderFunc(static (Data d, RasterGraphContext c) => Blitter.BlitTexture(c.cmd, d.src, new Vector4(1, 1, 0, 0), d.mat, 1));
                }
            }
        }
    }
}
