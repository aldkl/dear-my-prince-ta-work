using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Unity.Cinemachine;
using DG.Tweening;
using LogSystem;
using UnityEngine.Events;
using UnityEngine.Playables;
using UnityEngine.Timeline;

public class CameraManager : MonoBehaviourSingleton<CameraManager>
{
    // --- 외부에서 쓰던 컷신 ID ---
    public enum CutsceneId : int
    {
        Prologue = 0,
        Catch = 1, //2스테에서는 보스
        Nuovo = 2,
        Rest = 3,
        Ailuno = 4,
        Wave = 5,
        Teleport = 6,
        AmusementEntrance = 7,
        BossEntrance = 8,
        BossEnd = 9,
        Ending =10,
        // 필요시 추가
    }

    [Header("CineMachine (필수)")]
    [SerializeField] private CinemachineCamera virtualCamera;
    private CinemachineTargetGroup targetGroup;
    private CinemachinePositionComposer composer;
    private CinemachineConfiner3D confiner;
    
    [Header("Dependencies")]
    [SerializeField] private DialogueManager dialogueManager;

    [Header("Settings")]
    [SerializeField] private CameraSettings defaultSettings;
    [SerializeField] private CameraSettings currentSettings;   // 외부 호환을 위해 남김 (GetReCurrentSettings)
    [SerializeField] private CameraSettings previousSettings;  // 외부 호환을 위해 남김 (GetPreviousSetting)
    public  CameraSettings zsplineSetting;

    [Header("Confiner (전환 정책)")]
    [SerializeField] private bool  preferSmallerVolume   = true;
    [SerializeField] private float rebindDelayOneFrame   = 0.0f;
    [SerializeField] private float hysteresisDelay       = 0.3f;

    [Header("---Cutscene (데이터)---")]
    [SerializeField] private TimelineAsset[] cutsceneTimelines;    // 인덱스 = CutsceneId
    [SerializeField] private PlayableDirector cutsceneDirector;    // 씬에 부착된 Director
    [SerializeField] private GameObject      cutscenePlayer;       // 컷신 배우(종료 시 비활성)
    [SerializeField] private DirectorWrapMode wrapModeOnPlay = DirectorWrapMode.None;

    [Header("Player Visibility (렌더러만 끄기)")]
    [SerializeField] private bool      hideByRenderers    = true;
    [SerializeField] private LayerMask extraRendererLayers;
    [SerializeField] private float     extraSearchRadius  = 12f;
    [SerializeField] private bool      copyRotationOnReturn = true;
    [SerializeField] private bool      zeroVelocityOnReturn = true;

    // ---- TargetGroup 가중치 트윈은 매니저에 유지 (기존 동작 유지) ----
    private readonly Dictionary<Transform, CinemachineTargetGroup.Target> targetDict = new();
    private readonly HashSet<Transform> removingTargets = new();
    private readonly List<Tweener> activeTweeners = new();

    // ---- 서비스 인스턴스 ----
    private CameraCutsceneService  _cutsceneService;
    private CameraSettingsService  settingsSvc;
    private CameraConfinerService  confinerSvc;

    public override void Init()
    {
        InitializeComponents();

        // 서비스 생성 (데이터/컴포넌트 주입)
        settingsSvc = new CameraSettingsService(composer, defaultSettings);

        _cutsceneService = new CameraCutsceneService(
            cutsceneDirector,
            dialogueManager,
            cutsceneTimelines,
            cutscenePlayer,
            wrapModeOnPlay,
            hideByRenderers,
            extraRendererLayers,
            extraSearchRadius,
            copyRotationOnReturn,
            zeroVelocityOnReturn
        );

        confinerSvc = new CameraConfinerService(
            owner: this,
            confiner: confiner,
            preferSmallerVolume: preferSmallerVolume,
            rebindDelayOneFrame: rebindDelayOneFrame,
            hysteresisDelay: hysteresisDelay
        );

        if (defaultSettings != null)
            settingsSvc.ApplySettings(defaultSettings);
    }

