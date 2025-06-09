// SrokaCommonEffects.hlsl
// 프레넬 효과와 기타 공통 효과들을 포함하는 모듈화된 쉐이더 코드
#pragma once

#ifndef Include_SrokaFresnel
#define Include_SrokaFresnel

/**
* CalculateFresnel - 기본 프레넬 효과 계산 함수
* @param normalWS - 월드 공간의 노말 벡터
* @param viewWS - 월드 공간의 시야 방향 벡터
* @param fresnelPower - 프레넬 강도 조절값 (기본값: 1.0)
* @return 프레넬 값 (0~1 범위)
*/
half CalculateFresnel(float3 normalWS, float3 viewWS, half fresnelPower = 1.0)
{
    // 노말과 시야 방향의 내적 계산 (0~1 범위로 클램핑)
    half NdotV = saturate(dot(normalWS, viewWS));
    
    // 프레넬 계산: 시야각이 커질수록 값이 커짐
    half fresnel = pow(1.0 - NdotV, fresnelPower);

    return fresnel;
}

/**
* SchlickFresnel - 슐릭 근사를 사용한 프레넬 효과 계산 함수
* @param normalWS - 월드 공간의 노말 벡터
* @param viewWS - 월드 공간의 시야 방향 벡터
* @param F0 - 기본 반사율 (재질의 특성값)
* @return 프레넬 값
*/
half3 SchlickFresnel(float3 normalWS, float3 viewWS, half3 F0)
{
    half NdotV = saturate(dot(normalWS, viewWS));
    
    // 슐릭 근사 공식: F0 + (1 - F0) * (1 - NdotV)^5
    half3 fresnel = F0 + (1.0 - F0) * pow(1.0 - NdotV, 5.0);
    
    return fresnel;
}

/**
* FresnelRimLight - 프레넬 기반 림라이트 효과 계산 함수
* @param normalWS - 월드 공간의 노말 벡터
* @param viewWS - 월드 공간의 시야 방향 벡터
* @param rimColor - 림라이트 색상
* @param rimPower - 림라이트 강도
* @param rimIntensity - 림라이트 세기
* @return 계산된 림라이트 색상
*/
half3 FresnelRimLight(float3 normalWS, float3 viewWS, half3 rimColor, half rimPower = 2.0, half rimIntensity = 1.0)
{
    // 프레넬 계산
    half fresnel = CalculateFresnel(normalWS, viewWS, rimPower);
    
    // 림라이트 색상 계산
    half3 rimLight = fresnel * rimColor * rimIntensity;
    
    return rimLight;
}

/**
* FresnelReflection - 프레넬 기반 반사 효과 계산 함수
* @param normalWS - 월드 공간의 노말 벡터
* @param viewWS - 월드 공간의 시야 방향 벡터
* @param reflectionColor - 반사 색상
* @param reflectionStrength - 반사 강도
* @param fresnelBias - 프레넬 바이어스 (최소 반사값)
* @param fresnelScale - 프레넬 스케일 (반사 범위)
* @param fresnelPower - 프레넬 거듭제곱값
* @return 계산된 반사 색상
*/
half3 FresnelReflection(float3 normalWS, float3 viewWS, half3 reflectionColor, 
                       half reflectionStrength = 1.0, half fresnelBias = 0.0, 
                       half fresnelScale = 1.0, half fresnelPower = 2.0)
{
    half NdotV = saturate(dot(normalWS, viewWS));
    
    // 확장된 프레넬 공식: bias + scale * (1 - NdotV)^power
    half fresnel = fresnelBias + fresnelScale * pow(1.0 - NdotV, fresnelPower);
    fresnel = saturate(fresnel);
    
    // 반사 색상 계산
    half3 reflection = fresnel * reflectionColor * reflectionStrength;
    
    return reflection;
}


#endif