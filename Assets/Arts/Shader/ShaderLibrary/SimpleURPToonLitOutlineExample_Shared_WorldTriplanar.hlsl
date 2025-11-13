// [WorldTriplanar Variant]
// 이 버전은 월드 좌표 기반 트라이플래너 텍스처링과
// 하단 페이드(_UseWorldTriplanar 등)를 추가했습니다.


#pragma once

// SRP/URP 기본 include들
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/AmbientOcclusion.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DBuffer.hlsl"

#include "NiloOutlineUtil.hlsl"
#include "NiloZOffset.hlsl"
#include "NiloInvLerpRemap.hlsl"
// ===== Attributes / Varyings =====
// 원본과 동일: SrokaURPToon.shader가 쓰는 레이아웃 유지

struct Attributes
{
    float3 positionOS : POSITION;
    half3  normalOS   : NORMAL;
    half4  tangentOS  : TANGENT;
    float2 uv         : TEXCOORD0;

    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings
{
    float2 uv                              : TEXCOORD0;
    float4 positionWSAndFogFactor          : TEXCOORD1; // xyz = world pos, w = fog
    half3  normalWS                        : TEXCOORD2;
    float4 positionNDC                     : TEXCOORD3;
    float3 positionVS                      : TEXCOORD4;
    float4 screenPos                       : TEXCOORD5;
    float3 tangentWS                       : TEXCOORD6;
    float3 bitangentWS                     : TEXCOORD7;
    float4 positionCS                      : SV_POSITION;

    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

// ===== 샘플러 / 텍스처들 =====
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

// ============================================================
// CBUFFER : UnityPerMaterial
// SRP Batcher 호환 때문에 per-material uniforms 전부 여기 있어야 함
// (원본 CBUFFER에 월드 트라이플래너용 필드만 추가했다)
CBUFFER_START(UnityPerMaterial)
    float3 _PlayerPos;

    // 상위 레벨 설정
    float _IsFace;

    // 기본 색
    float4 _BaseMap_ST;
    half4  _BaseColor;

    // 월드 공간 타일링 스케일 (값이 클수록 더 촘촘하게 반복)
    float _WorldTiling;
    half _WorldOffsetY;
    half _WorldOffsetZ;
    // 축별(blend) 샤프니스. 높을수록 면 전환이 딱딱해짐
    half _TriplanarBlendSharpness;
    // 하단 페이드(예: 물이나 어두운 톤) 컨트롤
    half _BottomFadeHeight;
    half _BottomFadeRange;
    half4 _BottomColor;
    // --------------------------------------------------

    float _SDFLerp;

    // 알파 / 디더
    half _Cutoff;
    half _UseDither;
    half _DitherMinDist;
    half _DitherMaxDist;
    half _UseDitherSlide;
    half _DitherSlider;

    // 발광
    float _UseEmission;
    half3 _EmissionColor;
    half  _EmissionMulByBaseColor;
    half3 _EmissionMapChannelMask;

    // 오클루전
    float _UseOcclusion;
    half  _OcclusionStrength;
    half4 _OcclusionMapChannelMask;
    half  _OcclusionRemapStart;
    half  _OcclusionRemapEnd;

    // 노말
    half  _NormalStrength;

    // 간접광
    half3 _IndirectLightMinColor;
    half  _IndirectLightMultiplier;

    // 직접광 / 셀 셰이딩
    half  _DirectLightMultiplier;
    half  _CelShadeMidPoint;
    half  _CelShadeSoftness;
    half  _MainLightIgnoreCelShade;

    // 스펙
    half  _UseSpec;
    half  _Smoothness;
    half3 _SpecColor;

    // 추가광
    half  _AdditionalLightIgnoreCelShade;
    half  _AdditionalLightIntensity;

    // 그림자 매핑
    half3 _ShadowMapColor;
    half  _ReceiveShadowMappingAmount;
    float _ReceiveShadowMappingPosOffset;

    // 림라이트 / 림 섀도우
    float _RimLightOffset;
    float _RimLightThreshold;
    half  _RimLightIntensity;
    half3 _RimLightColor;

    // 프레넬 등 효과
    half  _FresnelPower;
    half  _FresnelValue;
    half3 _FresnelColor;

    // 아웃라인
    float _OutlineWidth;
    half3 _OutlineColor;

    // 아웃라인 ZOffset
    float _OutlineZOffset;
    float _OutlineZOffsetMaskRemapStart;
    float _OutlineZOffsetMaskRemapEnd;
CBUFFER_END

// applyShadowBiasFixToHClipPos() 용 전역(재질 아님)
float3 _LightDirection;

// ===== 셰이딩용 데이터 구조 =====
struct ToonSurfaceData
{
    half3 albedo;
    half  alpha;
    half3 emission;
    half  occlusion;
};

struct ToonLightingData
{
    half3 normalWS;
    float3 positionWS;
    float4 positionCS;
    half3 viewDirectionWS;
    float4 shadowCoord;
    float2 uv;
    half  shadowArea;
};

struct RimLightData
{
    half3 normalWS;
    float3 positionWS;
    float4 positionCS;
    float3 positionVS;
    float3 viewWS;
    float4 positionNDC;
    float2 uv;
    half   rimShadowArea;
};

// 4x4 디더 패턴
static const float pattern[16] = {
    0/16.0,  8/16.0,  2/16.0, 10/16.0,
    12/16.0, 4/16.0, 14/16.0, 6/16.0,
    3/16.0, 11/16.0, 1/16.0,  9/16.0,
    15/16.0,7/16.0, 13/16.0, 5/16.0
};

// ======================================================================
// 버텍스 공통 함수들
// (원본 VertexShaderWork 유지, outline/ShadowCaster에서 #define으로 동작 갈라짐)
// ======================================================================


float3 TransformPositionWSToOutlinePositionWS(float3 positionWS, float positionVS_Z, float3 normalWS)
{
    //TODO: 자신만의 방법으로 대체할 수 있습니다! 여기서는 튜토리얼을 위해 간단한 월드 공간 방법을 작성하겠습니다. 이것이 최선의 방법은 아닙니다!
    float outlineExpandAmount = _OutlineWidth * GetOutlineCameraFovAndDistanceFixMultiplier(positionVS_Z);

    #if defined(UNITY_STEREO_INSTANCING_ENABLED) || defined(UNITY_STEREO_MULTIVIEW_ENABLED) || defined(UNITY_STEREO_DOUBLE_WIDE_ENABLED)
    outlineExpandAmount *= 0.5;
    #endif

    return positionWS + normalWS * outlineExpandAmount;
}

Varyings VertexShaderWork(Attributes input)
{
    Varyings output;

    /////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
    // 유효하지 않은/폐기된 버텍스 이후, 이 부분을 가능한 빨리 수행하세요.
    // GPU 인스턴싱 및 Single Pass 스테레오 렌더링(VR)을 지원하기 위해 다음 섹션을 추가합니다
    /////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
    UNITY_SETUP_INSTANCE_ID(input); // OpenGL 및 PSSL에서는 다음으로 바뀝니다 -> UnitySetupInstanceID(input.instanceID);
    UNITY_TRANSFER_INSTANCE_ID(input, output); // OpenGL 및 PSSL에서는 다음으로 바뀝니다 -> output.instanceID = input.instanceID;
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
    // OpenGL 및 PSSL에서는 다음으로 바뀝니다 -> output.stereoTargetEyeIndexAsRTArrayIdx = unity_StereoEyeIndex;

    // VertexPositionInputs는 여러 공간(월드, 뷰, 균질 클립 공간, ndc)에서의 위치를 포함합니다
    // Unity 컴파일러는 사용되지 않는 모든 참조를 제거합니다(예: 뷰 공간을 사용하지 않는 경우).
    // 따라서 이 구조체를 사용하면 추가 비용 없이 더 많은 유연성을 얻을 수 있습니다.
    VertexPositionInputs vertexInput = GetVertexPositionInputs(input.positionOS);

    // VertexPositionInputs와 유사하게, VertexNormalInputs는 월드 공간에서의 법선, 접선 및 종법선을 포함합니다.
    // 사용되지 않으면 제거됩니다.
    VertexNormalInputs vertexNormalInput = GetVertexNormalInputs(input.normalOS, input.tangentOS);

    float3 positionWS = vertexInput.positionWS;

    #ifdef ToonShaderIsOutline
    positionWS = TransformPositionWSToOutlinePositionWS(vertexInput.positionWS, vertexInput.positionVS.z,
                                                        vertexNormalInput.normalWS);
    #endif

    // 버텍스별 안개 요소를 계산합니다.
    float fogFactor = ComputeFogFactor(vertexInput.positionCS.z);


    // TRANSFORM_TEX는 이전 셰이더 라이브러리와 동일합니다.
    output.uv = TRANSFORM_TEX(input.uv, _BaseMap);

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
    float outlineZOffsetMask = tex2Dlod(_OutlineZOffsetMaskTex,
                                        float4(input.uv, 0, outlineZOffsetMaskTexExplictMipLevel)).r; // 흑백 텍스처라고 가정합니다

    // [ZOffset 텍스처 값 리매핑]
    // 일반적으로 아웃라인 마스크 텍스처는 이 형식(검은색 = 아웃라인 숨김)을 사용하므로,
    // 텍스처 읽기 값을 뒤집어 기본 검은 영역 = ZOffset 적용하도록 합니다
    outlineZOffsetMask = 1 - outlineZOffsetMask;
    outlineZOffsetMask = invLerpClamp(_OutlineZOffsetMaskRemapStart, _OutlineZOffsetMaskRemapEnd, outlineZOffsetMask);
    // 사용자가 값을 뒤집거나 리매핑할 수 있도록 허용

    // [ZOffset 적용, 리매핑된 값을 ZOffset 마스크로 사용]
    output.positionCS = NiloGetNewClipPosWithZOffset(output.positionCS,
                                                     _OutlineZOffset * outlineZOffsetMask + 0.03 * _IsFace);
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

float4 SampleWorldTriplanarBaseMap(float3 worldPos, float3 worldNormal)
{
    // 타일 스케일 적용 (값이 클수록 텍스처 반복이 촘촘해짐)
    float3 wp = worldPos * _WorldTiling;
    wp.y += _WorldOffsetY;
    wp.z += _WorldOffsetZ;
    // 각 축별 투영 UV
    float2 uvX = wp.zy; // X쪽 면: Z/Y 평면
    float2 uvY = wp.xz; // Y쪽 면: X/Z 평면
    float2 uvZ = wp.xy; // Z쪽 면: X/Y 평면

    // 노멀 기반 가중치
    float3 n = normalize(worldNormal);
    float3 sharp = float3(_TriplanarBlendSharpness,
                          _TriplanarBlendSharpness,
                          _TriplanarBlendSharpness);
    float3 w = pow(abs(n), sharp);
    w /= (w.x + w.y + w.z + 1e-5);

    float4 cx = tex2D(_BaseMap, uvX);
    float4 cy = tex2D(_BaseMap, uvY);
    float4 cz = tex2D(_BaseMap, uvZ);

    float4 blended = cx * w.x + cy * w.y + cz * w.z;
    return blended;
}
// 월드 좌표 기반 트라이플래너 노말맵 샘플
// worldPos      : 픽셀의 월드 위치 (input.positionWSAndFogFactor.xyz 같은 거)
// worldGeomNrm  : 메시에서 온 월드 기하 노멀 (input.normalWS)
//
// 반환값        : 최종 월드 공간 노말 (정규화됨)
float3 SampleWorldTriplanarNormalWS(float3 worldPos, float3 worldGeomNrm)
{
    // 월드 좌표에 타일 스케일 적용 (알베도랑 동일한 방식)
    float3 wp = worldPos * _WorldTiling;
    wp.y += _WorldOffsetY;
    wp.z += _WorldOffsetZ;
    // 각 축별 투영 UV
    //   X면은 YZ 평면, Y면은 XZ 평면, Z면은 XY 평면
    float2 uvX = wp.zy; // X쪽 면
    float2 uvY = wp.xz; // Y쪽 면
    float2 uvZ = wp.xy; // Z쪽 면

    // 트라이플래너 블렌드 가중치 (알베도와 동일 로직)
    float3 n = normalize(worldGeomNrm);
    float3 sharp = float3(_TriplanarBlendSharpness,
                          _TriplanarBlendSharpness,
                          _TriplanarBlendSharpness);
    float3 w = pow(abs(n), sharp);
    w /= (w.x + w.y + w.z + 1e-5);

    // ----- 각 축별 노말맵 샘플 (탠젠트 스페이스)
    float3 tnX = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uvX));
    float3 tnY = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uvY));
    float3 tnZ = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uvZ));

    // 노말 세기(_NormalStrength) 반영
    // (0,0,1)에서 샘플 노말로 lerp하는 기존 방식 그대로 쓴다
    tnX = normalize(lerp(float3(0,0,1), tnX, _NormalStrength));
    tnY = normalize(lerp(float3(0,0,1), tnY, _NormalStrength));
    tnZ = normalize(lerp(float3(0,0,1), tnZ, _NormalStrength));

    // ----- 각 투영 면별 TBN을 '월드 기준'으로 가정해서
    //      탠젠트 노말(tn*)을 월드 노말로 변환
    //
    // X면 (uvX = zy):
    //   u = +Z, v = +Y, n = +X
    float3x3 TBN_X = float3x3(
        float3(0,0,1),   // tangent  (u -> Z)
        float3(0,1,0),   // bitangent(v -> Y)
        float3(1,0,0)    // normal   -> X
    );
    // Y면 (uvY = xz):
    //   u = +X, v = +Z, n = +Y
    float3x3 TBN_Y = float3x3(
        float3(1,0,0),   // tangent  (u -> X)
        float3(0,0,1),   // bitangent(v -> Z)
        float3(0,1,0)    // normal   -> Y
    );
    // Z면 (uvZ = xy):
    //   u = +X, v = +Y, n = +Z
    float3x3 TBN_Z = float3x3(
        float3(1,0,0),   // tangent  (u -> X)
        float3(0,1,0),   // bitangent(v -> Y)
        float3(0,0,1)    // normal   -> Z
    );

    float3 nWS_X = normalize(mul(tnX, TBN_X));
    float3 nWS_Y = normalize(mul(tnY, TBN_Y));
    float3 nWS_Z = normalize(mul(tnZ, TBN_Z));

    // 가중치로 블렌드
    float3 blendedWS = normalize(
        nWS_X * w.x +
        nWS_Y * w.y +
        nWS_Z * w.z
    );

    return blendedWS;
}