    private void InitializeComponents()
    {
        if (!virtualCamera)
        {
            virtualCamera = FindObjectOfType<CinemachineCamera>();
            if (!virtualCamera) { DevLog.LogError("씬에서 CinemachineCamera 를 찾을 수 없습니다!"); return; }
        }
        
        if (!dialogueManager)
        {
            dialogueManager = FindObjectOfType<DialogueManager>();
            if (!dialogueManager) { DevLog.LogWarning("씬에서 DialogueManager를 찾을 수 없습니다. 컷씬 중 다이얼로그가 필요하다면 할당해주세요."); }
        }

        composer = virtualCamera.GetComponent<CinemachinePositionComposer>();
        if (!composer) { DevLog.LogError("가상 카메라에 CinemachinePositionComposer 가 없습니다!"); return; }

        confiner = virtualCamera.GetComponent<CinemachineConfiner3D>();
        if (!confiner) { DevLog.LogError("가상 카메라에 CinemachineConfiner3D 가 없습니다!"); return; }

        targetGroup = GetComponent<CinemachineTargetGroup>()
                      ?? virtualCamera.GetComponent<CinemachineTargetGroup>()
                      ?? FindObjectOfType<CinemachineTargetGroup>();
        if (!targetGroup)
        {
            DevLog.LogError("씬에 CinemachineTargetGroup 이 없습니다! (CameraManager 또는 VCam 또는 씬 어디든 하나 필요)");
            return;
        }
        if (virtualCamera.Follow != targetGroup.transform)
            virtualCamera.Follow = targetGroup.transform;

        if (!cutsceneDirector)
        {
            cutsceneDirector = GetComponent<PlayableDirector>();
            if (!cutsceneDirector) { DevLog.LogError("PlayableDirector 가 없습니다!"); return; }
        }
    }

    // ====================== 외부 공개 API (기존 시그니처 유지) ======================

    // --- Cutscene ---
    public bool PlayCutscene(
        CutsceneId id,
        GameObject playerRoot,
        Transform endTeleportPoint,
        bool useFade, float fadeOut, float fadeWait, float fadeIn,
        UnityEvent onFinished = null,
        List<CutscenePausePoint> pausePoints = null,
        string endDialogueText = null)
        => _cutsceneService != null && _cutsceneService.Play(
            id, playerRoot, endTeleportPoint,
            useFade, fadeOut, fadeWait, fadeIn, 
            onFinished, pausePoints, endDialogueText
        );

    public void CutSceneEnd()
    {
        _cutsceneService.OnCutSceneEnd();
    }

    public void TriggerCutscenePause()
    {
        if (_cutsceneService != null)
        {
            _cutsceneService.HandlePauseRequest();
        }
    }
    
    
    // --- Settings ---
    public void ApplySettings(CameraSettings settings, float duration = -1)
    {
        settingsSvc.ApplySettings(settings, duration);
        currentSettings = settings;                // 외부 호환용 저장
        previousSettings = settingsSvc.GetPrevious();
    }
    public void SetpreviousSetting(CameraSettings prev) => previousSettings = prev; // 호환용
    public CameraSettings GetPreviousSetting() => settingsSvc.GetPrevious();
    public CameraSettings GetReCurrentSettings() => settingsSvc.GetCurrent();
    public CameraSettings GetCurrentSettings() => settingsSvc.GetCurrent();

    // 세부 파라미터(바이어스/데드/소프트존)도 서비스로 위임
    public void SetDeadZone(float w, float h, float duration = -1, AnimationCurve curve = null)
        => settingsSvc.SetDeadZone(w, h, duration, curve);
    public void SetSoftZone(float w, float h, float duration = -1, AnimationCurve curve = null)
        => settingsSvc.SetSoftZone(w, h, duration, curve);
    public void SetBias(float x, float y, float duration = -1, AnimationCurve curve = null)
        => settingsSvc.SetBias(x, y, duration, curve);

    
    
    // --- Confiner ---
    
    public void SetConfinerBox(BoxCollider box) => confinerSvc.SetConfiner(box);
    public void NotifyEnter(CameraConfinersBox box) => confinerSvc.NotifyEnter(box);
    public void NotifyExit(CameraConfinersBox box) => confinerSvc.NotifyExit(box);

    
    // --- TargetGroup (기존 동작 그대로 유지) ---
    
