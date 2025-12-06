// SrokaEntity.hlsl
// 림라이트와 SDF 그림자 관련 함수를 포함하는 모듈화된 쉐이더 코드

#pragma once
#ifndef Include_SrokaSDF
#define Include_SrokaSDF

/**
* SDFShadow - 방향성 라이트에 대한 SDF 기반 그림자 계산 함수
* @param lightVector - 빛의 방향 벡터(2D, XZ 평면)
* @param uv - 텍스처 샘플링을 위한 UV 좌표
* @return 그림자 감쇠값 (0: 완전 그림자, 1: 완전 밝음)
*/
half SDFShadow(half2 lightVector, half2 uv)
{
    // SDF 텍스처에서 현재 UV 위치의 값을 샘플링 (r 채널만 사용)
    half sdf = SAMPLE_TEXTURE2D(_SDFTexture, sampler_SDFTexture, uv).r;
   
    // 기본 방향 벡터 설정
    float3 Up = float3(0.0, 1.0, 0.0);               // 월드 공간의 윗 방향 벡터
    float3 Front = unity_ObjectToWorld._12_22_32;    // 객체의 전방 벡터 (월드 변환 행렬의 두 번째 열)
    float3 Right = cross(Up, Front);                 // 오른쪽 방향 벡터 계산 (위와 전방의 외적)
   
    // 그림자 방향 전환 여부 결정 (오른쪽 벡터와 빛 방향의 내적 기반)
    // 0.5보다 작으면 true(1), 크면 false(0) 반환
    float switchShadow = dot(normalize(Right.xz), lightVector) * 0.5 + 0.5 < 0.5;
   
    // SDF 값 반전 여부 결정 (switchShadow에 따라 SDF 값을 그대로 사용하거나 반전)
    float FaceShadow = lerp(sdf, -sdf, switchShadow);
   
    // 얼굴(객체)과 빛 방향 사이의 관계 계산 (XZ 평면에서)
    float FaceShadowRange = dot(normalize(Front.xz), lightVector);
   
    // 최종 그림자 감쇠값 계산
    // FaceShadowRange를 기준으로 _SDFLerp 범위 내에서 부드럽게 변화하는 값 생성
    // _SDFLerp는 그림자 경계의 부드러움을 제어하는 파라미터
    float lightAttenuation = 1 - smoothstep(FaceShadowRange - _SDFLerp, FaceShadowRange + _SDFLerp, FaceShadow);
   
    return lightAttenuation;
}
#endif



#ifndef Include_SrokaRimLight
#define Include_SrokaRimLight
/**
* ShadeRimLight - 림라이트 효과 계산 함수
* @param surfaceData - 표면 데이터 구조체
* @param rimlightdata - 림라이트 계산에 필요한 데이터 구조체
* @return 계산된 림라이트 색상 값
*/
half3 CameraShadeRimLight(ToonSurfaceData surfaceData, RimLightData rimlightdata)
{
    // View Space에서의 노말 벡터 계산
    float3 normalVS = TransformWorldToViewNormal(rimlightdata.normalWS, true);
    
    // 림라이트 마스크 텍스처 샘플링
    half rimLightMask = SAMPLE_TEXTURE2D(_RimLightMask, sampler_RimLightMask, rimlightdata.uv).r;
    
    // 스크린 UV 좌표 계산
    float2 screenUV = rimlightdata.positionNDC.xy / rimlightdata.positionNDC.w;
    
    // 현재 픽셀의 깊이값 샘플링 및 선형 깊이 변환
    float depth = SampleSceneDepth(screenUV);
    float linearEyeDepth = LinearEyeDepth(depth, _ZBufferParams) * 0.1f;
    
    // 노말 방향으로 오프셋된 위치 계산 (림 효과를 위해)
    float3 offsetVS = float3(rimlightdata.positionVS.xy + normalVS.xy * _RimLightOffset, rimlightdata.positionVS.z);
    float4 offsetCS = TransformWViewToHClip(offsetVS);
    float4 offsetVP = TransformHClipToViewPortPos(offsetCS);
    
    // 오프셋된 위치의 깊이값 샘플링 및 선형 깊이 변환
    float offsetDepth = SampleSceneDepth(offsetVP);
    float offsetLinearEyeDepth = LinearEyeDepth(offsetDepth, _ZBufferParams) * 0.1f;
    
    // 깊이 차이에 따른 림라이트 범위 계산
    float rimLightRange = step(_RimLightThreshold, offsetLinearEyeDepth - linearEyeDepth);
    
    // 프레넬 효과 계산 (시야 방향과 노말의 관계)
    float fresnel = 1 - saturate(dot(rimlightdata.normalWS, rimlightdata.viewWS));
    
    // 최종 림라이트 강도 계산
    float rimLight = lerp(0.0, rimLightRange, fresnel) * rimLightMask * _RimLightIntensity * rimlightdata.rimShadowArea;
    
    // 림라이트 색상 계산 (알베도 * 림라이트 강도 * 림라이트 색상)
    half3 result = surfaceData.albedo * rimLight * _RimLightColor;
    
    return result;
}


half3 LightDirectionShadeRimLight(ToonSurfaceData surfaceData, RimLightData rimlightdata, Light mainLight)
{
    float3 normalVS = TransformWorldToViewNormal(rimlightdata.normalWS, true);
    half rimLightMask = SAMPLE_TEXTURE2D(_RimLightMask, sampler_RimLightMask, rimlightdata.uv).r;
    float2 screenUV = rimlightdata.positionNDC.xy / rimlightdata.positionNDC.w;
    float depth = SampleSceneDepth(screenUV);
    float linearEyeDepth = LinearEyeDepth(depth, _ZBufferParams) * 0.1f;

    // Light 방향에서 offset
    float3 lightDirVS = normalize(mul((float3x3)UNITY_MATRIX_V, mainLight.direction));
    float3 offsetVS = rimlightdata.positionVS + lightDirVS * _RimLightOffset;

    float4 offsetCS = TransformWViewToHClip(offsetVS);
    float4 offsetVP = TransformHClipToViewPortPos(offsetCS);
    float offsetDepth = SampleSceneDepth(offsetVP);
    float offsetLinearEyeDepth = LinearEyeDepth(offsetDepth, _ZBufferParams) * 0.1f;

    float rimLightRange = step(_RimLightThreshold, offsetLinearEyeDepth - linearEyeDepth);
    float fresnel = 1 - saturate(dot(rimlightdata.normalWS, rimlightdata.viewWS));
    float rimLight = lerp(0.0, rimLightRange, fresnel) * rimLightMask * _RimLightIntensity * mainLight.shadowAttenuation;
    half3 result = surfaceData.albedo * rimLight * _RimLightColor * _EnableRimLight;

    return result;
}
#endif