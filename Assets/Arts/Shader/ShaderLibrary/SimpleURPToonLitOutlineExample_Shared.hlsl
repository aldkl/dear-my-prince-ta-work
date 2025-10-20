// 더 많은 정보는 여기를 방문하세요 -> https://github.com/ColinLeung-NiloCat/UnityURPToonLitShaderExample

// #pragma once는 거의 모든 .hlsl에서 사용하는 안전한 방어 코드입니다 (Unity2020 이상 필요),
// 이렇게 하면 .hlsl 사용자가 다중 포함 충돌 없이 언제 어디서든 이 .hlsl을 포함할 수 있습니다.
#pragma once

// SRP/URP 패키지에서는 더 이상 "UnityCG.cginc"가 없으므로:
// Universal Pipeline으로 셰이딩하려면 다음 두 개의 hlsl 파일을 포함하는 것으로 충분합니다. 모든 것이 이들 안에 포함되어 있습니다.
// Core.hlsl은 SRP 셰이더 라이브러리, 재질과 관련 없는 모든 상수 버퍼(오브젝트당, 카메라당, 프레임당)를 포함합니다.
// 또한 행렬/공간 변환 함수와 안개도 포함됩니다.
// Lighting.hlsl은 빛 함수/데이터를 추상화하는 빛 상수를 포함합니다. Light 구조체를 초기화하는 GetMainLight 및 GetLight 함수를 사용해야 합니다.
// Lighting.hlsl은 또한 GI, Light BDRF 함수를 포함합니다. 그리고 그림자도 포함합니다.

// Universal Render Pipeline 셰이더에 필요합니다.
// Unity 내장 셰이더 변수(조명 변수 제외)를 포함합니다.
// (https://docs.unity3d.com/Manual/SL-UnityShaderVariables.html
// 또한 많은 유틸리티 함수들도 포함합니다.
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

// lit 셰이더를 만드는 경우 이것을 포함하세요. 조명 셰이더 변수,
// 조명 및 그림자 함수를 포함합니다.
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/AmbientOcclusion.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DBuffer.hlsl"
// 재질 셰이더 변수는 SRP 또는 URP 셰이더 라이브러리에 정의되어 있지 않습니다.
// 이는 _BaseColor, _BaseMap, _BaseMap_ST 및 셰이더의 Properties 섹션의 모든 변수가
// 셰이더 자체에서 정의되어야 함을 의미합니다. UnityPerMaterial이라는 CBUFFER에 
// 이러한 모든 속성을 정의하면, SRP는 프레임 간에 재질 속성을 캐싱하여 
// 각 드로우콜의 비용을 크게 줄일 수 있습니다.
// 이 경우, URP의 LitInput.hlsl은 위에 정의된 재질 속성에 대한 CBUFFER를 포함하고 있지만,
// 이것은 ShaderLibrary의 일부가 아니라 URP Lit 셰이더에 특화된 것입니다.
// 따라서 LitInput.hlsl을 사용하지 않고, 모든 것을 직접 구현할 것입니다.
//#include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"

// 도움이 될 몇 가지 유틸리티 .hlsl 파일을 포함하겠습니다
#include "NiloOutlineUtil.hlsl"
#include "NiloZOffset.hlsl" 
#include "NiloInvLerpRemap.hlsl"


#ifdef TOON_SHADER_TRANSPARENT
    #define USE_DEPTH_TEST_OPTIMIZATION
#endif
// 참고:
// 접미사 OS는 객체 공간을 의미합니다 (예: positionOS = position object space)
// 접미사 WS는 월드 공간을 의미합니다 (예: positionWS = position world space)
// 접미사 VS는 뷰 공간을 의미합니다 (예: positionVS = position view space)
// 접미사 CS는 클립 공간을 의미합니다 (예: positionCS = position clip space)

// 모든 패스가 이 Attributes 구조체를 공유합니다 (Unity 앱에서 버텍스 셰이더로 필요한 데이터 정의)
struct Attributes
{
    float3 positionOS   : POSITION;
    half3 normalOS      : NORMAL;
    half4 tangentOS     : TANGENT;
    float2 uv           : TEXCOORD0;

    // GPU 인스턴싱 및 Single Pass 스테레오 렌더링(VR)을 지원하기 위해 다음 섹션을 추가합니다
    UNITY_VERTEX_INPUT_INSTANCE_ID      // PSSL이 아닌 경우, 다음과 같습니다 -> uint instanceID : SV_InstanceID;
};