    private bool EnsureTargetGroupBound()
    {
        if (!targetGroup)
        {
            targetGroup = GetComponent<CinemachineTargetGroup>()
                          ?? virtualCamera?.GetComponent<CinemachineTargetGroup>()
                          ?? FindObjectOfType<CinemachineTargetGroup>();
        }
        if (!targetGroup || !virtualCamera) return false;

        if (virtualCamera.Follow != targetGroup.transform)
            virtualCamera.Follow = targetGroup.transform;

        return true;
    }
    
    
    public void AddTarget(Transform target, float radius = 0.5f, float weight = -1, float duration = 0.5f)
    {
        if (!EnsureTargetGroupBound()) { DevLog.LogError("TargetGroup/Follow not ready"); return; }
        if (!target) return;
        if (targetDict.ContainsKey(target)) return;

        float actualWeight = weight;
        CinemachineTargetGroup.Target newTarget = new()
        {
            Object = target,
            Weight = duration <= 0 ? actualWeight : 0f,
            Radius = radius
        };
        targetDict.Add(target, newTarget);
        targetGroup.Targets.Add(newTarget);

        if (duration > 0) UpdateTargetWeight(target, duration, actualWeight, false);
    }

    public void RemoveTarget(Transform target, float duration = 0.5f)
    {
        if (!target || !targetDict.ContainsKey(target)) return;
        if (removingTargets.Contains(target)) return;

        if (duration <= 0)
        {
            var del = targetDict[target];
            targetGroup.Targets.Remove(del);
            targetDict.Remove(target);
        }
        else
        {
            removingTargets.Add(target);
            UpdateTargetWeight(target, duration, 0, true);
        }
    }

    public void RemoveAllTargets(float duration = 0.5f)
    {
        var copy = new List<Transform>(targetDict.Keys);
        foreach (var t in copy) RemoveTarget(t, duration);
    }

    public bool UpdateTargetWeight(Transform target, float duration, float weight, bool isEndDel)
    {
        if (!target || !targetDict.ContainsKey(target)) return false;

        var cur = targetDict[target];
        if (duration <= 0)
        {
            cur.Weight = weight;
            targetDict[target] = cur;

            if (weight <= 0.1f && isEndDel)
            {
                targetGroup.Targets.Remove(cur);
                targetDict.Remove(target);
            }
            return true;
        }

        string id = "Target_" + target.GetInstanceID();
        if (IsTweenRunningForTarget(id)) return false;

        float start = cur.Weight;
        Tweener tw = DOTween.To(() => start, w =>
        {
            if (targetDict.ContainsKey(target))
            {
                cur.Weight = w;
                targetDict[target] = cur;
            }
        }, weight, duration)
        .SetEase(defaultSettings ? defaultSettings.targetCurve : null)
        .SetId(id)
        .OnComplete(() =>
        {
            if (weight <= 0.1f && isEndDel && targetDict.ContainsKey(target))
            {
                var toRemove = targetDict[target];
                targetGroup.Targets.Remove(toRemove);
                targetDict.Remove(target);
                removingTargets.Remove(target);
            }
            DelTweener(id);
        });

        AddTweener(tw);
        return true;
    }

    public void SetSoloTarget(Transform target, float duration = 0.5f)
    {
        if (!target) return;
        foreach (var kv in targetDict.ToArray())
        {
            if (kv.Key == target) UpdateTargetWeight(target, duration, 1f, false);
            else UpdateTargetWeight(kv.Key, duration, 0f, false);
        }
    }

    private GameObject FindDefaultPlayer()
    {
        var go = GameObject.FindGameObjectWithTag("Player");
        return go ? go.transform.root.gameObject : null;
    }

    // ---- TargetGroup tween 관리용(기존 로직 유지) ----
    private void AddTweener(Tweener t) => activeTweeners.Add(t);
    private void DelTweener(string targetId)
    {
        foreach (var tw in activeTweeners.ToList())
            if (tw.ToString().Contains(targetId))
                activeTweeners.Remove(tw);
    }
    private bool IsTweenRunningForTarget(string targetId)
    {
        foreach (var tw in activeTweeners)
            if (tw.ToString().Contains(targetId) && tw.IsActive() && !tw.IsComplete())
                return true;
        return false;
    }
}
