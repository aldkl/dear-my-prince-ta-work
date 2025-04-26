using UnityEngine;
using Unity.Cinemachine;

// 카메라 쉐이크 타입 열거형
public enum ShakeType
{
    Random,     // 무작위 방향 흔들림
    Horizontal, // 수평 방향 흔들림
    Vertical,   // 수직 방향 흔들림
    Spiral,     // 나선형 흔들림
    Pulse       // 맥박 형태 흔들림
}

[RequireComponent(typeof(CinemachineCamera))]
public class CameraShakeEffect : MonoBehaviourSingleton<CameraShakeEffect>
{
    [Header("Shake Settings")]
    public ShakeType shakeType = ShakeType.Random;
    public float shakeIntensity = 0.5f;
    public float shakeFrequency = 2.0f;
    public float shakeDuration = 0.5f;
    
    // 시네머신 관련 참조
    [Header("Noise Settings")]
    public NoiseSettings noiseProfile; // 인스펙터에서 노이즈 프로필 할당
    
    private CinemachineCamera virtualCamera;
    private CinemachineBasicMultiChannelPerlin noise;
    // 쉐이크 상태 변수
    private bool isShaking = false;
    private float shakeTimer = 0f;
    private float originalIntensity;
    private float dampedIntensity;
    
    void Start()
    {
        // 컴포넌트 참조 초기화
        virtualCamera = GetComponent<CinemachineCamera>();
        
        // 노이즈 컴포넌트 가져오기 (없으면 추가)
        if (virtualCamera != null)
        {
            noise = virtualCamera.GetComponent<CinemachineBasicMultiChannelPerlin>();
            
            if (noise == null)
            {
                noise = virtualCamera.gameObject.AddComponent<CinemachineBasicMultiChannelPerlin>();
                noise.NoiseProfile = noiseProfile;
                Debug.Log("Added CinemachineBasicMultiChannelPerlin to virtual camera");
            }
        }
        StopShake();
    }
    
    void Update()
    {
        // 쉐이크 업데이트
        if (isShaking)
        {
            UpdateShake();
        }
    }
    
    // 쉐이크 시작
    public void StartShake(float intensity = -1f, float duration = -1f, ShakeType type = ShakeType.Random)
    {
        if (noise == null)
        {
            Debug.LogWarning("Cannot shake camera - no noise component found");
            return;
        }
        
        // 매개변수로 전달된 값이 유효하면 사용, 아니면 기본값 사용
        float targetIntensity = intensity > 0 ? intensity : shakeIntensity;
        float targetDuration = duration > 0 ? duration : shakeDuration;
        ShakeType targetType = type != ShakeType.Random ? type : shakeType;
        
        // 쉐이크 타입에 따른 노이즈 설정
        ApplyShakeType(targetType);
        
        // 쉐이크 시작
        isShaking = true;
        shakeTimer = 0f;
        originalIntensity = targetIntensity;
        dampedIntensity = targetIntensity;
        
        // 노이즈 설정
        noise.AmplitudeGain = targetIntensity;
        noise.FrequencyGain = shakeFrequency;
    }
    
    // 쉐이크 중지
    public void StopShake()
    {
        if (noise != null)
        {
            isShaking = false;
            noise.AmplitudeGain = 0f;
        }
    }
    
    // 쉐이크 업데이트
    private void UpdateShake()
    {
        if (isShaking && noise != null)
        {
            shakeTimer += Time.deltaTime;
            
            if (shakeTimer >= shakeDuration)
            {
                StopShake();
            }
            else
            {
                // 시간에 따라 쉐이크 강도 감소
                float damper = 1.0f - (shakeTimer / shakeDuration);
                dampedIntensity = originalIntensity * damper;
                noise.AmplitudeGain = dampedIntensity;
            }
        }
    }
    
    // 쉐이크 타입에 따른 설정 적용
    private void ApplyShakeType(ShakeType type)
    {
        if (noise == null) return;
        
        // 쉐이크 타입에 따라 노이즈 프로필 또는 설정 변경
        switch (type)
        {
            case ShakeType.Horizontal:
                // 수평 방향 쉐이크 설정
                noise.PivotOffset = new Vector3(1, 0, 0);
                break;
                
            case ShakeType.Vertical:
                // 수직 방향 쉐이크 설정
                noise.PivotOffset = new Vector3(0, 1, 0);
                break;
                
            case ShakeType.Spiral:
                // 나선형 쉐이크 설정 (주파수가 다른 조합)
                noise.PivotOffset = new Vector3(0.7f, 0.7f, 0);
                noise.FrequencyGain = shakeFrequency * 1.5f;
                break;
                
            case ShakeType.Pulse:
                // 맥박 형태 쉐이크 설정 (낮은 주파수, 높은 진폭)
                noise.FrequencyGain = shakeFrequency * 0.5f;
                break;
                
            case ShakeType.Random:
            default:
                // 무작위 방향 쉐이크 (기본값)
                noise.PivotOffset = Vector3.zero;
                break;
        }
    }
    
    // 쉐이크 타입 변경
    public void ChangeShakeType(ShakeType newType)
    {
        shakeType = newType;
        
        // 현재 쉐이크 중이면 타입 즉시 적용
        if (isShaking)
        {
            ApplyShakeType(newType);
        }
    }
}