// 모든 패스가 이 Varyings 구조체를 공유합니다 (버텍스 셰이더에서 프래그먼트 셰이더로 필요한 데이터 정의)
struct Varyings
{
    float2 uv                       : TEXCOORD0;
    float4 positionWSAndFogFactor   : TEXCOORD1;
    half3 normalWS                  : TEXCOORD2;
    float4 positionNDC              : TEXCOORD3;
    float3 positionVS               : TEXCOORD4;
    float4 screenPos                : TEXCOORD5;
    float3 tangentWS                : TEXCOORD6;
    float3 bitangentWS              : TEXCOORD7;
    float4 positionCS               : SV_POSITION;
    
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

///////////////////////////////////////////////////////////////////////////////////////
// CBUFFER 및 Uniforms
// (모든 패스의 모든 uniform을 이 단일 UnityPerMaterial CBUFFER 안에 넣어야 합니다! 그렇지 않으면 SRP 배칭이 불가능합니다!)
///////////////////////////////////////////////////////////////////////////////////////

// 모든 sampler2D는 CBUFFER 안에 넣을 필요가 없습니다
sampler2D _BaseMap; 
sampler2D _EmissionMap;
sampler2D _OcclusionMap;
sampler2D _OutlineZOffsetMaskTex;

Texture2D _SDFTexture;
Texture2D _RimLightMask;
Texture2D _NormalMap;
SamplerState sampler_SDFTexture;
SamplerState sampler_RimLightMask;
SamplerState sampler_NormalMap;


// SRP 배처 호환을 위해 모든 uniform(보통 .shader 파일의 properties{} 안에 있는 것들)을 이 CBUFFER 안에 넣으세요
// 참조 -> https://blogs.unity3d.com/2019/02/28/srp-batcher-speed-up-your-rendering/
CBUFFER_START(UnityPerMaterial)

    float3 _PlayerPos;
    // 높은 레벨 설정
    float   _IsFace;


    // 기본 색상
    float4  _BaseMap_ST;
    half4   _BaseColor;

    float    _SDFLerp;

    // 알파
    half    _Cutoff;
    half    _UseDither;
    half    _DitherMinDist;
    half    _DitherMaxDist;
    half    _UseDitherSlide;
    half    _DitherSlider;

    // 발광
    float   _UseEmission;
    half3   _EmissionColor;
    half    _EmissionMulByBaseColor;
    half3   _EmissionMapChannelMask;

    // 오클루전
    float   _UseOcclusion;
    half    _OcclusionStrength;
    half4   _OcclusionMapChannelMask;
    half    _OcclusionRemapStart;
    half    _OcclusionRemapEnd;

    //노말
    half    _NormalStrength;

    // 조명
    half3   _IndirectLightMinColor;
    half    _CelShadeMidPoint;
    half    _CelShadeSoftness;
    float   _AdditionalLightIntensity;
    half    _UseSpec;
    half    _Smoothness;
    half3   _SpecColor;

    // 그림자 매핑
    half    _ReceiveShadowMappingAmount;
    float   _ReceiveShadowMappingPosOffset;
    half3   _ShadowMapColor;

    //림라이트
    float _RimLightOffset;
    float _RimLightThreshold;
    half  _RimLightIntensity;
    half3 _RimLightColor;

    //효과들
    half  _FresnelPower;
    half  _FresnelValue;
    half3 _FresnelColor;