// 월드 Y 기준으로 아래쪽을 _BottomColor 쪽으로 그라디언트 블렌딩
float4 ApplyBottomFadeToColor(float4 baseCol, float worldY)
{
    // worldY가 _BottomFadeHeight보다 낮을수록(_BottomFadeRange 안에 있을수록)
    // _BottomColor에 가깝게 보정
    float denom = max(_BottomFadeRange, 0.0001);
    float t = 1.0 - saturate((worldY - _BottomFadeHeight) / denom);
    return lerp(baseCol, _BottomColor, t);
}

half4 GetFinalBaseColor(Varyings input)
{
    // 기본: UV로 샘플
    // 옵션: _UseWorldTriplanar > 0.5 면 월드기반 트라이플래너
    float4 sampledColor;

        sampledColor = SampleWorldTriplanarBaseMap(
            input.positionWSAndFogFactor.xyz,
            input.normalWS
        );

        // 하단 페이드(물가같은 느낌) 적용
        sampledColor = ApplyBottomFadeToColor(sampledColor, input.positionWSAndFogFactor.y);

    return sampledColor * _BaseColor;
}

half3 GetFinalEmissionColor(Varyings input)
{
    half3 result = 0;
    result = tex2D(_EmissionMap, input.uv).rgb * _EmissionMapChannelMask *
             _EmissionColor.rgb * _UseEmission;
    return result;
}

