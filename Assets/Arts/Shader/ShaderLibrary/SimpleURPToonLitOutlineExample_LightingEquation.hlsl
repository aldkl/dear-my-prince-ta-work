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
    // 노말 / 라이트 방향
    half3 N = normalize(lightingData.normalWS);
    half3 L = normalize(light.direction);

    // 기본 램버트(연속값) : 이게 노말맵 디테일을 제대로 반영하는 값
    half NoL = saturate(dot(N, L));

    // 기존 셀셰이딩 스텝(경계 뚜렷하게)
    half toonStep = smoothstep(
        _CelShadeMidPoint - _CelShadeSoftness,
        _CelShadeMidPoint + _CelShadeSoftness,
        NoL
    );

    // AO 적용
    toonStep *= surfaceData.occlusion;

    // 얼굴/ SDF 그림자 쪽 로직 그대로 유지
    // (너 파일엔 줄이 잘려서 ... 으로 보이는데 실제로는 이런 식일 거야)
    half3 Lnorm = L;
    // 얼굴이면 SDFShadow로 치환하고, 추가 라이트에는 안 씌우는 로직
    toonStep = _IsFace ? SDFShadow(half2(Lnorm.x, Lnorm.z), lightingData.uv) * !isAdditionalLight : toonStep;

    // 라이트 그림자맵 반영
    toonStep *= lerp(1, light.shadowAttenuation, _ReceiveShadowMappingAmount);

    // ---------------------------
    // ★ 핵심 변경 포인트 ★
    // toonStep(=경계 깎은 값) 만 쓰면 노말 디테일이 다 죽어.
    // 그래서 toonStep과 연속값 NoL을 블렌딩해서 디테일을 살려주자.
    //
    // 0.0이면 완전 셀셰이드(지금처럼 밋밋)
    // 1.0이면 완전 램버트(일반 라이트, 노말맵 확 살아남)
    // 여기선 0.5 고정으로 섞어서 둘 다 보이게 함. 필요하면 숫자만 바꿔.
    // ---------------------------
    half diffuseFactor = lerp(toonStep, NoL, 0.5h);

    // 그림자색 ↔ 1 사이 보간
    half3 litOrShadowColor = lerp(_ShadowMapColor, 1, diffuseFactor);

    // 포인트/스팟 라이트 거리 감쇠 (URP식)
    half distanceAttenuation = light.distanceAttenuation * light.shadowAttenuation;

    // 최종 디퓨즈 항
    half3 diffuseTerm = litOrShadowColor * distanceAttenuation;


    half3 halfDir = normalize(L + lightingData.viewDirectionWS);
    half NoH = saturate(dot(N, halfDir));

    half shininess = lerp(1.0, 128.0, _Smoothness);
    half specTerm  = pow(NoH, shininess);

    // 에너지 보정
    half energyComp = (shininess + 2.0h) / 8.0h;
    half spec = specTerm * energyComp;

    half3 specular = _SpecColor.rgb * spec * light.color * _UseSpec;

    // 라이트 결과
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