    // 아웃라인
    float   _OutlineWidth;
    half3   _OutlineColor;
    float   _OutlineZOffset;
    float   _OutlineZOffsetMaskRemapStart;
    float   _OutlineZOffsetMaskRemapEnd;

CBUFFER_END

// applyShadowBiasFixToHClipPos() 전용 특수 uniform, 이는 재질별 uniform이 아니므로 
// UnityPerMaterial CBUFFER 외부에 작성하는 것이 괜찮습니다
float3 _LightDirection;

struct ToonSurfaceData
{
    half3   albedo;
    half    alpha;
    half3   emission;
    half    occlusion;
};
struct ToonLightingData
{
    half3   normalWS;
    float3  positionWS;
    float4  positionCS;
    half3   viewDirectionWS;
    float4  shadowCoord;
    float2  uv;
    half shadowArea;
};

struct RimLightData
{
    half3   normalWS;
    float3  positionWS;
    float4  positionCS;
    float3  positionVS;
    float3  viewWS;
    float4  positionNDC;
    float2  uv;
    half rimShadowArea;
};

//디더링 패턴 행렬
static const float pattern[16] = {
    0 / 16.0,  8 / 16.0,  2 / 16.0, 10 / 16.0,
   12 / 16.0,  4 / 16.0, 14 / 16.0,  6 / 16.0,
    3 / 16.0, 11 / 16.0,  1 / 16.0,  9 / 16.0,
   15 / 16.0,  7 / 16.0, 13 / 16.0,  5 / 16.0
};

///////////////////////////////////////////////////////////////////////////////////////
// 버텍스 공유 함수
///////////////////////////////////////////////////////////////////////////////////////

float3 TransformPositionWSToOutlinePositionWS(float3 positionWS, float positionVS_Z, float3 normalWS)
{
    //TODO: 자신만의 방법으로 대체할 수 있습니다! 여기서는 튜토리얼을 위해 간단한 월드 공간 방법을 작성하겠습니다. 이것이 최선의 방법은 아닙니다!
    float outlineExpandAmount = _OutlineWidth * GetOutlineCameraFovAndDistanceFixMultiplier(positionVS_Z);

    #if defined(UNITY_STEREO_INSTANCING_ENABLED) || defined(UNITY_STEREO_MULTIVIEW_ENABLED) || defined(UNITY_STEREO_DOUBLE_WIDE_ENABLED)
    outlineExpandAmount *= 0.5;
    #endif
    
    return positionWS + normalWS * outlineExpandAmount; 
}

// "ToonShaderIsOutline"이 정의되지 않은 경우 = 일반 MVP 변환 수행
// "ToonShaderIsOutline"이 정의된 경우 = 일반 MVP 변환 + 법선 방향에 따라 버텍스를 약간 바깥쪽으로 밀어냄
Varyings VertexShaderWork(Attributes input)
{
    Varyings output;

    /////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
    // 유효하지 않은/폐기된 버텍스 이후, 이 부분을 가능한 빨리 수행하세요.
    // GPU 인스턴싱 및 Single Pass 스테레오 렌더링(VR)을 지원하기 위해 다음 섹션을 추가합니다
    /////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
    UNITY_SETUP_INSTANCE_ID(input);                 // OpenGL 및 PSSL에서는 다음으로 바뀝니다 -> UnitySetupInstanceID(input.instanceID);
    UNITY_TRANSFER_INSTANCE_ID(input, output);      // OpenGL 및 PSSL에서는 다음으로 바뀝니다 -> output.instanceID = input.instanceID;
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);  // OpenGL 및 PSSL에서는 다음으로 바뀝니다 -> output.stereoTargetEyeIndexAsRTArrayIdx = unity_StereoEyeIndex;
    
    // VertexPositionInputs는 여러 공간(월드, 뷰, 균질 클립 공간, ndc)에서의 위치를 포함합니다
    // Unity 컴파일러는 사용되지 않는 모든 참조를 제거합니다(예: 뷰 공간을 사용하지 않는 경우).
    // 따라서 이 구조체를 사용하면 추가 비용 없이 더 많은 유연성을 얻을 수 있습니다.
    VertexPositionInputs vertexInput = GetVertexPositionInputs(input.positionOS);

    // VertexPositionInputs와 유사하게, VertexNormalInputs는 월드 공간에서의 법선, 접선 및 종법선을 포함합니다.
    // 사용되지 않으면 제거됩니다.
    VertexNormalInputs vertexNormalInput = GetVertexNormalInputs(input.normalOS, input.tangentOS);

    float3 positionWS = vertexInput.positionWS;

#ifdef ToonShaderIsOutline
    positionWS = TransformPositionWSToOutlinePositionWS(vertexInput.positionWS, vertexInput.positionVS.z, vertexNormalInput.normalWS);
#endif

    // 버텍스별 안개 요소를 계산합니다.
    float fogFactor = ComputeFogFactor(vertexInput.positionCS.z);

    
    // TRANSFORM_TEX는 이전 셰이더 라이브러리와 동일합니다.
    output.uv = TRANSFORM_TEX(input.uv,_BaseMap);

    // positionWS(xyz) 및 안개(w)를 vector4로 패킹
    output.positionWSAndFogFactor = float4(positionWS, fogFactor);
    output.normalWS = vertexNormalInput.normalWS; // GetVertexNormalInputs(...)에 의해 이미 정규화됨

    // <-- 추가된 부분: TBN(접선/종법선)을 프래그먼트로 전달
    // vertexNormalInput이 tangentWS/bitangentWS를 제공하면 그대로 사용.
    // (만약 GetVertexNormalInputs가 tangent/bitangent를 제공하지 않으면
    //  TransformObjectToWorldDir + cross 로 계산하는 방식으로 대체해야 합니다.)
    output.tangentWS = vertexNormalInput.tangentWS;
    output.bitangentWS = vertexNormalInput.bitangentWS;
    
    
    float4 positionCS = TransformWorldToHClip(positionWS);
    output.positionCS = positionCS;
    
    output.positionNDC = vertexInput.positionNDC;
    output.positionVS = vertexInput.positionVS;

    output.screenPos = ComputeScreenPos(positionCS);
    
#ifdef ToonShaderIsOutline
    // [ZOffset 마스크 텍스처 읽기]
    // 래스터화 전에는 ddx 및 ddy를 알 수 없기 때문에 버텍스 셰이더에서 tex2D()를 사용할 수 없습니다,
    // 따라서 명시적 밉 레벨 0으로 tex2Dlod()를 사용합니다(명시적 밉 레벨 0을 매개변수 uv의 4번째 컴포넌트에 넣음)
    float outlineZOffsetMaskTexExplictMipLevel = 0;
    float outlineZOffsetMask = tex2Dlod(_OutlineZOffsetMaskTex, float4(input.uv,0,outlineZOffsetMaskTexExplictMipLevel)).r; // 흑백 텍스처라고 가정합니다

