/*using System;
using System.Collections.Generic;
using UnityEngine;
using Unity.Cinemachine;
using DG.Tweening;

/// <summary>
/// 카메라 설정과 효과를 관리하는 싱글톤 매니저 클래스
/// </summary>
public class CameraManager : MonoBehaviourSingleton<CameraManager>
{
    [SerializeField] private CinemachineCamera virtualCamera;     // 시네머신 가상 카메라
    [SerializeField] private CameraSettings defaultSettings;      // 기본 카메라 설정
    [SerializeField] private CinemachineTargetGroup targetGroup;  // 여러 타겟을 그룹화하는 시네머신 컴포넌트
    
    private CinemachinePositionComposer composer;  // 카메라 구도를 제어하는 시네머신 컴포넌트
    private Dictionary<Transform, CinemachineTargetGroup.Target> targetDict = new Dictionary<Transform, CinemachineTargetGroup.Target>();  // 타겟 참조 관리 딕셔너리
    private List<Tweener> activeTweeners = new List<Tweener>();   // 활성화된 트윈 애니메이션 목록
    
    /// <summary>
    /// 싱글톤 초기화 메서드
    /// </summary>
    public override void Init()
    {
        InitializeComponents();
        
        if (defaultSettings != null)
        {
            ApplySettings(defaultSettings);
        }
    }
    
    /// <summary>
    /// 카메라 관련 컴포넌트 초기화
    /// </summary>
    private void InitializeComponents()
    {
        if (virtualCamera == null)
        {
            virtualCamera = FindObjectOfType<CinemachineCamera>();
            if (virtualCamera == null)
            {
                Debug.LogError("씬에서 CinemachineVirtualCamera를 찾을 수 없습니다!");
                return;
            }
        }
        
        composer = virtualCamera.gameObject.GetComponent<CinemachinePositionComposer>();
        if (composer == null)
        {
            Debug.LogError("가상 카메라에 Composer 컴포넌트가 없습니다!");
            return;
        }
        
        if (targetGroup == null)
        {
            targetGroup = FindObjectOfType<CinemachineTargetGroup>();
            if (targetGroup == null)
            {
                GameObject targetGroupObj = new GameObject("CM Target Group");
                targetGroup = targetGroupObj.AddComponent<CinemachineTargetGroup>();
                DontDestroyOnLoad(targetGroupObj);
            }
            
            virtualCamera.Follow = targetGroup.transform;
            virtualCamera.LookAt = targetGroup.transform;
        }
    }
    
    /// <summary>
    /// 카메라 추적 타겟 추가
    /// </summary>
    /// <param name="target">추가할 대상 트랜스폼</param>
    /// <param name="weight">타겟 가중치 (-1은 기본값 사용)</param>
    /// <param name="radius">타겟 반경 (-1은 기본값 사용)</param>
    public void AddTarget(Transform target, float weight = -1, float radius = -1)
    {
        if (target == null) return;
        
        if (targetDict.ContainsKey(target))
        {
            Debug.Log($"타겟 {target.name}은(는) 이미 그룹에 존재합니다");
            return;
        }
        
        float actualWeight = weight >= 0 ? weight : 
            (defaultSettings != null ? defaultSettings.defaultTargetWeight : 1f);
        float actualRadius = radius >= 0 ? radius : 
            (defaultSettings != null ? defaultSettings.defaultTargetRadius : 1f);
        
        CinemachineTargetGroup.Target newTarget = new CinemachineTargetGroup.Target
        {
            Weight = actualWeight,
            Radius = actualRadius
        };
        
        targetDict.Add(target, newTarget);
        
        List<CinemachineTargetGroup.Target> targets = new List<CinemachineTargetGroup.Target>(targetGroup.m_Targets);
        targets.Add(newTarget);
        targetGroup.m_Targets = targets.ToArray();
    }
    
    /// <summary>
    /// 카메라 추적 타겟 제거
    /// </summary>
    /// <param name="target">제거할 대상 트랜스폼</param>
    public void RemoveTarget(Transform target)
    {
        if (target == null || !targetDict.ContainsKey(target)) return;
    
        // 먼저 해당 타겟과 일치하는 항목의 인덱스를 찾습니다
        List<CinemachineTargetGroup.Target> targets = new List<CinemachineTargetGroup.Target>(targetGroup.m_Targets);
        int removeIndex = -1;
    
        for(int i = 0; i < targets.Count; i++)
        {
            // 리플렉션으로 transform 필드에 접근해 비교합니다
            var targetField = typeof(CinemachineTargetGroup.Target).GetField("transform");
            if (targetField != null)
            {
                if ((Transform)targetField.GetValue(targets[i]) == target)
                {
                    removeIndex = i;
                    break;
                }
            }
        }
    
        // 인덱스를 찾았으면 제거
        if (removeIndex >= 0)
        {
            targets.RemoveAt(removeIndex);
            targetGroup.m_Targets = targets.ToArray();
        }
    
        targetDict.Remove(target);
    }
    
    /// <summary>
    /// 타겟의 가중치 업데이트
    /// </summary>
    /// <param name="target">업데이트할 타겟</param>
    /// <param name="weight">새 가중치 값</param>
    /// <param name="duration">전환 시간 (0 이하는 즉시 적용)</param>
    public void UpdateTargetWeight(Transform target, float weight, float duration = 0)
    {
        if (target == null || !targetDict.ContainsKey(target)) return;
        
        CinemachineTargetGroup.Target currentTarget = targetDict[target];
        
        if (duration <= 0)
        {
            currentTarget.Weight = weight;
            targetDict[target] = currentTarget;
            UpdateTargetGroup();
        }
        else
        {
            float startWeight = currentTarget.Weight;
            
            Tweener tweener = DOTween.To(() => startWeight, 
                w => {
                    currentTarget.Weight = w;
                    targetDict[target] = currentTarget;
                    UpdateTargetGroup();
                }, 
                weight, duration)
                .SetEase(defaultSettings != null ? defaultSettings.transitionSettings.transitionCurve : null);
            
            AddTweener(tweener);
        }
    }
    
    /// <summary>
    /// 하나의 타겟만 활성화하고 나머지는 비활성화
    /// </summary>
    /// <param name="target">단독으로 활성화할 타겟</param>
    /// <param name="duration">전환 시간</param>
    public void SetSoloTarget(Transform target, float duration = 0.5f)
    {
        if (target == null) return;
        
        foreach (var kvp in targetDict)
        {
            if (kvp.Key == target)
            {
                UpdateTargetWeight(target, 1f, duration);
            }
            else
            {
                UpdateTargetWeight(kvp.Key, 0f, duration);
            }
        }
    }
    
    /// <summary>
    /// 타겟 그룹 설정 업데이트
    /// </summary>
    private void UpdateTargetGroup()
    {
        List<CinemachineTargetGroup.Target> targets = new List<CinemachineTargetGroup.Target>();
        foreach (var kvp in targetDict)
        {
            targets.Add(kvp.Value);
        }
        targetGroup.m_Targets = targets.ToArray();
    }
    
    /// <summary>
    /// 카메라 설정 적용
    /// </summary>
    /// <param name="settings">적용할 카메라 설정</param>
    /// <param name="duration">전환 시간 (-1은 설정 내 기본값 사용)</param>
    public void ApplySettings(CameraSettings settings, float duration = -1)
    {
        if (settings == null || composer == null) return;
        
        float actualDuration = duration >= 0 ? duration : settings.transitionSettings.duration;
        
        StopAllTweens();
        
        var composerSettings = settings.composerSettings;
        
        if (actualDuration <= 0)
        {
            ApplyComposerSettingsImmediate(composerSettings);
        }
        else
        {
            ApplyComposerSettingsSmooth(composerSettings, actualDuration, settings.transitionSettings.transitionCurve);
        }
    }
    
    /// <summary>
    /// Composer 설정을 즉시 적용
    /// </summary>
    /// <param name="settings">적용할 설정</param>
    private void ApplyComposerSettingsImmediate(CameraSettings.PositionComposerSettings settings)
    {
        composer.DeadZoneWidth = settings.hardLimitsWidth;
        composer.m_DeadZoneHeight = settings.hardLimitsHeight;
        composer.m_SoftZoneWidth = settings.DeadZoneWidth;
        composer.m_SoftZoneHeight = settings.softZoneHeight;
        composer.m_BiasX = settings.biasX;
        composer.m_BiasY = settings.biasY;
        composer.m_CenterOnActivate = settings.centerOnActivate;
        
        // Cinemachine 3.x에서는 별도의 Damping 속성이 없으므로 이 부분을 제거
    }
    
    /// <summary>
    /// Composer 설정을 부드럽게 전환하여 적용
    /// </summary>
    /// <param name="settings">적용할 설정</param>
    /// <param name="duration">전환 시간</param>
    /// <param name="curve">전환 애니메이션 커브</param>
    private void ApplyComposerSettingsSmooth(CameraSettings.PositionComposerSettings settings, float duration, AnimationCurve curve)
    {
        AddTweener(DOTween.To(() => composer.m_DeadZoneWidth, x => composer.m_DeadZoneWidth = x, 
            settings.deadZoneWidth, duration).SetEase(curve));
            
        AddTweener(DOTween.To(() => composer.m_DeadZoneHeight, x => composer.m_DeadZoneHeight = x, 
            settings.deadZoneHeight, duration).SetEase(curve));
            
        AddTweener(DOTween.To(() => composer.m_SoftZoneWidth, x => composer.m_SoftZoneWidth = x, 
            settings.softZoneWidth, duration).SetEase(curve));
            
        AddTweener(DOTween.To(() => composer.m_SoftZoneHeight, x => composer.m_SoftZoneHeight = x, 
            settings.softZoneHeight, duration).SetEase(curve));
            
        AddTweener(DOTween.To(() => composer.m_BiasX, x => composer.m_BiasX = x, 
            settings.biasX, duration).SetEase(curve));
            
        AddTweener(DOTween.To(() => composer.m_BiasY, x => composer.m_BiasY = x, 
            settings.biasY, duration).SetEase(curve));
            
        // Cinemachine 3.x에서는 별도의 Damping 속성이 없으므로 이 부분을 제거
    }
    
    /// <summary>
    /// 데드존 설정
    /// </summary>
    /// <param name="width">가로 크기</param>
    /// <param name="height">세로 크기</param>
    /// <param name="duration">전환 시간</param>
    /// <param name="curve">전환 애니메이션 커브</param>
    public void SetDeadZone(float width, float height, float duration = -1, AnimationCurve curve = null)
    {
        if (composer == null) return;
        
        float actualDuration = duration >= 0 ? duration : 
            (defaultSettings != null ? defaultSettings.transitionSettings.duration : 0.5f);
            
        AnimationCurve actualCurve = curve ?? 
            (defaultSettings != null ? defaultSettings.transitionSettings.transitionCurve : null);
        
        StopTweensAffecting("DeadZone");
        
        if (actualDuration <= 0)
        {
            composer.m_DeadZoneWidth = width;
            composer.m_DeadZoneHeight = height;
        }
        else
        {
            AddTweener(DOTween.To(() => composer.m_DeadZoneWidth, x => composer.m_DeadZoneWidth = x, 
                width, actualDuration).SetEase(actualCurve));
                
            AddTweener(DOTween.To(() => composer.m_DeadZoneHeight, x => composer.m_DeadZoneHeight = x, 
                height, actualDuration).SetEase(actualCurve));
        }
    }
    
    /// <summary>
    /// 소프트존 설정
    /// </summary>
    /// <param name="width">가로 크기</param>
    /// <param name="height">세로 크기</param>
    /// <param name="duration">전환 시간</param>
    /// <param name="curve">전환 애니메이션 커브</param>
    public void SetSoftZone(float width, float height, float duration = -1, AnimationCurve curve = null)
    {
        if (composer == null) return;
        
        float actualDuration = duration >= 0 ? duration : 
            (defaultSettings != null ? defaultSettings.transitionSettings.duration : 0.5f);
            
        AnimationCurve actualCurve = curve ?? 
            (defaultSettings != null ? defaultSettings.transitionSettings.transitionCurve : null);
        
        StopTweensAffecting("SoftZone");
        
        if (actualDuration <= 0)
        {
            composer.m_SoftZoneWidth = width;
            composer.m_SoftZoneHeight = height;
        }
        else
        {
            AddTweener(DOTween.To(() => composer.m_SoftZoneWidth, x => composer.m_SoftZoneWidth = x, 
                width, actualDuration).SetEase(actualCurve));
                
            AddTweener(DOTween.To(() => composer.m_SoftZoneHeight, x => composer.m_SoftZoneHeight = x, 
                height, actualDuration).SetEase(actualCurve));
        }
    }
    
    /// <summary>
    /// 화면 바이어스(편향) 설정
    /// </summary>
    /// <param name="biasX">X축 바이어스</param>
    /// <param name="biasY">Y축 바이어스</param>
    /// <param name="duration">전환 시간</param>
    /// <param name="curve">전환 애니메이션 커브</param>
    public void SetBias(float biasX, float biasY, float duration = -1, AnimationCurve curve = null)
    {
        if (composer == null) return;
        
        float actualDuration = duration >= 0 ? duration : 
            (defaultSettings != null ? defaultSettings.transitionSettings.duration : 0.5f);
            
        AnimationCurve actualCurve = curve ?? 
            (defaultSettings != null ? defaultSettings.transitionSettings.transitionCurve : null);
        
        StopTweensAffecting("Bias");
        
        if (actualDuration <= 0)
        {
            composer.m_BiasX = biasX;
            composer.m_BiasY = biasY;
        }
        else
        {
            AddTweener(DOTween.To(() => composer.m_BiasX, x => composer.m_BiasX = x, 
                biasX, actualDuration).SetEase(actualCurve));
                
            AddTweener(DOTween.To(() => composer.m_BiasY, x => composer.m_BiasY = x, 
                biasY, actualDuration).SetEase(actualCurve));
        }
    }
    
    // Damping 관련 메서드 제거
    
    /// <summary>
    /// 현재 카메라 설정 가져오기
    /// </summary>
    /// <returns>현재 카메라 설정</returns>
    public CameraSettings GetCurrentSettings()
    {
        if (composer == null) return null;
        
        CameraSettings currentSettings = ScriptableObject.CreateInstance<CameraSettings>();
        
        currentSettings.composerSettings.deadZoneWidth = composer.m_DeadZoneWidth;
        currentSettings.composerSettings.deadZoneHeight = composer.m_DeadZoneHeight;
        currentSettings.composerSettings.softZoneWidth = composer.m_SoftZoneWidth;
        currentSettings.composerSettings.softZoneHeight = composer.m_SoftZoneHeight;
        currentSettings.composerSettings.biasX = composer.m_BiasX;
        currentSettings.composerSettings.biasY = composer.m_BiasY;
        currentSettings.composerSettings.centerOnActivate = composer.m_CenterOnActivate;
        // Damping 속성 제거
        
        if (defaultSettings != null)
        {
            currentSettings.transitionSettings = defaultSettings.transitionSettings;
            currentSettings.defaultTargetWeight = defaultSettings.defaultTargetWeight;
            currentSettings.defaultTargetRadius = defaultSettings.defaultTargetRadius;
        }
        
        return currentSettings;
    }
    
    /// <summary>
    /// 트윈 애니메이션 추가 및 관리
    /// </summary>
    /// <param name="tweener">추가할 트윈 애니메이션</param>
    private void AddTweener(Tweener tweener)
    {
        activeTweeners.Add(tweener);
        tweener.OnComplete(() => activeTweeners.Remove(tweener));
    }
    
    /// <summary>
    /// 특정 속성에 영향을 주는 모든 트윈 애니메이션 중지
    /// </summary>
    /// <param name="propertyName">중지할 속성 이름</param>
    private void StopTweensAffecting(string propertyName)
    {
        foreach (var tweener in activeTweeners.ToArray())
        {
            if (tweener.ToString().Contains(propertyName))
            {
                tweener.Kill();
                activeTweeners.Remove(tweener);
            }
        }
    }
    
    /// <summary>
    /// 모든 트윈 애니메이션 중지
    /// </summary>
    private void StopAllTweens()
    {
        foreach (var tweener in activeTweeners)
        {
            tweener.Kill();
        }
        activeTweeners.Clear();
    }
}*/