half GetFinalOcculsion(Varyings input)
{
    half result = 1;

    half4 texValue = tex2D(_OcclusionMap, input.uv) * _UseOcclusion;
    half occlusionValue = dot(texValue, _OcclusionMapChannelMask);
    occlusionValue = lerp(1, occlusionValue, _OcclusionStrength);
    occlusionValue = invLerpClamp(_OcclusionRemapStart, _OcclusionRemapEnd, occlusionValue);
    result = occlusionValue;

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
    #if defined(_UseAlphaClipping)
    clip(alpha - _Cutoff);
    #endif
}

ToonSurfaceData InitializeSurfaceData(Varyings input)
{
    ToonSurfaceData output;

    // 알베도 & 알파
    float4 baseColorFinal = GetFinalBaseColor(input);
    output.albedo = baseColorFinal.rgb;
    output.alpha  = baseColorFinal.a;
    DoClipTestToTargetAlphaValue(output.alpha);

    // 발광
    output.emission = GetFinalEmissionColor(input);

    // 오클루전
    output.occlusion = GetFinalOcculsion(input);

    return output;
}


// ApplyFog(), ShadeFinalColor(),
// AlphaClipAndLODTest(),
void DitherOut(Varyings input)
{
    // 스크린 픽셀 좌표
    float2 viewPortPos = input.screenPos.xy / input.screenPos.w;
    float2 screenPosInPixel = viewPortPos * _ScreenParams.xy;

    // 픽셀의 월드 좌표
    float3 worldPos = input.positionWSAndFogFactor.xyz;

    // 플레이어 위치와 픽셀 위치 간의 XZ 평면 거리
    float2 playerXZ = _PlayerPos.xz;
    float2 objXZ = worldPos.xz;
    float distXZ = distance(objXZ, playerXZ);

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

ToonLightingData InitializeLightingData(Varyings input)
{
    ToonLightingData lightingData;
    lightingData.positionWS = input.positionWSAndFogFactor.xyz;
    lightingData.positionCS = input.positionCS;
    lightingData.viewDirectionWS = SafeNormalize(GetCameraPositionWS() - lightingData.positionWS);
    lightingData.shadowArea = 0;
    lightingData.uv = input.uv;
    
    // 월드 트라이플래너 기반 노말맵
    lightingData.normalWS = SampleWorldTriplanarNormalWS(
        lightingData.positionWS,   // worldPos
        input.normalWS             // 메시 월드 노멀(가중치 계산용)
    );


    return lightingData;
}

RimLightData InitializeRimLightData(Varyings input)
{
    RimLightData rimLightData;
    rimLightData.positionWS = input.positionWSAndFogFactor.xyz;
    rimLightData.positionCS = input.positionCS;
    rimLightData.positionVS = input.positionVS;
    rimLightData.positionNDC = input.positionNDC;
    rimLightData.normalWS = SampleWorldTriplanarNormalWS(
        rimLightData.positionWS,
        input.normalWS
    );
    rimLightData.uv = input.uv;
    rimLightData.rimShadowArea = 1;
    // View
    rimLightData.viewWS = GetWorldSpaceNormalizeViewDir(rimLightData.positionWS);
    return rimLightData;
}

#include "SimpleURPToonLitOutlineExample_LightingEquation.hlsl"

half3 ShadeAllLights(ToonSurfaceData surfaceData, ToonLightingData lightingData, RimLightData rimlightData)
{
    // 간접 조명
    half3 indirectResult = ShadeGI(surfaceData, lightingData);

    Light mainLight = GetMainLight();


    float3 shadowTestPosWS = lightingData.positionWS + mainLight.direction * (_ReceiveShadowMappingPosOffset + _IsFace);
    half4 shadowCoord = TransformWorldToShadowCoord(shadowTestPosWS);
    mainLight.shadowAttenuation = MainLightRealtimeShadow(shadowCoord);

    float3 lightCoord = mul(_MainLightWorldToLight, float4(lightingData.positionWS, 1.0)).xyz;
    float2 cookieUV = lightCoord.xy * 0.5 + 0.5; // -1~1 → 0~1 변환
    float cookie = SAMPLE_TEXTURE2D(_MainLightCookieTexture, sampler_MainLightCookieTexture, cookieUV).r;

    mainLight.color.rgb *= cookie;
    

    // 주 광원
    half3 mainLightResult = ShadeSingleLight(surfaceData, lightingData, mainLight, false);

    half3 RimlightResult = LightDirectionShadeRimLight(surfaceData, rimlightData, mainLight);


    #ifdef ToonShaderUseFresnel
    half3 fresnelResult = CalculateFresnel(rimlightData.normalWS, rimlightData.viewWS, _FresnelPower) * _FresnelColor *
        _FresnelValue;


    RimlightResult += fresnelResult;
    #endif
    //==============================================================================================
    // 모든 추가 광원

    half3 additionalLightSumResult = 0;

    #ifdef _ADDITIONAL_LIGHTS
    // 렌더링되는 객체에 영향을 미치는 빛의 양을 반환합니다.
    // 이러한 빛은 URP의 포워드 렌더러에서 객체별로 컬링됩니다.
    InputData inputData = (InputData)0;
    inputData.positionWS = lightingData.positionWS;
    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(lightingData.positionCS.xy);
    uint additionalLightsCount = GetAdditionalLightsCount();
    LIGHT_LOOP_BEGIN(additionalLightsCount)
    int perObjectLightIndex = lightIndex;
    Light light = GetAdditionalPerObjectLight(perObjectLightIndex, lightingData.positionWS); // 조명에는 원래 positionWS를 사용
    light.shadowAttenuation = AdditionalLightRealtimeShadow(perObjectLightIndex, shadowTestPosWS);
    // 그림자 테스트에는 오프셋된 positionWS를 사용

    additionalLightSumResult += ShadeSingleLight(surfaceData, lightingData, light, true);
    LIGHT_LOOP_END
    #endif
    //==============================================================================================

    // 발광
    half3 emissionResult = ShadeEmission(surfaceData, lightingData);


    half3 results = CompositeAllLightResults(indirectResult, mainLightResult, additionalLightSumResult, emissionResult,
                                             RimlightResult, surfaceData, lightingData);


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
    float2 octNormalWS = PackNormalOctQuadEncode(normalWS); // [-1, +1] 사이의 값, 일부 플랫폼에서는 fp32를 사용해야 함
    float2 remappedOctNormalWS = saturate(octNormalWS * 0.5 + 0.5); // [0, 1] 사이의 값
    half3 packedNormalWS = PackFloat2To888(remappedOctNormalWS); // [0, 1] 사이의 값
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
    float sgn = input.tangentWS.w; // +1 또는 -1이어야 함
    float3 bitangent = sgn * cross(input.normalWS.xyz, input.tangentWS.xyz);
    float3 normalTS = SampleNormal(uv, TEXTURE2D_ARGS(_BumpMap, sampler_BumpMap), _BumpScale);

    #if defined(_DETAIL)
    half detailMask = SAMPLE_TEXTURE2D(_DetailMask, sampler_DetailMask, uv).a;
    float2 detailUv = uv * _DetailAlbedoMap_ST.xy + _DetailAlbedoMap_ST.zw;
    normalTS = ApplyDetailNormal(detailUv, normalTS, detailMask);
    #endif

    float3 normalWS =
        TransformTangentToWorld(normalTS, half3x3(input.tangentWS.xyz, bitangent.xyz, input.normalWS.xyz));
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