    // [ZOffset 텍스처 값 리매핑]
    // 일반적으로 아웃라인 마스크 텍스처는 이 형식(검은색 = 아웃라인 숨김)을 사용하므로,
    // 텍스처 읽기 값을 뒤집어 기본 검은 영역 = ZOffset 적용하도록 합니다
    outlineZOffsetMask = 1-outlineZOffsetMask;
    outlineZOffsetMask = invLerpClamp(_OutlineZOffsetMaskRemapStart,_OutlineZOffsetMaskRemapEnd,outlineZOffsetMask);// 사용자가 값을 뒤집거나 리매핑할 수 있도록 허용

    // [ZOffset 적용, 리매핑된 값을 ZOffset 마스크로 사용]
    output.positionCS = NiloGetNewClipPosWithZOffset(output.positionCS, _OutlineZOffset * outlineZOffsetMask + 0.03 * _IsFace);
#endif

    // ShadowCaster 패스는 positionCS에 특별한 처리가 필요합니다. 그렇지 않으면 그림자 아티팩트가 나타납니다
    //--------------------------------------------------------------------------------------
#ifdef ToonShaderApplyShadowBiasFix
    // URP/Shaders/ShadowCasterPass.hlsl의 GetShadowPositionHClip() 참조
    // https://github.com/Unity-Technologies/Graphics/blob/master/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl
    positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, output.normalWS, _LightDirection));

    #if UNITY_REVERSED_Z
    positionCS.z = min(positionCS.z, positionCS.w * UNITY_NEAR_CLIP_VALUE);
    #else
    positionCS.z = max(positionCS.z, positionCS.w * UNITY_NEAR_CLIP_VALUE);
    #endif
    output.positionCS = positionCS;
#endif
    //--------------------------------------------------------------------------------------

    
    return output;
}
#ifdef USE_DEPTH_TEST_OPTIMIZATION

struct DepthTestData
{
    float deviceDepth;
    float sceneDepth;
    bool isVisible;
};

DepthTestData InitializeDepthTestData(Varyings input)
{
    DepthTestData depthData;
    
    // 현재 프래그먼트의 깊이값
    depthData.deviceDepth = input.positionCS.z / input.positionCS.w;
    
    // 스크린 UV 계산
    float2 screenUV = input.screenPos.xy / input.screenPos.w;
    
    // 씬 깊이 샘플링
    #if UNITY_REVERSED_Z
    depthData.sceneDepth = SampleSceneDepth(screenUV);
    #else
    depthData.sceneDepth = lerp(UNITY_NEAR_CLIP_VALUE, 1, SampleSceneDepth(screenUV));
    #endif
    
    // 가시성 판단
    const float DEPTH_EPSILON = 0.01;
    #if UNITY_REVERSED_Z
    depthData.isVisible = depthData.deviceDepth >= (depthData.sceneDepth - DEPTH_EPSILON);
    #else
    depthData.isVisible = depthData.deviceDepth <= (depthData.sceneDepth + DEPTH_EPSILON);
    #endif
    
    return depthData;
}

void PerformEarlyDepthTest(DepthTestData depthData)
{
    if (!depthData.isVisible)
    {
        discard;
    }
}

#endif



/*void DitherOut(Varyings input)//TODO: 이거 나중에 디더링 쉐이더 로 따로 파서 작업 할 것.
{// 이게 원래 디더링
    
    // w로 나눠서 스크린 스페이스에서의 위치를 구함
    float2 viewPortPos = input.screenPos.xy / input.screenPos.w;
    // 0~1의 위치 값에서 실제 픽셀의 위치로 변환
    float2 screenPosInPixel = viewPortPos.xy * _ScreenParams.xy;

    // 오브젝트의 월드 포지션을 구한다
    //float4 worldPosition = mul(GetObjectToWorldMatrix(), float4(0, 0, 0, 1));
    
    float4 worldPosition = float4(input.positionWSAndFogFactor.xyz, 1.0f);
    // 카메라와의 거리를 구한다
    float distCamToObj = distance(worldPosition, _WorldSpaceCameraPos);

    float distZ = abs(worldPosition.z - _WorldSpaceCameraPos.z);
    // 오브젝트와 카메라의 거리를 [0,1]로 매핑한다
    float remapDist = saturate((distCamToObj - _DitherMinDist) / (_DitherMaxDist - _DitherMinDist));

    remapDist = _UseDitherSlide ? _DitherSlider : remapDist;
    
    // 디더링 패턴은 4x4행렬이므로, 스크린의 픽셀 위치를 4로 나눈 나머지로 대응시킨다
    // (단 실제 디더링 패턴 데이터는 1차원 행렬이므로 X좌표의 나머지에는 4를 곱해서 2차원 배열처럼 값을 취득한다)
    uint index = (uint(screenPosInPixel.x) % 4) * 4 + uint(screenPosInPixel.y) % 4;
    float ditherOut = 1.0f - pattern[index];
    
    // clip(_DitherLevel - ditherOut);
    
    clip(remapDist - ditherOut * _UseDither);
}*/



