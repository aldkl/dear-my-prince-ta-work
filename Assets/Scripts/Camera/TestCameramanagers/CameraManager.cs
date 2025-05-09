using System;
using System.Collections.Generic;
using UnityEngine;
using Unity.Cinemachine;
using DG.Tweening;

public class CameraManager : MonoBehaviourSingleton<CameraManager>
{
    [SerializeField] private CinemachineVirtualCamera virtualCamera;
    [SerializeField] private CameraSettings defaultSettings;
    [SerializeField] private CinemachineTargetGroup targetGroup;
    
    private CinemachineComposer composer;
    private Dictionary<Transform, CinemachineTargetGroup.Target> targetDict = new Dictionary<Transform, CinemachineTargetGroup.Target>();
    private List<Tweener> activeTweeners = new List<Tweener>();
    
    public override void Init()
    {
        InitializeComponents();
        
        if (defaultSettings != null)
        {
            ApplySettings(defaultSettings);
        }
    }
    
    private void InitializeComponents()
    {
        if (virtualCamera == null)
        {
            virtualCamera = FindObjectOfType<CinemachineVirtualCamera>();
            if (virtualCamera == null)
            {
                Debug.LogError("No CinemachineVirtualCamera found in the scene!");
                return;
            }
        }
        
        composer = virtualCamera.GetCinemachineComponent<CinemachineComposer>();
        if (composer == null)
        {
            Debug.LogError("Virtual Camera doesn't have a Composer component!");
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
    
    public void AddTarget(Transform target, float weight = -1, float radius = -1)
    {
        if (target == null) return;
        
        if (targetDict.ContainsKey(target))
        {
            Debug.Log($"Target {target.name} already exists in the group");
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
    
    private void UpdateTargetGroup()
    {
        List<CinemachineTargetGroup.Target> targets = new List<CinemachineTargetGroup.Target>();
        foreach (var kvp in targetDict)
        {
            targets.Add(kvp.Value);
        }
        targetGroup.m_Targets = targets.ToArray();
    }
    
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
    
    private void ApplyComposerSettingsImmediate(CameraSettings.PositionComposerSettings settings)
    {
        composer.m_DeadZoneWidth = settings.deadZoneWidth;
        composer.m_DeadZoneHeight = settings.deadZoneHeight;
        composer.m_SoftZoneWidth = settings.softZoneWidth;
        composer.m_SoftZoneHeight = settings.softZoneHeight;
        composer.m_BiasX = settings.biasX;
        composer.m_BiasY = settings.biasY;
        composer.m_CenterOnActivate = settings.centerOnActivate;
        
        // Cinemachine 3.x에서는 별도의 Damping 속성이 없으므로 이 부분을 제거
    }
    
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
    
    private void AddTweener(Tweener tweener)
    {
        activeTweeners.Add(tweener);
        tweener.OnComplete(() => activeTweeners.Remove(tweener));
    }
    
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
    
    private void StopAllTweens()
    {
        foreach (var tweener in activeTweeners)
        {
            tweener.Kill();
        }
        activeTweeners.Clear();
    }
}