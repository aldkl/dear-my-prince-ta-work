/*
이 셰이더는 "최소한의" 셰이더 코드로 첫 번째 URP 커스텀 툰 라이팅 셰이더를 작성하는 방법을 보여주는 간단하고 짧은 예제입니다.
이 셰이더를 시작점으로 사용하여 URP14(Unity2022.3) 이상을 위한 자신만의 커스텀 툰 라이팅 셰이더를 개발하기 위해 코드를 추가/편집할 수 있습니다.

보통, "SimpleURPToonLitOutlineExample_LightingEquation.hlsl"만 편집하는 것으로 대부분의 시각적 결과를 제어할 수 있습니다.

이 셰이더는 5개의 패스를 포함합니다:
0.UniversalForwardOnly 패스   (이 패스는 항상 _CameraColorAttachment* & _CameraDepthAttachment*에 렌더링됩니다)
1.Outline              패스   (이 패스는 항상 _CameraColorAttachment* & _CameraDepthAttachment*에 렌더링됩니다)
2.ShadowCaster         패스   (URP의 그림자 캐스터 렌더링을 위한 것으로, _MainLightShadowmapTexture* 및 _AdditionalLightsShadowmapTexture*에 렌더링됩니다. 캐릭터가 그림자를 드리우지 않으면 이 패스는 전혀 렌더링되지 않습니다)
3.DepthOnly            패스   (URP의 _CameraDepthTexture 렌더링을 위한 것입니다. 프로젝트가 URP의 오프스크린 깊이 사전 패스를 렌더링하지 않으면 이 패스는 전혀 렌더링되지 않습니다)
4.DepthNormalsOnly     패스   (URP의 _CameraDepthTexture + _CameraNormalsTexture 렌더링을 위한 것입니다. 프로젝트가 URP의 오프스크린 깊이+노멀 사전 패스를 렌더링하지 않으면 이 패스는 전혀 렌더링되지 않습니다)


- 대부분의 경우, 이 툰 라이팅 셰이더를 고유한 동적 캐릭터에 사용하므로 간결함을 위해 라이트맵 관련 코드는 모두 제거되었습니다.
- 배칭을 위해, 우리는 SRP 배칭에만 의존합니다. 이는 URP에서 동일한 셰이더를 사용하는 많은 고유한 애니메이션 SkinnedMeshRenderer 캐릭터를 렌더링하는 데 가장 실용적인 배칭 방법입니다.

대부분의 속성은 URP Lit 셰이더의 명명 규칙을 따르려고 시도할 것입니다.
따라서 URP Lit 재질의 셰이더를 이 툰 라이팅 셰이더로 전환하면 이 셰이더에 정의된 대부분의 원본 속성이 유지됩니다.
URP Lit 셰이더의 명명 규칙은 URP의 Lit.shader를 참조하세요.

이 셰이더에서는 때때로 토글 가능한 기능에 대해 "shader_feature & multi_compile" 대신 "조건부 이동(a?b:c)" 또는 "정적 균일 분기(if(_Uniform))"를 선택합니다.
그 이유는:
    - 이 셰이더의 빌드 시간이 너무 길어지는 것을 피하기 위함입니다(2^n)
    - 셰이더 크기와 메모리 사용량이 쉽게 너무 커지는 것을 피하기 위함입니다(2^n), 2GB 메모리의 iOS 모바일은 너무 많은 multi_compile을 사용하면 쉽게 충돌할 수 있습니다
    - 새로운 셰이더 변형이 카메라에 처음 보일 때 렌더링 스파이크/끊김을 피하기 위함입니다(프로파일러에서 "GPU 프로그램 생성")
    - ShaderVariantCollection의 키워드 조합 복잡성을 증가시키는 것을 피하기 위함입니다
    - SRP 배칭은 셰이더 변형별 배칭이지 셰이더별 배칭이 아니기 때문에 SRP 배칭이 깨지는 것을 방지하기 위함입니다

    모든 현대 GPU(최신 고성능 모바일 기기 포함)는 레지스터 압력이 병목 현상이 아니라면 "정적 균일 분기"를 "거의" 성능 비용 없이 처리할 수 있습니다.
    일반적으로 분기에는 4가지 경우가 있으며, 여기서는 비용이 낮은 순서대로 정렬했습니다.
    그리고 보통 "경우 4"만 걱정하면 됩니다!

    경우 1 - 컴파일 시간 상수 if():
        // 모든 플랫폼에서 절대적으로 0의 성능 비용, 유니티의 셰이더 컴파일러는 if()의 거짓 측을 데드 코드로 취급하고 완전히 제거합니다
        // 셰이더 컴파일러는 데드 코드 제거에 매우 뛰어납니다
        #define SHOULD_RUN_FANCY_CODE 0
        if(SHOULD_RUN_FANCY_CODE) {...}

    경우 2 - 정적 균일 분기 if():
        // 합리적으로 낮은 성능 비용(OpenGLES2 제외, OpenGLES2는 분기가 없어 항상 두 경로를 모두 실행하고 거짓 경로를 폐기합니다)
        // OpenGLES2는 2024년에는 더 이상 중요하지 않으므로, 적절한 경우 정적 균일 분기 if()를 사용할 것입니다
        CBUFFER_START(UnityPerMaterial)
            float _ShouldRunFancyCode; // 보통 머티리얼 인스펙터에서 [Toggle]로 제어되거나, C#에서 material.SetFloat(1 또는 0)로 제어됩니다
        CBUFFER_END
        if(_ShouldRunFancyCode) {...}

    경우 3 - wavefront/warp 내부에서 다이버전스 없는 동적 분기 if(): 
        bool shouldRunFancyCode = (일부 셰이더 계산); // wavefront/warp 내의 모든 픽셀(8x8 픽셀 그룹이라고 상상해보세요)이 모두 같은 경로로 들어가면 다이버전스가 없습니다.
        if(shouldRunFancyCode) {...}

    경우 4 - wavefront/warp 내부에서 다이버전스가 있는 동적 분기 if(): 
        // 이것은 GPU를 정말로 느리게 만드는 유일한 경우입니다! 가능한 한 피해야 합니다
        bool shouldRunFancyCode = (일부 셰이더 계산); // wavefront/warp 내의 픽셀(8x8 픽셀 그룹이라고 상상해보세요)이 다른 경로로 들어가서, 8x8 스레드 그룹 내에서 63대 1이더라도 여전히 다이버전스입니다!
        if(shouldRunFancyCode) {...} 

    경우 1-4의 차이를 이해하고 싶다면,
    셰이더에서 if() / 분기 / 다이버전스의 비용에 대한 추가 자료가 있습니다:
    - https://stackoverflow.com/questions/37827216/do-conditional-statements-slow-down-shaders
    - https://stackoverflow.com/questions/5340237/how-much-performance-do-conditionals-and-unused-samplers-textures-add-to-sm2-3-p/5362006#5362006
    - https://twitter.com/bgolus/status/1235351597816795136
    - https://twitter.com/bgolus/status/1235254923819802626?s=20
    - https://www.shadertoy.com/view/wlsGDl?fbclid=IwAR1ByDhQBck8VO0AMPS5XpbtBPSzSN9Mh8clW4itRgDIpy5ROcXW1Iyf86g

 [요약] 
    다음을 기억하세요(모바일 플랫폼에서도): 
    - if() 자체는 악이 아닙니다. wavefront/warp 내에서 다이버전스가 없다면 사용할 수 있습니다. 그래도 모바일에서는 무료가 아닙니다.
    - "a ? b : c"는 어셈블리 코드에서 조건부 이동(movc / cmov)일 뿐이며, 이미 b와 c를 계산했다면 사용을 걱정하지 마세요
    - lerp(b,c,step())...으로 대체하여 if() 또는 "a ? b : c"를 최적화하려고 하지 마세요. 이미 b와 c를 계산했다면 "a ? b : c"가 항상 더 빠릅니다
    - 분기는 악이 아닙니다. 여전히 무료는 아니지만, 건너뛰는 작업이 무거운 경우 분기를 사용하여 GPU가 더 빠르게 실행되도록 도울 수 있습니다!
    - 하지만 다이버전스는 악입니다! if(condition){...}else{...}를 사용하려면, "condition"이 가능한 한 많은 8x8 픽셀 그룹 내에서 동일한지 확인하세요
    
 [개발자 메모 (1)]
    셰이더 치환(multi_compile/shader_feature)을 사용하는 것은 여전히 셰이더 계산을 건너뛰는 가장 빠른 방법입니다.
    코드가 존재하지 않으면 많은 컴파일러 최적화가 가능해지기 때문입니다. 
    최고의 GPU 성능이 필요하고 긴 빌드 시간과 큰 메모리 사용량을 받아들일 수 있다면, 특히 텍스처 읽기가 있는 기능에 대해 multi_compile/shader_feature를 더 많이 사용할 수 있습니다.

    NiloToonURP의 캐릭터 셰이더는 텍스처 읽기를 건너뛸 수 있다면 항상 셰이더 치환을 선호합니다.
    왜냐하면 GPU 하드웨어는 2015년 이후로 ALU(순수 계산) 성능 성장이 매우 강했지만(모바일 포함),
    메모리 대역폭(일반적으로 버퍼/텍스처 읽기를 의미)의 성장은 상대적으로 약했기 때문입니다.
    (https://community.arm.com/developer/tools-software/graphics/b/blog/posts/moving-mobile-graphics#siggraph2015)

    그리고 GPU가 텍스처 가져오기를 기다리는 동안 유휴 상태가 되지 않습니다.
    GPU는 계산할 것이 100% 없어질 때까지 가능한 모든 ALU 작업(지연 숨김)을 계속합니다.
    또한 대역폭은 열 발생의 가장 큰 원인입니다(특히 능동 냉각이 없는 모바일에서는 과열/발열 스로틀링이 더 쉽게 발생합니다).
    따라서 메모리 대역폭 사용을 낮게 유지하기 위해 최선을 다해야 합니다(더 많은 ALU는 괜찮지만 더 많은 텍스처 읽기는 괜찮지 않으므로),
    가장 쉬운 방법은 셰이더 치환을 사용하여 텍스처 읽기를 제거하는 것입니다.

   하지만 코드가 ALU 전용(순수 계산)이고 if와 else 측 모두에서 계산이 간단하다면, NiloToonURP는 "a ? b : c"를 선호합니다.
    나머지는 정적 균일 분기(일반적으로 if() 내부의 무거운 ALU 전용 코드를 의미)입니다.

  [개발자 메모 (2)]
    게임 프로젝트에서 작업 중이라면 NiloToonURP와 같은 일반적인 도구가 아니라, 항상 4개의 데이터(occlusion/specular/smoothness/any mask.....) 를 하나의 RGBA 텍스처(for fragment shader)로 묶고, 
    4개의 데이터(outlineWidth/ZOffset/face area mask....)를 다른 RGBA 텍스처(for vertex shader)로 묶어 텍스처 압축을 무시한다면 시각적 결과를 변경하지 않고 텍스처 읽기 수를 줄이고 싶을 것입니다.
    하지만 NiloToonURP는 다른 사람/팀/회사가 사용하는 일반적인 도구이기 때문에,
    모든 사용자가 쉽게/빠르게/노력 없이 어떤 모델에도 NiloToon 셰이더를 적용할 수 있어야 한다는 것이 매우 중요하다는 것을 알고 있습니다.
    또한 사용자에게 NiloToon 셰이더만을 위한 특별한 포맷으로 텍스처를 묶도록 강요하는 것은 거의 실용적이지 않다는 것을 알고 있습니다.
    따라서 패킹된 텍스처 방법에 비해 매우 느리더라도 모든 텍스처를 분리하기로 결정했습니다.
    이는 성능 측면에서는 슬픈 결정이지만, 사용 용이성 측면에서는 좋은 결정입니다.
    사용자가 최고의 성능을 필요로 하지 않는다면, 이 결정은 실제로 이 셰이더를 사용할 때 훨씬 더 유연하기 때문에 그들에게 플러스입니다.

   [multi_compile 또는 shader_feature의 _vertex 및 _fragment 접미사에 대해]
    유니티 2020.3에서 유니티는 multi_compile 및 shader_feature에 _vertex, _fragment 접미사를 추가했습니다
    https://docs.unity3d.com/2020.3/Documentation/Manual/SL-MultipleProgramVariants.html (스테이지별 키워드 지시문 사용)

    _vertex 및 _fragment 접미사를 사용하지 않는 것의 유일한 단점은 빌드 크기/메모리 사용량이 아닌 컴파일 시간뿐입니다:
    https://docs.unity3d.com/2020.3/Documentation/Manual/SL-MultipleProgramVariants.html (스테이지별 키워드 지시문)
    "유니티는 이후에 중복을 식별하고 제거하므로, 이 중복 작업은 빌드 크기나 런타임 성능에 영향을 미치지 않습니다;
    그러나 많은 스테이지 및/또는 변형이 있는 경우, 셰이더 컴파일 중에 낭비되는 시간이 상당할 수 있습니다."

---------------------------------------------------------------------------
모바일 GPU 최적화에 대한 더 많은 정보는 여기에서 찾을 수 있으며, 대부분의 모범 사례는 두 GPU(Mali & Adreno)에 모두 적용할 수 있습니다:
https://developer.arm.com/solutions/graphics-and-gaming/arm-mali-gpu-training

[셰이더 빌드 시간 및 메모리]
https://blog.unity.com/engine-platform/2021-lts-improvements-to-shader-build-times-and-memory-usage

[SinglePassInstancing 지원]
https://docs.unity3d.com/2022.2/Documentation/Manual/SinglePassInstancing.html

[조건부가 #pragma 지시문에 영향을 미칠 수 있음]
전처리기 조건부는 어떤 #pragma 지시문이 선택되는지에 영향을 줄 수 있습니다.
https://forum.unity.com/threads/new-shader-preprocessor.790328/
https://docs.unity3d.com/Manual/shader-variant-stripping.html
예제 코드:
{
    #ifdef SHADER_API_DESKTOP
        #pragma multi_compile _ RED GREEN BLUE WHITE
    #else
       #pragma shader_feature RED GREEN BLUE WHITE
    #endif
}
{
    #if SHADER_API_DESKTOP
        #pragma geometry ForwardPassGeometry
    #endif
}
{
    #if SHADER_API_DESKTOP
        #pragma vertex DesktopVert
    #else
        #pragma vertex MobileVert
    #endif
}
{
    #if SHADER_API_DESKTOP
       #pragma multi_compile SHADOWS_LOW SHADOWS_HIGH
       #pragma multi_compile REFLECTIONS_LOW REFLECTIONS_HIGH
       #pragma multi_compile CAUSTICS_LOW CAUSTICS_HIGH
    #elif SHADER_API_MOBILE
       #pragma multi_compile QUALITY_LOW QUALITY_HIGH
       #pragma shader_feature CAUSTICS // shader_feature를 사용하므로, 빌드 시 키워드를 사용하는 머티리얼이 없다면 유니티는 CAUSTICS를 사용하는 변형을 제거합니다.
    #endif
}
하지만 이것은 작동하지 않습니다(pragma(shader_feature, multi_compile 및 변형)에서 오는 키워드는 다른 pragma에 영향을 미치지 않습니다.):
{
    #pragma shader_feature WIREFRAME_MODE_ON
 
    #ifdef WIREFRAME_MODE_ON
        #pragma geometry ForwardPassGeometry
    #endif
}

[IDE를 사용하여 .shader 및 .hlsl 작성]
Rider는 유니티에서 셰이더를 작성하기 위한 최고의 IDE입니다. Rider보다 더 나은 도구는 없을 것입니다.
이전에 Rider로 hlsl을 작성해 본 적이 없다면, 한 달 동안 무료로 시도해 볼 것을 강력히 권장합니다.
https://www.jetbrains.com/rider/

[Rider에서 hlsl 코드가 비활성화됨]  
#if #endif 섹션 내에서 일부 hlsl 코드가 비활성화되어 Rider의 "자동 완성" 및 "구문 강조 표시"가 활성화되지 않는 문제가 발생할 수 있습니다.
이 문제를 해결하려면 Rider 오른쪽 하단의 "Unity Shader Context picker in the status bar" UI를 사용하여 컨텍스트를 전환하세요.

For details, see this Rider document about "Unity Shader Context picker in the status bar":
https://github.com/JetBrains/resharper-unity/wiki/Switching-code-analysis-context-for-hlsl-cginc-files-in-Rider
*/
Shader"Sroka/SrokaURPEntityToon"
{
    Properties
    {
        [Header(High Level Setting)]
        [ToggleUI]_IsFace("Is Face? (face/eye/mouth)", Float) = 0
        
        [Header(Base Color)]
        [MainTexture]_BaseMap("Base Map", 2D) = "white" {}
        [HDR][MainColor]_BaseColor("Base Color", Color) = (1,1,1,1)
        
        [Header(SDF)]
        [Toggle(ENABLE_SDF_SHADOW)] _EnableSDFShadow ("SDF 그림자 사용", Float) = 1
        _SDFTexture("SDF Texture", 2D) = "white" {}
        _SDFLerp("lerp ", Range(0.0, 0.5)) = 0.2

        [Header(Alpha Clipping)]
        [Toggle(_UseAlphaClipping)]_UseAlphaClipping("Enable?", Float) = 0
        _Cutoff("    Cutoff", Range(0.0, 1.0)) = 0.5

        [Header(Emission)]
        [Toggle]_UseEmission("Enable?", Float) = 0
        [HDR] _EmissionColor("    Color", Color) = (0,0,0)
        _EmissionMulByBaseColor("    Mul Base Color", Range(0,1)) = 0
        [NoScaleOffset]_EmissionMap("    Emission Map", 2D) = "white" {}
        _EmissionMapChannelMask("        ChannelMask", Vector) = (1,1,1,0)

        [Header(Occlusion)]
        [Toggle]_UseOcclusion("Enable?", Float) = 0
        _OcclusionStrength("    Strength", Range(0.0, 1.0)) = 1.0
        [NoScaleOffset]_OcclusionMap("    OcclusionMap", 2D) = "white" {}
        _OcclusionMapChannelMask("        ChannelMask", Vector) = (1,0,0,0)
        _OcclusionRemapStart("        RemapStart", Range(0,1)) = 0
        _OcclusionRemapEnd("        RemapEnd", Range(0,1)) = 1

        [Header(Indirect Light)]
        _IndirectLightMinColor("최소 색상", Color) = (0.1,0.1,0.1,1) // 라이트 프로브가 베이크되지 않은 경우 완전히 검은색이 되는 것을 방지할 수 있음
        _IndirectLightMultiplier("배율", Range(0,1)) = 1

        [Header(Direct Light)]
        _DirectLightMultiplier("Brightness", Range(0,1)) = 1
        _CelShadeMidPoint("MidPoint", Range(-1,1)) = -0.5
        _CelShadeSoftness("Softness", Range(0,1)) = 0.05
        _MainLightIgnoreCelShade("Remove Shadow", Range(0,1)) = 0
        [Toggle]_UseSpec("Use Specular",Float) = 0
        _Smoothness("Smoothness", Range(0,1)) = 0.5
        _SpecColor("Specular Color", Color) = (1,1,1,1)
        
        [Header(Additional Light)]
        _AdditionalLightIgnoreCelShade("Remove Shadow", Range(0,1)) = 0.9
        _AdditionalLightIntensity("Light Intensity", Range(0,1)) = 0.25
        
        [Header(RimLight)]
        [Toggle(ENABLE_RIM_LIGHT)] _EnableRimLight ("림라이트 사용", Float) = 1
        _RimLightOffset ("RimLight Offset", Range(0, 0.01)) = 0.005
        _RimLightThreshold ("RimLight Threshold", Range(0.01, 1)) = 0.5
        _RimLightIntensity ("RimLight Intensity", Range(0, 10)) = 0.5
        _RimLightMask ("RimLight Mask", 2D) = "white" {}
        [HDR]_RimLightColor ("RimLight Color", Color) = (1, 1, 1, 1)
        
        
        [Header(CommonEffects)]
        _FresnelPower ("Fresnel Power", Range(0, 10)) = 1
        _FresnelColor ("Fresnel Color", Color) = (1,1,1,1)
        _FresnelValue ("Fresnel Value", Range(0, 1)) = 0
        
        
        [Header(Shadow Mapping)]
        _ReceiveShadowMappingAmount("Strength", Range(0,1)) = 0.65
        _ShadowMapColor("    Shadow Color", Color) = (1,0.825,0.78)
        _ReceiveShadowMappingPosOffset("    Depth Bias", Float) = 0

        [Header(Outline)]
        _OutlineWidth("Width", Range(0,4)) = 1
        _OutlineColor("Color", Color) = (0.5,0.5,0.5,1)

        [Header(Outline ZOffset)]
        _OutlineZOffset("ZOffset (View Space)", Range(0,1)) = 0.0001
        [NoScaleOffset]_OutlineZOffsetMaskTex("    Mask (black is apply ZOffset)", 2D) = "black" {}
        _OutlineZOffsetMaskRemapStart("    RemapStart", Range(0,1)) = 0
        _OutlineZOffsetMaskRemapEnd("    RemapEnd", Range(0,1)) = 1
    }
    
    CustomEditor "SrokaEntityShaderGUI"
    
    SubShader
    {
        Tags
        {
            // SRP는 Subshader에 새로운 "RenderPipeline" 태그를 도입했습니다. 이를 통해 여러 렌더 파이프라인에 
            // 맞는 셰이더를 생성할 수 있습니다. RenderPipeline 태그가 설정되지 않으면 모든 렌더 파이프라인과 
            // 일치합니다. SubShader가 URP에서만 실행되기를 원한다면, 태그를 "UniversalPipeline"으로 설정하세요.

            // 여기서 "UniversalPipeline" 태그가 필요한 이유는 이 셰이더가 URP에서만 실행되기를 원하기 때문입니다.
            // 그래픽 설정에서 Universal 렌더 파이프라인이 설정되지 않은 경우, 이 SubShader는 실패합니다.

            // Universal Render Pipeline과 Builtin-RP 모두에서 이 머티리얼이 작동하도록 하려면
            // 아래에 SubShader를 추가하거나 Standard built-in으로 대체할 수 있습니다.

            // 태그 값은 "UniversalPipeline"이고, "UniversalRenderPipeline"이 아닙니다. 주의하세요!
            "RenderPipeline" = "UniversalPipeline"

            // 혼란을 피하기 위한 명시적인 SubShader 태그
            "RenderType" = "Opaque"
            "IgnoreProjector" = "True"
            "UniversalMaterialType" = "ComplexLit"
            "Queue"="Geometry"
        }

        // LOD를 사용하여 이 SubShader가 사용되어야 하는지 제어할 수 있습니다.
        // LOD로 인해 이 SubShader를 사용할 수 없는 경우,
        // Unity는 다음 SubShader를 고려합니다.
        LOD 100

        // 모든 패스에서 중복된 hlsl 코드를 이 HLSLINCLUDE 섹션으로 추출할 수 있습니다. 중복 코드가 적을수록 오류도 적어집니다.
        HLSLINCLUDE
        // 모든 패스에 이 키워드가 필요합니다
        #pragma shader_feature_local_fragment _UseAlphaClipping
        
        ENDHLSL

        // [#0 패스 - ForwardLit]
        // Forward 전용 패스.
        // 지연 렌더링(deferred rendering)을 위한 불투명 forward 대체 역할도 합니다.
        // GI, 모든 조명, 그림자, 발광, 안개를 단일 패스에서 음영 처리합니다.
        // 기본 파이프라인의 forward 렌더러와 비교하여, URP forward 렌더러는
        // 다중 조명이 있는 장면을 더 적은 드로우 콜과 더 적은 오버드로우로 렌더링합니다.
        Pass
        {
            Name "ForwardLit"
            Tags
            {
                // "LightMode"는 UniversalRenderPipeline.cs에 설정된 "ShaderPassName"과 일치합니다.
                // SRPDefaultUnlit과 LightMode 태그가 없는 패스도 URP에 의해 렌더링됩니다.

                // "LightMode" 태그는 URP에서 발광 객체를 렌더링하기 위해 "UniversalForward"여야 합니다.
                "LightMode" = "UniversalForward"
            }

            // -------------------------------------
            // 렌더 상태 명령
            // - 혼란을 피하기 위한 명시적인 렌더 상태
            // - 필요한 경우 이러한 렌더 상태를 머티리얼 인스펙터에 노출할 수 있습니다(URP의 Lit.shader 참조)
            Blend One Zero
            ZWrite On
            Cull Off
            ZTest LEqual

            HLSLPROGRAM
            #pragma target 2.0

            // -------------------------------------
            // 셰이더 스테이지
            #pragma vertex VertexShaderWork
            #pragma fragment ShadeFinalColor

            // -------------------------------------
            // 머티리얼 키워드
            // (필요한 모든 shader_feature가 이미 공유 SubShader 레벨 HLSL 블록으로 추출되었습니다)

            // -------------------------------------
            // 유니버설 파이프라인 키워드
            // URP의 ComplexLit.shader에서 이 섹션을 항상 복사할 수 있습니다.
            // 커스텀 셰이더를 만들 때 대부분 이러한 #pragma multi_compile을 복사하여 붙여넣기 원할 것입니다.
            // 이러한 multi_compile 변형은 다음에 따라 빌드에서 제거됩니다:
            // 1) 빌드 시 GraphicsSettings에서 할당된 URP 에셋의 설정
            // 예를 들어, 모든 URP 에셋에서 AdditionalLights를 비활성화했다면 모든 _ADDITIONA_LIGHTS 변형은
            // 빌드에서 제거됩니다.
            // 2) 유효하지 않은 조합은 제거됩니다.
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _DBUFFER_MRT1 _DBUFFER_MRT2 _DBUFFER_MRT3
            #pragma multi_compile_fragment _ _LIGHT_LAYERS
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _FORWARD_PLUS
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"

            //Entity 코드
            #pragma shader_feature_local ENABLE_SDF_SHADOW
            #pragma shader_feature_local ENABLE_RIM_LIGHT
            // -------------------------------------
            // Unity 정의 키워드
            #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ DYNAMICLIGHTMAP_ON
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
            #pragma multi_compile_fog
            #pragma multi_compile_fragment _ DEBUG_DISPLAY

            //--------------------------------------
            // GPU 인스턴싱
            #pragma multi_compile_instancing
            #pragma instancing_options renderinglayer
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            //--------------------------------------
            // 정의
            // - 이 패스는 단순히 ForwardLitOnly 패스이므로, 특별한 #define이 필요하지 않음
            // (특별한 #define 없음)
            #define ToonShaderUseFresnel
            #define SROKA_ENTITY_SHADER 1
            // -------------------------------------
            // 포함 파일
            // - 모든 셰이더 로직은 이 .hlsl 안에 작성됨, #include를 작성하기 전에 모든 #define을 작성해야 함을 기억하세요
            #include "shaderLibrary/SimpleURPToonLitOutlineExample_Shared.hlsl"
            
            ENDHLSL
        }

        // [#1 패스 - 외곽선]
        // 위의 "ForwardLit" 패스와 동일하지만: 
        // - 버텍스 위치가 법선 방향을 기준으로 약간 바깥쪽으로 밀려남
        // - 또한 색상이 외곽선 색상으로 색조 변경됨
        // - Cull Front 대신 Cull Off 사용, 왜냐하면 Cull Front는 2-패스 외곽선 방식에서 필수사항이기 때문
        Pass
        {
            Name "Outline"
            Tags
            {
                // 중요: 어떤 사용자 정의 패스(예: 외곽선 패스)에도 이 라인을 작성하지 마세요! 
                // 그렇지 않으면 이 외곽선 패스(사용자 정의 패스)가 URP에 의해 렌더링되지 않습니다!
                //"LightMode" = "UniversalForwardOnly" 

                // [중요한 CPU 성능 참고사항]
                // 셰이더에 사용자 정의 패스를 추가해야 할 경우(예: 외곽선 패스, 평면 그림자 패스, 가려졌을 때 X레이 오버레이 패스...),
                // 다음 단계를 따르세요:
                // (1) 셰이더에 새 Pass{}를 추가
                // (2) 새 Pass의 Tags{} 내부에 "LightMode" = "YourCustomPassTag" 작성
                // (3) 렌더러에 새로운 사용자 정의 RendererFeature(C#) 추가
                // (4) cmd.DrawRenderers()를 ShaderPassName = "YourCustomPassTag"로 작성
                // (5) 올바르게 완료되면, URP는 셰이더의 새 Pass{}를 SRP-배칭 친화적인 방식으로 렌더링합니다(보통 1개의 큰 SRP 배치로)

                // 튜토리얼 목적상, 현재는 모든 것이 C# 없이 셰이더 파일만 있으므로, 이 외곽선 패스는 실제로 SRP-배칭 친화적이지 않습니다.
                // 많은 캐릭터가 있는 프로젝트에서 작업하는 경우, 반드시 위의 방법을 사용하여 외곽선 패스를 SRP-배칭 친화적으로 만드세요!
            }

            // -------------------------------------
            // 렌더 상태 명령
            // - Cull Front는 추가 패스 외곽선 방식에서 필수사항입니다
            Blend One Zero
            ZWrite On
            Cull Front
            ZTest LEqual

            HLSLPROGRAM
            #pragma target 2.0

            // -------------------------------------
            // 셰이더 스테이지
            #pragma vertex VertexShaderWork
            #pragma fragment ShadeFinalColor

            // -------------------------------------
            // 머티리얼 키워드
            // (필요한 모든 shader_feature가 이미 공유된 SubShader 레벨 HLSL 블록으로 추출되었습니다)

            // -------------------------------------
            // Universal Pipeline 키워드
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _DBUFFER_MRT1 _DBUFFER_MRT2 _DBUFFER_MRT3
            #pragma multi_compile_fragment _ _LIGHT_LAYERS
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _FORWARD_PLUS
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"


            // -------------------------------------
            // Unity 정의 키워드
            #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ DYNAMICLIGHTMAP_ON
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
            #pragma multi_compile_fog
            #pragma multi_compile_fragment _ DEBUG_DISPLAY

            //--------------------------------------
            // GPU 인스턴싱
            #pragma multi_compile_instancing
            #pragma instancing_options renderinglayer
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            //--------------------------------------
            // 정의
            // - 이것은 외곽선 패스이므로, "ToonShaderIsOutline"을 정의하여 VertexShaderWork()와 ShadeFinalColor() 모두에 외곽선 관련 코드를 삽입합니다
            #define ToonShaderIsOutline

            // -------------------------------------
            // 포함 파일
            // - 모든 셰이더 로직은 이 .hlsl 안에 작성됨, #include를 작성하기 전에 모든 #define을 작성해야 함을 기억하세요
            #include "shaderLibrary/SimpleURPToonLitOutlineExample_Shared.hlsl"
            ENDHLSL
        }

        // ShadowCaster pass. Used for rendering URP's shadowmaps
        Pass
        {
            Name "ShadowCaster"
            Tags
            {
                "LightMode" = "ShadowCaster"
            }

            // -------------------------------------
            // Render State Commands
            // - more explicit render state to avoid confusion
            ZWrite On // the only goal of this pass is to write depth!
            ZTest LEqual // early exit at Early-Z stage if possible            
            ColorMask 0 // we don't care about color, we just want to write depth in shadow maps, ColorMask 0 will save some write bandwidth
            Cull Off

            HLSLPROGRAM
            #pragma target 2.0

            // -------------------------------------
            // Shader Stages
            #pragma vertex VertexShaderWork
            #pragma fragment AlphaClipAndLODTest // we only need to do Clip(), no need shading

            // -------------------------------------
            // Material Keywords
            // - the only keywords we need in this pass = _UseAlphaClipping, which is already defined inside the SubShader level HLSLINCLUDE block
            // (so no need to write any extra shader_feature in this pass)

            //--------------------------------------
            // GPU Instancing
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            // -------------------------------------
            // Unity defined keywords
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE

            // This is used during shadow map generation to differentiate between directional and punctual light shadows, as they use different formulas to apply Normal Bias
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            //--------------------------------------
            // Defines
            // - because it is a ShadowCaster pass, define "ToonShaderApplyShadowBiasFix" to inject "remove shadow mapping artifact" code into VertexShaderWork()
            #define ToonShaderApplyShadowBiasFix

            // -------------------------------------
            // Includes
            // - all shader logic written inside this .hlsl, remember to write all #define BEFORE writing #include
            #include "shaderLibrary/SimpleURPToonLitOutlineExample_Shared.hlsl"
            ENDHLSL
        }

        // (X) No "GBuffer" Pass

        // DepthOnly pass. Used for rendering URP's offscreen depth prepass (you can search DepthOnlyPass.cs in URP package)
        // For example, when depth texture is on, we need to perform this offscreen depth prepass for this toon shader. 
        Pass
        {
            Name "DepthOnly"
            Tags
            {
                "LightMode" = "DepthOnly"
            }

            // -------------------------------------
            // Render State Commands
            // - more explicit render state to avoid confusion
            ZWrite On // the only goal of this pass is to write depth!
            ZTest LEqual // early exit at Early-Z stage if possible            
            ColorMask R // we don't care about RGB color, we just want to write depth, ColorMask R will save some write bandwidth
            Cull Off

            HLSLPROGRAM
            #pragma target 2.0

            // -------------------------------------
            // Shader Stages
            #pragma vertex VertexShaderWork
            #pragma fragment DepthOnlyFragment // we only need to do Clip(), no need color shading

            // -------------------------------------
            // Material Keywords
            // - the only keywords we need in this pass = _UseAlphaClipping, which is already defined inside the SubShader level HLSLINCLUDE block
            // (so no need to write any extra shader_feature in this pass)

            // -------------------------------------
            // Unity defined keywords
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE

            //--------------------------------------
            // GPU Instancing
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            //--------------------------------------
            // Defines
            // - because Outline area should write to depth also, define "ToonShaderIsOutline" to inject outline related code into VertexShaderWork()
            #define ToonShaderIsOutline

            // -------------------------------------
            // Includes
            // - all shader logic written inside this .hlsl, remember to write all #define BEFORE writing #include
            #include "shaderLibrary/SimpleURPToonLitOutlineExample_Shared.hlsl"
            ENDHLSL
        }

        // This pass is used when drawing to a _CameraNormalsTexture texture with the forward renderer or the depthNormal prepass with the deferred renderer.
        // URP can generate a normal texture _CameraNormalsTexture + _CameraDepthTexture together when requested,
        // if requested by a renderer feature(e.g. request by URP's SSAO). 
        Pass
        {
            Name "DepthNormalsOnly"
            Tags
            {
                "LightMode" = "DepthNormalsOnly"
            }

            // -------------------------------------
            // Render State Commands
            // - more explicit render state to avoid confusion
            ZWrite On // the only goal of this pass is to write depth!
            ZTest LEqual // early exit at Early-Z stage if possible            
            ColorMask RGBA // we want to draw normal as rgb color!
            Cull Off

            HLSLPROGRAM
            #pragma target 2.0

            // -------------------------------------
            // Shader Stages
            #pragma vertex VertexShaderWork
            #pragma fragment DepthNormalsFragment // we only need to do Clip() + normal as rgb color shading

            // -------------------------------------
            // Material Keywords
            // - the only keywords we need in this pass = _UseAlphaClipping, which is already defined inside the SubShader level HLSLINCLUDE block
            // (so no need to write any extra shader_feature in this pass)

            // -------------------------------------
            // Universal Pipeline keywords
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT // forward-only variant
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"

            // -------------------------------------
            // Unity defined keywords
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE

            //--------------------------------------
            // GPU Instancing
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            //--------------------------------------
            // Defines

            // -------------------------------------
            // Includes
            // - all shader logic written inside this .hlsl, remember to write all #define BEFORE writing #include
            #include "shaderLibrary/SimpleURPToonLitOutlineExample_Shared.hlsl"
            ENDHLSL
        }

        // (X) No "Meta" pass
        // (X) No "Universal2D" pass
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"

    // Custom editor is possible! We recommend checking out LWGUI(https://github.com/JasonMa0012/LWGUI)
    //CustomEditor "LWGUI.LWGUI"
}