/*void DitherOut(Varyings input)
{//수정 했던거
    // w로 나눠서 스크린 스페이스에서의 위치를 구함
    float2 viewPortPos = input.screenPos.xy / input.screenPos.w;
    // 0~1의 위치 값에서 실제 픽셀의 위치로 변환
    float2 screenPosInPixel = viewPortPos.xy * _ScreenParams.xy;

    // 오브젝트의 월드 포지션을 구한다
    float4 worldPosition = mul(GetObjectToWorldMatrix(), float4(0, 0, 0, 1));
    // 카메라와의 거리를 구한다
    float distCamToObj = distance(worldPosition, _WorldSpaceCameraPos);

    // 오브젝트와 카메라의 거리를 [0,1]로 매핑한다
    float remapDist = saturate((distCamToObj - _DitherMinDist) / (_DitherMaxDist - _DitherMinDist));

    // 디더링 패턴은 4x4행렬이므로, 스크린의 픽셀 위치를 4로 나눈 나머지로 대응시킨다
    // (단 실제 디더링 패턴 데이터는 1차원 행렬이므로 X좌표의 나머지에는 4를 곱해서 2차원 배열처럼 값을 취득한다)
    uint index = (uint(screenPosInPixel.x) % 4) * 4 + uint(screenPosInPixel.y) % 4;
    float ditherOut = 1.0f - pattern[index];
    
    // clip(_DitherLevel - ditherOut);
    
    clip(remapDist - ditherOut);
    
}*/


/*void DitherOut(Varyings input)
{
    // 스크린 픽셀 좌표
    float2 viewPortPos = input.screenPos.xy / input.screenPos.w;
    float2 screenPosInPixel = viewPortPos * _ScreenParams.xy;

    // 월드 좌표 → 뷰 스페이스 좌표
    float3 viewPos = mul(UNITY_MATRIX_V, float4(input.positionWSAndFogFactor.xyz, 1.0)).xyz;
    
    float2 posInPlane = viewPos.xy;
    float dist = length(posInPlane);

    // 거리값을 [0,1]로 매핑
    float remapDist = saturate((dist - _DitherMinDist) / (_DitherMaxDist - _DitherMinDist));

    // 디더링 패턴 인덱스
    uint index = (uint(screenPosInPixel.x) % 4) * 4 + uint(screenPosInPixel.y) % 4;
    float ditherOut = 1.0f - pattern[index];

    // 디더링 적용
    clip(remapDist - ditherOut * _UseDither);
}*/
void DitherOut(Varyings input)
{
    // 스크린 픽셀 좌표
    float2 viewPortPos = input.screenPos.xy / input.screenPos.w;
    float2 screenPosInPixel = viewPortPos * _ScreenParams.xy;

    // 픽셀의 월드 좌표
    float3 worldPos = input.positionWSAndFogFactor.xyz;

    // 플레이어 위치와 픽셀 위치 간의 XZ 평면 거리
    float2 playerXZ = _PlayerPos.xz;
    float2 objXZ    = worldPos.xz;
    float distXZ    = distance(objXZ, playerXZ);

    // 거리값을 [0,1]로 매핑
    float remapDist = saturate((distXZ - _DitherMinDist) / (_DitherMaxDist - _DitherMinDist));

    // 슬라이더를 사용할 경우 remapDist 대체
    remapDist = _UseDitherSlide ? _DitherSlider : remapDist;

    // 디더링 패턴 인덱스
    uint index = (uint(screenPosInPixel.x) % 4) * 4 + uint(screenPosInPixel.y) % 4;
    float ditherOut = 1.0f - pattern[index];

    // 디더링 적용
    clip(remapDist - ditherOut * _UseDither);
}


