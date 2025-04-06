using UnityEngine;
using System;

public class MouseShakeDetector : MonoBehaviourSingleton<MouseShakeDetector>
{
    [Header("Shake Detection")]
    public float shakeThreshold = 5f;          // 움직임이 유효한 흔들림으로 간주되는 임계값
    public float directionChangeThreshold = 0.5f; // 방향 변화로 간주되는 임계값
    
    [Header("Reset Settings")]
    public float resetDelayAfterMaxStage = 0.5f; // 최대 단계 달성 후 계속 흔들 경우 리셋까지의 지연 시간
    public float resetTransitionTime = 0.3f;    // 리셋되고 1단계로 전환되는 시간
    
    // 이벤트
    public event Action OnTrackingStarted;         // 추적 시작 시 발생하는 이벤트
    public event Action OnTrackingEnded;           // 추적 종료 시 발생하는 이벤트
    public event Action<float> OnShakeDetected;    // 흔들림 감지 시 발생하는 이벤트 (강도 전달)
    
    // 내부 상태 변수
    private bool isTracking = false;
    private Vector3 lastMousePosition;
    private float shakeTimer = 0f;
    private int directionChanges = 0;
    
    // 리셋 관련 변수
    private bool isResetting = false;
    private float resetTimer = 0f;
    
    void Update()
    {
    }
    
    private void StartTracking()
    {
        isTracking = true;
        lastMousePosition = Input.mousePosition;
        shakeTimer = 0f;
        directionChanges = 0;
        isResetting = false;
        resetTimer = 0f;
        
        // 추적 시작 이벤트 발생
        OnTrackingStarted?.Invoke();
    }
    
    private void StopTracking()
    {
        if (isTracking)
        {
            isTracking = false;
            
            // 추적 종료 이벤트 발생
            OnTrackingEnded?.Invoke();
            
            // 리셋 상태 초기화
            isResetting = false;
            resetTimer = 0f;
        }
    }
    
    private void DetectShaking()
    {
        // 마우스 움직임 감지
        Vector3 currentMousePosition = Input.mousePosition;
        Vector3 delta = currentMousePosition - lastMousePosition;
        
        // 흔들림 감지 이벤트 발생 (강도 전달)
        OnShakeDetected?.Invoke(delta.magnitude);
        
        // 시간 누적
        shakeTimer += Time.deltaTime;
        
        lastMousePosition = currentMousePosition;
    }
    
    private void HandleMaxStageReset()
    {
        // SummonManager로부터 최대 단계에서의 타이머 값을 가져옴
        float maxStageTimer = SummonManager.Instance.GetMaxStageTimer();
        
        if (maxStageTimer >= resetDelayAfterMaxStage)
        {
            // 리셋 상태로 전환
            isResetting = true;
            resetTimer = 0f;
            
            Debug.Log("최대 단계 달성 후 계속 흔들어서 리셋 시작됨");
        }
    }
    
    // 리셋 후 1단계로 전환 처리
    private void HandleResetTransition()
    {
        // 리셋 타이머 증가
        resetTimer += Time.deltaTime;
        
        // 계속 흔들림 감지는 유지
        DetectShaking();
        
        // 리셋 전환 시간이 지나면
        if (resetTimer >= resetTransitionTime)
        {
            // 리셋 완료
            isResetting = false;
            resetTimer = 0f;
            
            // SummonManager에 리셋 완료 알림
            SummonManager.Instance.ResetToStageOne();
            
            Debug.Log("리셋 완료, 1단계로 전환됨");
        }
    }
    
    // 현재 추적 중인지 여부
    public bool IsTracking()
    {
        return isTracking;
    }
    
    // 추적 시간 반환
    public float GetShakeTime()
    {
        return shakeTimer;
    }
    
    // 방향 변경 횟수 반환
    public int GetDirectionChanges()
    {
        return directionChanges;
    }
    
    // 리셋 상태 반환
    public bool IsResetting()
    {
        return isResetting;
    }
    
    // 트래킹 타이머 리셋
    public void ResetShakeTimer()
    {
        shakeTimer = 0f;
    }
}