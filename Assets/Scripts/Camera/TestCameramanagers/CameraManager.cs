using System;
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
    
    private CinemachineTargetGroup targetGroup;  // 여러 타겟을 그룹화하는 시네머신 컴포넌트
    private CinemachinePositionComposer composer;  // 카메라 구도를 제어하는 시네머신 컴포넌트
    private CinemachineConfiner3D confiner;
    private Dictionary<Transform, CinemachineTargetGroup.Target> targetDict = new Dictionary<Transform, CinemachineTargetGroup.Target>();  // 타겟 참조 관리 딕셔너리
    private List<Tweener> activeTweeners = new List<Tweener>();   // 활성화된 트윈 애니메이션 목록
    
    
    
    
    
    
    /// <summary>
    /// 싱글톤 초기화 메서드
    /// </summary>
    public override void Init()
    {
        InitializeComponents();
        
        Debug.Log("TESTRSTSEST" + composer);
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

        Debug.Log("TESTRSTSEST" + composer);
        composer = virtualCamera.gameObject.GetComponent<CinemachinePositionComposer>();
        if (composer == null)
        {
            Debug.LogError("가상 카메라에 Composer 컴포넌트가 없습니다!");
            return;
        }
        confiner = virtualCamera.gameObject.GetComponent<CinemachineConfiner3D>();
        if (confiner == null)
        {
            Debug.LogError("가상 카메라에 confiner 컴포넌트가 없습니다!");
            return;
        }

        targetGroup = GetComponent<CinemachineTargetGroup>();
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
    
    //---------------------------------------------------------------------------------------------------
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
        // 하드 리밋 설정
        composer.Composition.HardLimits.Enabled = true;
        composer.Composition.HardLimits.Size = new Vector2(
            settings.hardLimitsWidth,
            settings.hardLimitsHeight
        );
        
        // 데드존 설정
        composer.Composition.DeadZone.Enabled = true;
        composer.Composition.DeadZone.Size = new Vector2(
            settings.deadZoneWidth,
            settings.deadZoneHeight
        );
        
        // 스크린 포지션(바이어스) 설정
        composer.Composition.ScreenPosition = new Vector2(
            settings.biasX,
            settings.biasY
        );
        
        composer.TargetOffset = settings.targetOffset;
        composer.CenterOnActivate = settings.centerOnActivate;
    }
    
    /// <summary>
    /// Composer 설정을 부드럽게 전환하여 적용
    /// </summary>
    /// <param name="settings">적용할 설정</param>
    /// <param name="duration">전환 시간</param>
    /// <param name="curve">전환 애니메이션 커브</param>
    private void ApplyComposerSettingsSmooth(CameraSettings.PositionComposerSettings settings, float duration, AnimationCurve curve)
    {
        // 현재 설정 가져오기
        Vector2 currentDeadZoneSize = composer.Composition.DeadZone.Size;
        Vector2 currentScreenPosition = composer.Composition.ScreenPosition;
        
        // 데드존 너비/높이 트윈
        AddTweener(DOTween.To(
            () => currentDeadZoneSize.x, 
            width => {
                var deadZone = composer.Composition.DeadZone;
                deadZone.Enabled = true;
                deadZone.Size = new Vector2(width, composer.Composition.DeadZone.Size.y);
            },
            settings.deadZoneWidth, 
            duration
        ).SetEase(curve));
        
        AddTweener(DOTween.To(
            () => currentDeadZoneSize.y, 
            height => {
                var deadZone = composer.Composition.DeadZone;
                deadZone.Enabled = true;
                deadZone.Size = new Vector2(composer.Composition.DeadZone.Size.x, height);
            },
            settings.deadZoneHeight, 
            duration
        ).SetEase(curve));
        
        // 스크린 포지션(바이어스) X/Y 트윈
        AddTweener(DOTween.To(
            () => currentScreenPosition.x, 
            biasX => {
                composer.Composition.ScreenPosition = new Vector2(
                    biasX, 
                    composer.Composition.ScreenPosition.y
                );
            },
            settings.biasX, 
            duration
        ).SetEase(curve));
        
        AddTweener(DOTween.To(
            () => currentScreenPosition.y, 
            biasY => {
                composer.Composition.ScreenPosition = new Vector2(
                    composer.Composition.ScreenPosition.x,
                    biasY
                );
            },
            settings.biasY, 
            duration
        ).SetEase(curve));
        
        // 하드 리밋 너비/높이 트윈
        Vector2 currentHardLimitsSize = composer.Composition.HardLimits.Size;
        
        AddTweener(DOTween.To(
            () => currentHardLimitsSize.x, 
            width => {
                var hardLimits = composer.Composition.HardLimits;
                hardLimits.Enabled = true;
                hardLimits.Size = new Vector2(width, composer.Composition.HardLimits.Size.y);
            },
            settings.hardLimitsWidth, 
            duration
        ).SetEase(curve));
        
        AddTweener(DOTween.To(
            () => currentHardLimitsSize.y, 
            height => {
                var hardLimits = composer.Composition.HardLimits;
                hardLimits.Enabled = true;
                hardLimits.Size = new Vector2(composer.Composition.HardLimits.Size.x, height);
            },
            settings.hardLimitsHeight, 
            duration
        ).SetEase(curve));
        
        // 타겟 오프셋 트윈
        AddTweener(DOTween.To(
            () => composer.TargetOffset,
            offset => composer.TargetOffset = offset,
            settings.targetOffset,
            duration
        ).SetEase(curve));
    }
    //------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------


    public void SetConfinerBox(BoxCollider box)
    {
        confiner.BoundingVolume = box;
    }
    
    
    
    
    
    
    
    
    
    
    
    
    
    
    
    
    //------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    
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
            composer.Composition.DeadZone.Enabled = true;
            composer.Composition.DeadZone.Size = new Vector2(width, height);
        }
        else
        {
            Vector2 currentSize = composer.Composition.DeadZone.Size;
            
            AddTweener(DOTween.To(
                () => currentSize.x, 
                w => {
                    var deadZone = composer.Composition.DeadZone;
                    deadZone.Enabled = true;
                    deadZone.Size = new Vector2(w, deadZone.Size.y);
                }, 
                width, actualDuration).SetEase(actualCurve));
                
            AddTweener(DOTween.To(
                () => currentSize.y, 
                h => {
                    var deadZone = composer.Composition.DeadZone;
                    deadZone.Enabled = true; 
                    deadZone.Size = new Vector2(deadZone.Size.x, h);
                }, 
                height, actualDuration).SetEase(actualCurve));
        }
    }
    
    /// <summary>
    /// 소프트존 설정 (새 Cinemachine 버전에서는 소프트존이 별도로 없어서 하드 리밋으로 대체)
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
            composer.Composition.HardLimits.Enabled = true;
            composer.Composition.HardLimits.Size = new Vector2(width, height);
        }
        else
        {
            Vector2 currentSize = composer.Composition.HardLimits.Size;
            
            AddTweener(DOTween.To(
                () => currentSize.x, 
                w => {
                    var hardLimits = composer.Composition.HardLimits;
                    hardLimits.Enabled = true;
                    hardLimits.Size = new Vector2(w, hardLimits.Size.y);
                }, 
                width, actualDuration).SetEase(actualCurve));
                
            AddTweener(DOTween.To(
                () => currentSize.y, 
                h => {
                    var hardLimits = composer.Composition.HardLimits;
                    hardLimits.Enabled = true;
                    hardLimits.Size = new Vector2(hardLimits.Size.x, h);
                }, 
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
            composer.Composition.ScreenPosition = new Vector2(biasX, biasY);
        }
        else
        {
            Vector2 currentScreenPosition = composer.Composition.ScreenPosition;
            
            AddTweener(DOTween.To(
                () => currentScreenPosition.x, 
                x => {
                    composer.Composition.ScreenPosition = new Vector2(
                        x, 
                        composer.Composition.ScreenPosition.y
                    );
                }, 
                biasX, actualDuration).SetEase(actualCurve));
                
            AddTweener(DOTween.To(
                () => currentScreenPosition.y, 
                y => {
                    composer.Composition.ScreenPosition = new Vector2(
                        composer.Composition.ScreenPosition.x,
                        y
                    );
                }, 
                biasY, actualDuration).SetEase(actualCurve));
        }
    }
    
    /// <summary>
    /// 현재 카메라 설정 가져오기
    /// </summary>
    /// <returns>현재 카메라 설정</returns>
    public CameraSettings GetCurrentSettings()
    {
        if (composer == null) return null;
        
        CameraSettings currentSettings = ScriptableObject.CreateInstance<CameraSettings>();
        
        // 새 Cinemachine 버전의 필드들에서 값을 가져옴
        Vector2 deadZoneSize = composer.Composition.DeadZone.Size;
        Vector2 hardLimitsSize = composer.Composition.HardLimits.Size;
        Vector2 screenPosition = composer.Composition.ScreenPosition;
        
        currentSettings.composerSettings.deadZoneWidth = deadZoneSize.x;
        currentSettings.composerSettings.deadZoneHeight = deadZoneSize.y;
        currentSettings.composerSettings.hardLimitsWidth = hardLimitsSize.x;
        currentSettings.composerSettings.hardLimitsHeight = hardLimitsSize.y;
        
        currentSettings.composerSettings.biasX = screenPosition.x;
        currentSettings.composerSettings.biasY = screenPosition.y;
        currentSettings.composerSettings.targetOffset = composer.TargetOffset;
        currentSettings.composerSettings.centerOnActivate = composer.CenterOnActivate;
        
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
}