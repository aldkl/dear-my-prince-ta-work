using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class SetCameraFOVFeature : ScriptableRendererFeature
{
    class SetCameraFOVPass : ScriptableRenderPass
    {
        static readonly int _CurrentCameraFOV = Shader.PropertyToID("_CurrentCameraFOV");

        public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
        {
            var camera = renderingData.cameraData.camera;
            if (camera == null)
                return;

            Shader.SetGlobalFloat(_CurrentCameraFOV, camera.fieldOfView);
        }
    }

    SetCameraFOVPass pass;

    public override void Create()
    {
        pass = new SetCameraFOVPass();
        pass.renderPassEvent = RenderPassEvent.BeforeRendering; // 렌더링 시작 전에 실행
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        renderer.EnqueuePass(pass);
    }
}