// 더 많은 정보는 다음에서 확인 -> https://github.com/ColinLeung-NiloCat/UnityURPToonLitShaderExample

// 이 파일은 다양한 조명 방정식을 편집하고 실험하기 위한 것입니다.
// 여기에 원하는 코드를 추가하거나 편집하세요.

// #pragma once는 거의 모든 .hlsl에서 안전한 보호 관행입니다(Unity2020 이상 필요).
// 이렇게 하면 .hlsl 사용자가 다중 포함 충돌 없이 언제 어디서나 이 .hlsl을 포함할 수 있습니다.
#pragma once
#include "ShaderLibrary/SrokaEntity.hlsl"
#include "ShaderLibrary/SrokaCommonEffects.hlsl"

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
    // 노말/라이트 방향
    half3 N = lightingData.normalWS;
    half3 L = light.direction;

    // 연속 램버트
    half NoL = dot(N, L);

    // 셀셰이드 스텝
    half toonStep = smoothstep(
        _CelShadeMidPoint - _CelShadeSoftness,
        _CelShadeMidPoint + _CelShadeSoftness,
        NoL
    );

    // AO
    toonStep *= surfaceData.occlusion;

    // 얼굴용 SDF 그림자(추가 라이트에는 미적용)
    half3 Lnorm = L;
    toonStep = _IsFace ? lerp(0.5,1,toonStep) * !isAdditionalLight : toonStep;

    toonStep = _EnableSDFShadow ? SDFShadow(half2(Lnorm.x, Lnorm.z), lightingData.uv) : toonStep;
    // ✅ 섀도 감쇠는 따로 저장(이제 toonStep에 직접 곱하지 않음)

    // toonStep(계단)과 NoL(연속)을 블렌딩해서 노말 디테일 살리기
    half diffuseFactor = lerp(toonStep, NoL, 0.5h);

    // 그림자색 ↔ 1 사이 보간
    half3 litOrShadowColor = lerp(_ShadowMapColor, 1, diffuseFactor);

    half shadowTerm  = lerp(1, light.shadowAttenuation, _ReceiveShadowMappingAmount);
    // ✅ 최종 감쇠(브랜치 없이 곱만 사용): 거리 * 스팟 * 섀도
    half att = saturate(light.distanceAttenuation * light.distanceAttenuation * light.shadowAttenuation);

    // 디퓨즈 항(감쇠 포함)
    half attDiffuse  = saturate(light.distanceAttenuation * shadowTerm);
    half3 diffuseTerm = litOrShadowColor * attDiffuse;

    // 스페큘러
    half3 V = normalize(lightingData.viewDirectionWS);
    half3 H = normalize(L + V);
    half NoH = saturate(dot(N, H));

    half shininess = lerp(1.0h, 128.0h, _Smoothness);
    half specTerm  = pow(NoH, shininess);

    // 에너지 보정
    half energyComp = (shininess + 2.0h) / 8.0h;
    half spec = specTerm * energyComp;

    half attSpec     = max(pow(attDiffuse, 0.5h), 0.05h);
    half3 specular   = _SpecColor.rgb * spec * _UseSpec * attSpec;

    // 최종 라이트 결과(여기서 한 번만 light.color 곱하기)
    half3 result = light.color * (diffuseTerm + specular)
                 * (isAdditionalLight ? _AdditionalLightIntensity : 1);
    #ifdef SROKA_ENTITY_SHADER
    result = saturate(result);
    #endif

    return result;
}





half3 ShadeEmission(ToonSurfaceData surfaceData, ToonLightingData lightingData)
{
    half3 emissionResult = lerp(surfaceData.emission, surfaceData.emission * surfaceData.albedo, _EmissionMulByBaseColor); // 선택적으로 알베도 곱하기
    return emissionResult;
}

half3 CompositeAllLightResults(half3 indirectResult, half3 mainLightResult, half3 additionalLightSumResult, half3 emissionResult, half3 rimlightResult, ToonSurfaceData surfaceData, ToonLightingData lightingData)
{
    // [여기에 무엇이든 작성할 수 있습니다. 이것은 단지 간단한 튜토리얼 방법입니다]
    
    half3 rawLightSum = max(indirectResult, mainLightResult + additionalLightSumResult);
    
    
    //return mainLightResult;
    return surfaceData.albedo * rawLightSum + emissionResult + rimlightResult;
}