///////////////////////////////////////////////////////////////////////////////////////
// 프래그먼트 공유 함수 (1단계: 조명 계산을 위한 데이터 구조체 준비)
///////////////////////////////////////////////////////////////////////////////////////
half4 GetFinalBaseColor(Varyings input)
{
    return tex2D(_BaseMap, input.uv) * _BaseColor;
}
half3 GetFinalEmissionColor(Varyings input)
{
    half3 result = 0;
    if(_UseEmission)
    {
        result = tex2D(_EmissionMap, input.uv).rgb * _EmissionMapChannelMask * _EmissionColor.rgb;
    }

    return result;
}
half GetFinalOcculsion(Varyings input)
{
    half result = 1;
    if(_UseOcclusion)
    {
        half4 texValue = tex2D(_OcclusionMap, input.uv);
        half occlusionValue = dot(texValue, _OcclusionMapChannelMask);
        occlusionValue = lerp(1, occlusionValue, _OcclusionStrength);
        occlusionValue = invLerpClamp(_OcclusionRemapStart, _OcclusionRemapEnd, occlusionValue);
        result = occlusionValue;
    }
    #if defined(_SCREEN_SPACE_OCCLUSION)
    float2 ssuv = GetNormalizedScreenSpaceUV(input.positionCS.xy);
    half ssao = SAMPLE_TEXTURE2D_X(_ScreenSpaceOcclusionTexture,
                                   sampler_ScreenSpaceOcclusionTexture, ssuv).r;
    result *= ssao;
    #endif
    return result;
}
void DoClipTestToTargetAlphaValue(half alpha) 
{
    
    clip(alpha - _Cutoff);
}
ToonSurfaceData InitializeSurfaceData(Varyings input)
{
    ToonSurfaceData output;

    // 알베도 & 알파
    float4 baseColorFinal = GetFinalBaseColor(input);
    output.albedo = baseColorFinal.rgb;
    output.alpha = baseColorFinal.a;
    DoClipTestToTargetAlphaValue(output.alpha);// 가능하면 빠른 종료

    // 발광
    output.emission = GetFinalEmissionColor(input);

    // 오클루전
    output.occlusion = GetFinalOcculsion(input);

    return output;
}
ToonLightingData InitializeLightingData(Varyings input)
{
    ToonLightingData lightingData;
    lightingData.positionWS = input.positionWSAndFogFactor.xyz;
    lightingData.positionCS = input.positionCS;
    lightingData.viewDirectionWS = SafeNormalize(GetCameraPositionWS() - lightingData.positionWS);  
    lightingData.shadowArea = 0;
    lightingData.uv = input.uv;
    //기존 노말 주석
    //lightingData.normalWS = normalize(input.normalWS); // 보간된 법선은 단위 벡터가 아니므로 정규화해야 합니다
    // ===== NormalMap 샘플링 추가 =====
    float3 tangentNormal = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, input.uv));
    tangentNormal = normalize(lerp(float3(0,0,1), tangentNormal, _NormalStrength));

    // input.tangentWS, input.bitangentWS, input.normalWS 필요
    float3x3 TBN = float3x3(normalize(input.tangentWS),
                            normalize(input.bitangentWS),
                            normalize(input.normalWS));

    lightingData.normalWS = normalize(mul(tangentNormal, TBN));
    // =================================

    
    return lightingData;
}

RimLightData InitializeRimLightData(Varyings input)
{
    RimLightData rimLightData;
    rimLightData.positionWS = input.positionWSAndFogFactor.xyz;
    rimLightData.positionCS = input.positionCS;
    rimLightData.positionVS = input.positionVS;
    rimLightData.positionNDC = input.positionNDC;
    rimLightData.normalWS = normalize(input.normalWS);
    rimLightData.uv = input.uv;
    rimLightData.rimShadowArea = 1;
    // View
    rimLightData.viewWS = GetWorldSpaceNormalizeViewDir(rimLightData.positionWS);
    return rimLightData;
    
}

///////////////////////////////////////////////////////////////////////////////////////
// 프래그먼트 공유 함수 (2단계: 조명 계산 및 최종 색상)
///////////////////////////////////////////////////////////////////////////////////////

// 모든 조명 방정식은 이 .hlsl 안에 작성되어 있습니다.
// 이 .hlsl을 편집하는 것만으로도 대부분의 시각적 결과를 제어할 수 있습니다.
#include "SimpleURPToonLitOutlineExample_LightingEquation.hlsl"

