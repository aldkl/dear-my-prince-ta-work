// 더 많은 정보는 다음에서 확인 -> https://github.com/ColinLeung-NiloCat/UnityURPToonLitShaderExample

// 이 파일은 다양한 조명 방정식을 편집하고 실험하기 위한 것입니다.
// 여기에 원하는 코드를 추가하거나 편집하세요.

// #pragma once는 거의 모든 .hlsl에서 안전한 보호 관행입니다(Unity2020 이상 필요).
// 이렇게 하면 .hlsl 사용자가 다중 포함 충돌 없이 언제 어디서나 이 .hlsl을 포함할 수 있습니다.
#pragma once

half3 ShadeGI(ToonSurfaceData surfaceData, ToonLightingData lightingData)
{
    // 모든 세부 SH를 무시하여 3D 느낌을 숨깁니다(상수 SH 항만 남김)
    // 우리는 평균적인 환경 간접 색상만 원합니다
    half3 averageSH = SampleSH(0);

    // 라이트프로브가 구워지지 않았을 경우 결과가 완전히 검은색이 되는 것을 방지할 수 있습니다
    averageSH = max(_IndirectLightMinColor, averageSH);

    // 오클루전(결과가 완전히 검은색이 되는 것을 방지하기 위해 간접 조명은 최대 50%까지만 어둡게 함)
    half indirectOcclusion = lerp(1, surfaceData.occlusion, 0.5);
    return averageSH * indirectOcclusion;
}

// 가장 중요한 부분: 조명 방정식, 필요에 따라 편집하고, 원하는 대로 작성하세요, 창의적이 되세요!
// 이 함수는 모든 직접 조명(방향/포인트/스팟)에 사용됩니다
half3 ShadeSingleLight(ToonSurfaceData surfaceData, ToonLightingData lightingData, Light light, bool isAdditionalLight)
{
    half3 N = lightingData.normalWS;
    half3 L = light.direction;

    half NoL = dot(N, L);

    half lightAttenuation = 1;

    // 포인트 라이트 및 스팟 라이트의 거리 및 각도 페이드(Lighting.hlsl의 GetAdditionalPerObjectLight(...) 참조)
    // Lighting.hlsl -> https://github.com/Unity-Technologies/Graphics/blob/master/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl
    half distanceAttenuation = min(4, light.distanceAttenuation); // 포인트/스팟 라이트가 정점에 너무 가까울 경우 빛이 너무 밝아지는 것을 방지하기 위해 제한

    // N dot L
    // 가장 간단한 한 줄의 셀 셰이딩, 항상 이 줄을 자신의 방법으로 대체할 수 있습니다!
    half litOrShadowArea = smoothstep(_CelShadeMidPoint-_CelShadeSoftness, _CelShadeMidPoint+_CelShadeSoftness, NoL);

    // 오클루전
    litOrShadowArea *= surfaceData.occlusion;

    // 얼굴은 일반적으로 NoL 방법을 사용하면 매우 못생기기 때문에 셀셰이드를 무시합니다
    litOrShadowArea = _IsFace ? lerp(0.5, 1, litOrShadowArea) : litOrShadowArea;

    // 조명의 그림자 맵
    litOrShadowArea *= lerp(1, light.shadowAttenuation, _ReceiveShadowMappingAmount);
    lightingData.shadowArea = litOrShadowArea;

    
    half3 litOrShadowColor = lerp(_ShadowMapColor, 1, litOrShadowArea);

    half3 lightAttenuationRGB = litOrShadowColor * distanceAttenuation;

    // 과도한 밝기를 방지하기 위해 light.color를 saturate()
    // 추가 조명은 가산적이므로 강도 감소
    return saturate(light.color) * lightAttenuationRGB * (isAdditionalLight ? _AdditionalLightIntensity : 1);
}



half3 ShadeEmission(ToonSurfaceData surfaceData, ToonLightingData lightingData)
{
    half3 emissionResult = lerp(surfaceData.emission, surfaceData.emission * surfaceData.albedo, _EmissionMulByBaseColor); // 선택적으로 알베도 곱하기
    return emissionResult;
}


half3 ShadeRimLight(ToonSurfaceData surfaceData, RimLightData rimlightdata)
{
    // RimLight
    float3 normalVS = TransformWorldToViewNormal(rimlightdata.normalWS, true);
    half rimLightMask = SAMPLE_TEXTURE2D(_RimLightMask, sampler_RimLightMask, rimlightdata.uv).r;
    float2 screenUV = rimlightdata.positionNDC.xy / rimlightdata.positionNDC.w;
    float depth = SampleSceneDepth(screenUV);
    float linearEyeDepth = LinearEyeDepth(depth, _ZBufferParams) * 0.1f;
    
    float3 offsetVS = float3(rimlightdata.positionVS.xy + normalVS.xy * _RimLightOffset, rimlightdata.positionVS.z);
    float4 offsetCS = TransformWViewToHClip(offsetVS);
    float4 offsetVP = TransformHClipToViewPortPos(offsetCS);
    float offsetDepth = SampleSceneDepth(offsetVP);
    float offsetLinearEyeDepth = LinearEyeDepth(offsetDepth, _ZBufferParams) * 0.1f;
    
    float rimLightRange = step(_RimLightThreshold, offsetLinearEyeDepth - linearEyeDepth);
    float fresnel = 1 - saturate(dot(rimlightdata.normalWS, rimlightdata.viewWS));
    float rimLight = lerp(0.0, rimLightRange, fresnel) * rimLightMask * _RimLightIntensity * rimlightdata.rimShadowArea;
    half3 result = surfaceData.albedo * rimLight * _RimLightColor;
    return result;
}

half3 CompositeAllLightResults(half3 indirectResult, half3 mainLightResult, half3 additionalLightSumResult, half3 emissionResult, half3 rimlightResult, ToonSurfaceData surfaceData, ToonLightingData lightingData)
{
    // [여기에 무엇이든 작성할 수 있습니다. 이것은 단지 간단한 튜토리얼 방법입니다]
    
    half3 rawLightSum = max(indirectResult, mainLightResult + additionalLightSumResult);
    
    return surfaceData.albedo * rawLightSum + emissionResult + rimlightResult;
}