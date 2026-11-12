using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

/// <summary>
/// 전투 이펙트 카메라가 반투명(이펙트)을 그리기 직전의 화면(배경 + 캐릭터)을 _STSGrabTexture 로 복사합니다.
/// '공간 가르기' 셰이더(STS_SpaceSplit)가 이 텍스처를 궤적 양쪽으로 반대로 밀어 그려서 화면이 갈라진 것처럼 보이게 합니다.
///
/// 메인 카메라는 아무것도 그리지 않고 배경·유닛이 오버레이 카메라에서 반투명으로 그려지므로
/// URP 기본 Opaque Texture(Scene Color)에는 담기지 않습니다. 그래서 이펙트 카메라 차례에 직접 복사합니다.
/// 렌더러 에셋을 고치지 않도록 카메라 렌더 시작 시점에 패스를 끼워 넣습니다.
/// </summary>
public static class SceneGrabHook
{
    public const string EffectLayerName = "BattleEffect";

    private static SceneGrabPass pass;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Initialize()
    {
        RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
        RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
    }

    private static void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
    {
        if (camera.cameraType != CameraType.Game)
            return;

        int layer = LayerMask.NameToLayer(EffectLayerName);
        if (layer < 0 || (camera.cullingMask & (1 << layer)) == 0)
            return;

        UniversalAdditionalCameraData data = camera.GetUniversalAdditionalCameraData();
        if (data == null || data.scriptableRenderer == null)
            return;

        pass ??= new SceneGrabPass();
        data.scriptableRenderer.EnqueuePass(pass);
    }

    private class SceneGrabPass : ScriptableRenderPass
    {
        private static readonly int GrabTextureId = Shader.PropertyToID("_STSGrabTexture");

        private class PassData
        {
            public TextureHandle source;
            public TextureHandle destination;
        }

        public SceneGrabPass()
        {
            renderPassEvent = RenderPassEvent.BeforeRenderingTransparents;
            profilingSampler = new ProfilingSampler("STS Scene Grab");
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            UniversalResourceData resources = frameData.Get<UniversalResourceData>();
            if (resources.isActiveTargetBackBuffer)
                return;

            TextureHandle source = resources.activeColorTexture;
            if (!source.IsValid())
                return;

            TextureDesc desc = renderGraph.GetTextureDesc(source);
            desc.name = "_STSGrabTexture";
            desc.clearBuffer = false;
            desc.msaaSamples = MSAASamples.None;
            TextureHandle destination = renderGraph.CreateTexture(desc);

            using (IUnsafeRenderGraphBuilder builder = renderGraph.AddUnsafePass("STS Scene Grab", out PassData data, profilingSampler))
            {
                data.source = source;
                data.destination = destination;
                builder.UseTexture(source, AccessFlags.Read);
                builder.UseTexture(destination, AccessFlags.Write);
                builder.AllowPassCulling(false);
                builder.SetGlobalTextureAfterPass(destination, GrabTextureId);
                builder.SetRenderFunc((PassData passData, UnsafeGraphContext context) =>
                {
                    CommandBuffer cmd = CommandBufferHelpers.GetNativeCommandBuffer(context.cmd);
                    Blitter.BlitCameraTexture(cmd, passData.source, passData.destination);
                });
            }
        }
    }
}