// 이 함수는 조명 로직을 포함하지 않으며, 단지 조명 결과 데이터를 전달할 뿐입니다
// 이 함수에서 수행하는 작업은 "그림자 매핑 깊이 테스트 positionWS 오프셋 수행"입니다
half3 ShadeAllLights(ToonSurfaceData surfaceData, ToonLightingData lightingData, RimLightData rimlightData)
{
    // 간접 조명
    half3 indirectResult = ShadeGI(surfaceData, lightingData);

    //////////////////////////////////////////////////////////////////////////////////
    // Light 구조체는 빛 셰이더 변수를 추상화하기 위해 URP에서 제공합니다.
    // 다음을 포함합니다:
    // - 방향
    // - 색상
    // - 거리 감쇠
    // - 그림자 감쇠
    //
    // URP는 빛과 플랫폼에 따라 다른 셰이딩 접근 방식을 취합니다.
    // 셰이더에서 빛 셰이더 변수를 직접 참조해서는 안 되며, 대신
    // -GetMainLight()
    // -GetLight()
    // 함수를 사용하여 이 Light 구조체를 채워야 합니다.
    //////////////////////////////////////////////////////////////////////////////////

    //==============================================================================================
    // 주 광원은 가장 밝은 방향성 광원입니다.
    // 광원 루프 외부에서 셰이딩되며 특정 변수 집합과 셰이딩 경로가 있어
    // 단일 방향성 광원만 있는 경우 가능한 빠르게 처리할 수 있습니다.
    // 선택적으로 shadowCoord를 전달할 수 있습니다. 그렇게 하면 shadowAttenuation이 계산됩니다.

    // 그림자
    //half4 shadowCoord = TransformWorldToShadowCoord(lightingData.positionWS);
    
    Light mainLight = GetMainLight();

    
    
    float3 shadowTestPosWS = lightingData.positionWS + mainLight.direction * (_ReceiveShadowMappingPosOffset + _IsFace);
    half4 shadowCoord = TransformWorldToShadowCoord(shadowTestPosWS);
    mainLight.shadowAttenuation = MainLightRealtimeShadow(shadowCoord);

    float3 lightCoord = mul(_MainLightWorldToLight, float4(lightingData.positionWS, 1.0)).xyz;
    float2 cookieUV   = lightCoord.xy * 0.5 + 0.5;   // -1~1 → 0~1 변환
    float cookie      = SAMPLE_TEXTURE2D(_MainLightCookieTexture, sampler_MainLightCookieTexture, cookieUV).r;

    mainLight.color.rgb *= cookie;
    
    /*#ifdef _MAIN_LIGHT_SHADOWS
    // 이 변경 사항으로 인해 이제 프래그먼트 셰이더에서 그림자 좌표를 계산합니다
    // https://forum.unity.com/threads/shadow-cascades-weird-since-7-2-0.828453/#post-5516425

    // _ReceiveShadowMappingPosOffset은 그림자 비교 위치의 오프셋을 제어합니다.
    // 보통 얼굴과 같은 그림자에 민감한 영역의 보기 싫은 셀프 섀도우를 숨기기 위해 사용합니다
    shadowCoord = TransformWorldToShadowCoord(shadowTestPosWS);
    mainLight.shadowAttenuation = MainLightRealtimeShadow(shadowCoord);
#endif*/

    // 주 광원
    half3 mainLightResult = ShadeSingleLight(surfaceData, lightingData, mainLight, false);

    half3 RimlightResult = LightDirectionShadeRimLight(surfaceData, rimlightData, mainLight);


    #ifdef ToonShaderUseFresnel
    half3 fresnelResult = CalculateFresnel(rimlightData.normalWS, rimlightData.viewWS, _FresnelPower) * _FresnelColor * _FresnelValue;


    
    RimlightResult += fresnelResult;
    #endif
    //==============================================================================================
    // 모든 추가 광원

    half3 additionalLightSumResult = 0;

#ifdef _ADDITIONAL_LIGHTS
    // 렌더링되는 객체에 영향을 미치는 빛의 양을 반환합니다.
    // 이러한 빛은 URP의 포워드 렌더러에서 객체별로 컬링됩니다.
    InputData inputData = (InputData) 0;
    inputData.positionWS = lightingData.positionWS;
    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(lightingData.positionCS.xy);
    uint additionalLightsCount = GetAdditionalLightsCount();
    LIGHT_LOOP_BEGIN(additionalLightsCount)
        int perObjectLightIndex = lightIndex;
        Light light = GetAdditionalPerObjectLight(perObjectLightIndex, lightingData.positionWS); // 조명에는 원래 positionWS를 사용
        light.shadowAttenuation = AdditionalLightRealtimeShadow(perObjectLightIndex, shadowTestPosWS); // 그림자 테스트에는 오프셋된 positionWS를 사용

        additionalLightSumResult += ShadeSingleLight(surfaceData, lightingData, light, true);
    LIGHT_LOOP_END
#endif
    //==============================================================================================

    // 발광
    half3 emissionResult = ShadeEmission(surfaceData, lightingData);


    half3 results = CompositeAllLightResults(indirectResult, mainLightResult, additionalLightSumResult, emissionResult, RimlightResult, surfaceData, lightingData);

    
    return results;
}

half3 ConvertSurfaceColorToOutlineColor(half3 originalSurfaceColor)
{
    return originalSurfaceColor * _OutlineColor;
}
half3 ApplyFog(half3 color, Varyings input)
{
    half fogFactor = input.positionWSAndFogFactor.w;
    // 픽셀 색상과 안개 색상을 혼합합니다. 선택적으로 MixFogColor를 사용하여
    // 안개 색상을 사용자 지정 색상으로 재정의할 수 있습니다.
    color = MixFog(color, fogFactor);

    return color;  
}




