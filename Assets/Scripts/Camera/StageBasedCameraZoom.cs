using UnityEngine;
using Unity.Cinemachine;
using System;

public class StageBasedCameraZoom : MonoBehaviour
{
    [Header("General Zoom Settings")]
    public float zoomSpeed = 1f;               // 마우스 휠 줌 속도
    public float minDistance = 1f;             // 최소 줌 거리
    public float maxDistance = 10f;            // 최대 줌 거리
    public float resetDuration = 0.8f;         // 초기 위치로 복귀할 때의 시간
    public EasingType resetEasing = EasingType.EaseInOut; // 복귀 시 사용할 이징
    
    [Header("Stage Zoom Settings")]
    public int maxStages = 5;                  // 최대 단계 수
    public float[] stageDistances;             // 각 단계별 카메라 거리
    public float stageDuration = 0.5f;         // 단계 전환 지속 시간
    public EasingType stageEasing = EasingType.EaseInOut; // 단계 전환 이징
    
    // 컴포넌트 참조
    private CinemachineCamera virtualCamera;
    private CinemachinePositionComposer positionComposer;
    
    // 줌 상태 변수
    private bool isZooming = false;
    private float zoomTimer = 0f;
    private float startDistance;
    private float targetDistance;
    private float zoomDuration;
    private EasingType currentEasing;
    
    // 초기 위치 저장용 변수
    private float initialDistance = -1f;
    private bool hasStoredInitialPosition = false;
    
    // 이벤트
    public event Action<float> OnZoomChanged;
    public event Action OnZoomReset;
    
    void Start()
    {
        // 컴포넌트 참조 초기화
        virtualCamera = GetComponent<CinemachineCamera>();
        
        if (virtualCamera != null)
        {
            positionComposer = GetComponent<CinemachinePositionComposer>();
        }
        
        // 단계별 거리 배열 초기화 (설정되지 않은 경우)
        InitializeStageDistances();
    }
    
    // 단계별 거리 초기화
    private void InitializeStageDistances()
    {
        if (stageDistances == null || stageDistances.Length != maxStages)
        {
            stageDistances = new float[maxStages];
            float range = maxDistance - minDistance;
            
            for (int i = 0; i < maxStages; i++)
            {
                // 단계가 높아질수록 더 가까워짐
                float t = (float)(i + 1) / maxStages;
                stageDistances[i] = maxDistance - (range * t);
            }
        }
    }
    
    void Update()
    {
        if (positionComposer != null)
        {
            // 마우스 휠 입력 처리
            if (!isZooming)
            {
                HandleMouseInput();
            }
            
            // 자동 줌 처리
            HandleAutomaticZoom();
        }
    }
    
    // 마우스 휠 입력 처리
    private void HandleMouseInput()
    {
        float scrollWheel = Input.GetAxis("Mouse ScrollWheel");
        
        if (scrollWheel != 0)
        {
            float newDistance = positionComposer.CameraDistance - scrollWheel * zoomSpeed;
            SetZoomDistance(newDistance);
        }
    }
    
    // 자동 줌 처리
    private void HandleAutomaticZoom()
    {
        if (isZooming)
        {
            zoomTimer += Time.deltaTime;
            float progress = Mathf.Clamp01(zoomTimer / zoomDuration);
            
            // 이징 적용 (EasingUtils 클래스 사용)
            float easedProgress = EasingUtils.Evaluate(progress, currentEasing);
            
            // 거리 보간
            float newDistance = Mathf.Lerp(startDistance, targetDistance, easedProgress);
            SetZoomDistance(newDistance);
            
            // 줌 완료 체크
            if (progress >= 1.0f)
            {
                isZooming = false;
                
                // 초기 위치로 복귀한 경우 이벤트 발생
                if (Mathf.Approximately(targetDistance, initialDistance) && hasStoredInitialPosition)
                {
                    hasStoredInitialPosition = false;
                    OnZoomReset?.Invoke();
                }
            }
        }
    }
    
    // 초기 카메라 위치 저장
    public void StoreInitialPosition()
    {
        if (positionComposer != null && !hasStoredInitialPosition)
        {
            initialDistance = positionComposer.CameraDistance;
            hasStoredInitialPosition = true;
        }
    }
    
    // 초기 위치로 복귀
    public void ResetToInitialPosition()
    {
        if (hasStoredInitialPosition && initialDistance > 0)
        {
            TriggerZoom(initialDistance, resetDuration, resetEasing);
        }
    }
    
    // 단계 변경 이벤트 처리
    public void HandleStageChanged(int stage)
    {
        // 처음 단계 변경 시 초기 위치 저장
        if (stage == 1 && !hasStoredInitialPosition)
        {
            StoreInitialPosition();
        }
        
        if (stage > 0 && stage <= maxStages && stageDistances != null)
        {
            // 배열 인덱스는 0부터 시작하므로 -1
            int index = Mathf.Clamp(stage - 1, 0, stageDistances.Length - 1);
            float targetDist = stageDistances[index];
            TriggerZoom(targetDist, stageDuration, stageEasing);
        }
    }
    
    // 줌 트리거
    public void TriggerZoom(float targetDist, float duration, EasingType easing)
    {
        if (positionComposer != null)
        {
            isZooming = true;
            zoomTimer = 0f;
            startDistance = positionComposer.CameraDistance;
            targetDistance = Mathf.Clamp(targetDist, minDistance, maxDistance);
            zoomDuration = duration;
            currentEasing = easing;
        }
    }
    
    // 줌 거리 직접 설정
    private void SetZoomDistance(float distance)
    {
        float clampedDistance = Mathf.Clamp(distance, minDistance, maxDistance);
        positionComposer.CameraDistance = clampedDistance;
        
        // 이벤트 발생
        OnZoomChanged?.Invoke(clampedDistance);
    }
    
    // 초기 위치가 저장되어 있는지 확인
    public bool HasInitialPosition()
    {
        return hasStoredInitialPosition;
    }
    
    // 현재 카메라 거리 반환
    public float GetCurrentZoomDistance()
    {
        return positionComposer != null ? positionComposer.CameraDistance : 0f;
    }
    
    // 저장된 초기 거리 반환
    public float GetInitialDistance()
    {
        return initialDistance;
    }
}