// .shader 파일만이 다음을 통해 이 함수를 호출합니다
// #pragma fragment ShadeFinalColor
half4 ShadeFinalColor(Varyings input) : SV_TARGET
{
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    
    
    #ifdef USE_DEPTH_TEST_OPTIMIZATION
    // 깊이 테스트 수행 - 보이지 않는 픽셀은 조기 제거
    DepthTestData depthData = InitializeDepthTestData(input);
    PerformEarlyDepthTest(depthData);
    #endif
    
    // 기존 표면 데이터 초기화
    ToonSurfaceData surfaceData = InitializeSurfaceData(input);
    ToonLightingData lightingData = InitializeLightingData(input);
    RimLightData rimlightData = InitializeRimLightData(input);


    // 모든 조명 계산 적용
    half3 color = ShadeAllLights(surfaceData, lightingData, rimlightData);
    
    
    
    #ifdef ToonShaderIsOutline
    color = ConvertSurfaceColorToOutlineColor(color);
    #endif

    color = ApplyFog(color, input);

    DitherOut(input);
    
    return half4(color, surfaceData.alpha);
}

//////////////////////////////////////////////////////////////////////////////////////////
// 프래그먼트 공유 함수 (ShadowCaster, DepthOnly, DepthNormalsOnly 패스만 사용)
//////////////////////////////////////////////////////////////////////////////////////////

// ShadowCasterPass.hlsl의 복사 및 편집
void AlphaClipAndLODTest(Varyings input)
{
    DoClipTestToTargetAlphaValue(GetFinalBaseColor(input).a);

    #ifdef LOD_FADE_CROSSFADE
    LODFadeCrossFade(input.positionCS);
    #endif
}

// DepthOnlyPass.hlsl의 복사 및 편집
half DepthOnlyFragment(Varyings input) : SV_TARGET
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

    return input.positionCS.z;
}
// LitDepthNormalsPass.hlsl의 복사 및 편집
void DepthNormalsFragment(
    Varyings input
    , out half4 outNormalWS : SV_Target0
#ifdef _WRITE_RENDERING_LAYERS
    , out float4 outRenderingLayers : SV_Target1
#endif
)
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

    AlphaClipAndLODTest(input);

    #if defined(_GBUFFER_NORMALS_OCT)
        float3 normalWS = normalize(input.normalWS);
        float2 octNormalWS = PackNormalOctQuadEncode(normalWS);           // [-1, +1] 사이의 값, 일부 플랫폼에서는 fp32를 사용해야 함
        float2 remappedOctNormalWS = saturate(octNormalWS * 0.5 + 0.5);   // [0, 1] 사이의 값
        half3 packedNormalWS = PackFloat2To888(remappedOctNormalWS);      // [0, 1] 사이의 값
        outNormalWS = half4(packedNormalWS, 0.0);
    #else
        float2 uv = input.uv;
        #if defined(_PARALLAXMAP)
            #if defined(REQUIRES_TANGENT_SPACE_VIEW_DIR_INTERPOLATOR)
                half3 viewDirTS = input.viewDirTS;
            #else
                half3 viewDirTS = GetViewDirectionTangentSpace(input.tangentWS, input.normalWS, input.viewDirWS);
            #endif
            ApplyPerPixelDisplacement(viewDirTS, uv);
        #endif

        #if defined(_NORMALMAP) || defined(_DETAIL)
            float sgn = input.tangentWS.w;      // +1 또는 -1이어야 함
            float3 bitangent = sgn * cross(input.normalWS.xyz, input.tangentWS.xyz);
            float3 normalTS = SampleNormal(uv, TEXTURE2D_ARGS(_BumpMap, sampler_BumpMap), _BumpScale);

            #if defined(_DETAIL)
                half detailMask = SAMPLE_TEXTURE2D(_DetailMask, sampler_DetailMask, uv).a;
                float2 detailUv = uv * _DetailAlbedoMap_ST.xy + _DetailAlbedoMap_ST.zw;
                normalTS = ApplyDetailNormal(detailUv, normalTS, detailMask);
            #endif

            float3 normalWS = TransformTangentToWorld(normalTS, half3x3(input.tangentWS.xyz, bitangent.xyz, input.normalWS.xyz));
        #else
            float3 normalWS = input.normalWS;
        #endif

        outNormalWS = half4(NormalizeNormalPerPixel(normalWS), 0.0);
    #endif

    #ifdef _WRITE_RENDERING_LAYERS
        uint renderingLayers = GetMeshRenderingLayer();
        outRenderingLayers = float4(EncodeMeshRenderingLayer(renderingLayers), 0, 0, 0);
    #endif
}