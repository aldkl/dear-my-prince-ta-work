using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Unity.Cinemachine;
using DG.Tweening;
using LogSystem;
using UnityEngine.Playables;
using UnityEngine.Timeline;

/// <summary>
/// 카메라 설정과 효과를 관리하는 싱글톤 매니저 클래스
/// </summary>
public class CameraManager : MonoBehaviourSingleton<CameraManager>
{
    public enum CutsceneId : int
    {
        Prologue = 0,
        BossEntrance = 1,
        // 필요에 맞게 추가
    }


    [SerializeField] private CinemachineCamera virtualCamera; // 시네머신 가상 카메라
    [SerializeField] private CameraSettings defaultSettings; // 기본 카메라 설정
    [SerializeField] private CameraSettings currentSettings; // 현재 카메라 설정
    [SerializeField] private CameraSettings previousSettings; // 전 카메라 설정

    private readonly List<CameraConfinersBox> _activeBoxes = new();
    [SerializeField] private bool preferSmallerVolume = true; // 동심원형 구역처럼 '안쪽(작은) 박스' 우선
    [SerializeField] private float rebindDelayOneFrame = 0.0f; // 0프레임(동일 프레임) 교체. 필요시 1프레임 지연도 가능


    public CameraSettings zsplineSetting; // Z 카메라 설정

    private CinemachineTargetGroup targetGroup; // 여러 타겟을 그룹화하는 시네머신 컴포넌트
    private CinemachinePositionComposer composer; // 카메라 구도를 제어하는 시네머신 컴포넌트
    private CinemachineConfiner3D confiner;

    //박스 예외처리를 위한 구조
    private CameraConfinersBox currentBox;
    private Coroutine switchCoroutine;
    private float hysteresisDelay = 0.3f; // 전환 지연 시간 (조정 가능)

    private Dictionary<Transform, CinemachineTargetGroup.Target> targetDict =
        new Dictionary<Transform, CinemachineTargetGroup.Target>(); // 타겟 참조 관리 딕셔너리

    private HashSet<Transform> removingTargets = new HashSet<Transform>(); // 삭제 중인 타겟을 추적하는 딕셔너리 추가

    private List<Tweener> activeTweeners = new List<Tweener>(); // 활성화된 트윈 애니메이션 목록

    private readonly List<(Renderer r, bool wasEnabled)> rendererCache = new();
    private GameObject currentPlayerRoot;
    private Rigidbody currentPlayerRb;
    private bool subscribed;
    private bool isPlaying;

    [Header("---Cutscene---")] [SerializeField]
    private TimelineAsset[] cutsceneTimelines; // 인덱스=CutsceneId

    [SerializeField] private PlayableDirector cutsceneDirector;

    [Header("Director & Timelines")] [SerializeField]
    private DirectorWrapMode wrapModeOnPlay = DirectorWrapMode.None; // Hold 때문에 붙잡히는 문제 회피

    [Header("Player & Cutscene Actor")] [SerializeField]
    private GameObject cutscenePlayer; // 컷신용 배우(종료 시 위치/회전 복사 후 비활성화)

    [SerializeField] private bool copyRotationOnReturn = true;
    [SerializeField] private bool zeroVelocityOnReturn = true;

    [Header("Player Visibility (렌더러만 끄기)")] [SerializeField]
    private bool hideByRenderers = true; // 시작 시 플레이어/무기/외장 렌더러 OFF, 종료 시 복구

    [SerializeField] private LayerMask extraRendererLayers; // 플레이어 루트 밖(무기/의상 루트 등) 레이어
    [SerializeField] private float extraSearchRadius = 12f; // 플레이어 주변에서만 탐색

    public PlayableDirector CutsceneDirector => cutsceneDirector;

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
                DevLog.LogError("씬에서 CinemachineVirtualCamera를 찾을 수 없습니다!");
                return;
            }
        }

        composer = virtualCamera.gameObject.GetComponent<CinemachinePositionComposer>();
        if (composer == null)
        {
            DevLog.LogError("가상 카메라에 Composer 컴포넌트가 없습니다!");
            return;
        }

        confiner = virtualCamera.gameObject.GetComponent<CinemachineConfiner3D>();
        if (confiner == null)
        {
            DevLog.LogError("가상 카메라에 confiner 컴포넌트가 없습니다!");
            return;
        }

        targetGroup = GetComponent<CinemachineTargetGroup>();

        virtualCamera.Follow = targetGroup.transform;

        cutsceneDirector = GetComponent<PlayableDirector>();
        if (cutsceneDirector == null)
        {
            DevLog.LogError("cutsceneDirector 컴포넌트가 없습니다!");
            return;
        }

        cutsceneDirector.extrapolationMode = wrapModeOnPlay; // WrapMode Hold이면 끝나도 상태가 붙잡힘
    }

    //----------------------------------------------------------------------------------------------------
    //컷신용 함수
    // Box가 "아이디만" 넘겨도 동작하도록 오버로드 제공
    public bool PlayCutscene(CutsceneId id)
    {
        return PlayCutscene(id, FindDefaultPlayer());
    }

    // Box가 플레이어 루트(트리거 진입자 root)까지 넘길 수 있으면 이 오버로드 사용
    public bool PlayCutscene(CutsceneId id, GameObject playerRoot)
    {
        if (isPlaying) return false;

        if (cutsceneDirector == null)
        {
            Debug.LogError("[CameraManager] PlayableDirector 없음");
            return false;
        }

        int idx = (int)id;
        if (cutsceneTimelines == null || idx < 0 || idx >= cutsceneTimelines.Length || cutsceneTimelines[idx] == null)
        {
            Debug.LogError($"[CameraManager] 타임라인 누락: {id}");
            return false;
        }

        currentPlayerRoot = playerRoot != null ? playerRoot : FindDefaultPlayer();
        currentPlayerRb = currentPlayerRoot ? currentPlayerRoot.GetComponent<Rigidbody>() : null;

        // --- 플레이어 / 무기 / 외장 렌더러 기본 처리 ---
        if (hideByRenderers && currentPlayerRoot != null)
        {
            // 기존 루틴: 플레이어 자신 + (레이어/반경으로) 외부 루트 끄기
            HidePlayerAndExtras();

            // --- Supporter 추가 처리 ---
            // Player 컴포넌트에서 supporter 루트를 얻고, 그 자식 "Object008"(없으면 루트)에서 Renderer 끄기
            // Player 타입명이 프로젝트마다 다를 수 있으니 root부터 InChildren으로 폭넓게 탐색
            var playerComp = currentPlayerRoot.GetComponentInChildren<Player>(true);
            if (playerComp != null)
            {
                GameObject supporterRoot = null;
                try
                {
                    supporterRoot = playerComp.GetSupporterGameObject();
                }
                catch
                {
                    /* 메서드가 예외를 던져도 안전하게 무시 */
                }

                if (supporterRoot != null)
                {
                    // 우선 "Object008" 우선 탐색
                    Transform entry = supporterRoot.transform.Find("Object008");
                    if (entry == null) entry = supporterRoot.transform; // 폴백: 루트 전체

                    // 이미 HidePlayerAndExtras()에서 끈 것과 중복되더라도,
                    // '현재 켜져 있는 렌더러만' 캐시에 넣고 끄도록 해서 중복 기록 방지
                    var rs = entry.GetComponentsInChildren<Renderer>(true);
                    foreach (var r in rs)
                    {
                        if (r != null && r.enabled)
                        {
                            rendererCache.Add((r, true)); // 원래 상태: 켜져 있었음
                            r.enabled = false;
                        }
                    }
                }
            }
        }

        // 컷신 배우 ON
        if (cutscenePlayer != null && !cutscenePlayer.activeSelf)
            cutscenePlayer.SetActive(true);

        
        //몬스터 움직임 멈추기
        MonsterPoolManager.Instance.MonsterAllStopPlay(false);
        MonsterPoolManager.Instance.PlayerStopPlay(false);
        
        SubscribeDirector();
        isPlaying = true;
        cutsceneDirector.Play(cutsceneTimelines[idx]);
        return true;
    }


    private GameObject FindDefaultPlayer()
    {
        var go = GameObject.FindGameObjectWithTag("Player");
        return go ? go.transform.root.gameObject : null;
    }

    private void SubscribeDirector()
    {
        if (subscribed || cutsceneDirector == null) return;
        cutsceneDirector.stopped += OnDirectorStopped;
        subscribed = true;
    }

    private void UnsubscribeDirector()
    {
        if (!subscribed || cutsceneDirector == null) return;
        cutsceneDirector.stopped -= OnDirectorStopped;
        subscribed = false;
    }

    // CameraManager 내부: OnDirectorStopped에서 "렌더러 복구 + 위치 복귀"만 유지
    private void OnDirectorStopped(PlayableDirector d)
    {
        // 1) 플레이어 위치/회전 복귀
        if (cutscenePlayer && currentPlayerRoot)
        {
            currentPlayerRoot.transform.position = cutscenePlayer.transform.position;
            if (copyRotationOnReturn)
                currentPlayerRoot.transform.rotation = cutscenePlayer.transform.rotation;
        }

        if (zeroVelocityOnReturn && currentPlayerRb != null)
            currentPlayerRb.linearVelocity = Vector3.zero;

        // 2) 플레이어/무기/외장 렌더러 복구
        if (hideByRenderers)
            RestoreRenderers();

        // 3) 컷씬 배우 OFF
        if (cutscenePlayer)
            cutscenePlayer.SetActive(false);

        //몬스터 움직임 되돌리기
        MonsterPoolManager.Instance.MonsterAllStopPlay(true);
        MonsterPoolManager.Instance.PlayerStopPlay(true);
        
        // (카메라 우선순위/SetActive를 건드리는 코드는 **삭제**)
        CleanupAfterCutscene();
    }

    private void CleanupAfterCutscene()
    {
        UnsubscribeDirector();
        currentPlayerRoot = null;
        currentPlayerRb = null;
        isPlaying = false;
    }

    // -------------------- 렌더러 토글 --------------------
    private void HidePlayerAndExtras()
    {
        rendererCache.Clear();

        // 플레이어 루트 내부
        foreach (var r in currentPlayerRoot.GetComponentsInChildren<Renderer>(true))
        {
            rendererCache.Add((r, r.enabled));
            r.enabled = false;
        }

        // 플레이어 외부(무기/의상 루트 등) — 레이어/반경 기준으로 동적 수집
        if (extraRendererLayers.value != 0 && extraSearchRadius > 0f)
        {
            var all = FindObjectsOfType<Renderer>(true);
            Vector3 center = currentPlayerRoot.transform.position;
            float r2 = extraSearchRadius * extraSearchRadius;

            foreach (var r in all)
            {
                if (!r) continue;

                // 레이어 필터
                if (((1 << r.gameObject.layer) & extraRendererLayers.value) == 0)
                    continue;

                // 이미 플레이어 자식이면 건너뜀
                if (r.transform.IsChildOf(currentPlayerRoot.transform))
                    continue;

                // 거리 필터
                var delta = r.transform.position - center;
                if (delta.sqrMagnitude > r2)
                    continue;

                rendererCache.Add((r, r.enabled));
                r.enabled = false;
            }
        }
    }

    private void RestoreRenderers()
    {
        foreach (var (r, wasEnabled) in rendererCache)
            if (r)
                r.enabled = wasEnabled;

        rendererCache.Clear();
    }


    //----------------------------------------------------------------------------------------------------

    /// <summary>
    /// 카메라 추적 타겟 추가
    /// </summary>
    /// <param name="target">추가할 대상 트랜스폼</param>
    /// <param name="radius">타겟 반경</param>
    /// <param name="weight">타겟 가중치</param>
    /// <param name="duration">전환 시간 (0 이하는 즉시 적용)</param>
    public void AddTarget(Transform target, float radius = 0.5f, float weight = -1, float duration = 0.5f)
    {
        if (target == null)
            return;

        if (targetDict.ContainsKey(target))
        {
            //UpdateTargetWeight(target, duration, weight);
            return;
        }

        Debug.LogWarning("추가해!!");

        float actualWeight = weight;
        float actualRadius = radius;

        CinemachineTargetGroup.Target newTarget = new CinemachineTargetGroup.Target
        {
            Object = target,
            Weight = duration <= 0 ? actualWeight : 0f,
            Radius = actualRadius
        };

        targetDict.Add(target, newTarget);
        targetGroup.Targets.Add(newTarget);

        if (duration > 0)
        {
            UpdateTargetWeight(target, duration, actualWeight, false);
        }
    }


    /// <summary>
    /// 카메라 추적 타겟 제거
    /// </summary>
    /// <param name="target">제거할 대상 트랜스폼</param>
    /// <param name="duration">전환 시간 (0 이하는 즉시 제거)</param>
    public void RemoveTarget(Transform target, float duration = 0.5f)
    {
        if (target == null || !targetDict.ContainsKey(target))
            return;

        // 이미 삭제 중인 타겟이면 무시
        if (removingTargets.Contains(target))
            return;

        if (duration <= 0)
        {
            CinemachineTargetGroup.Target delTarget = targetDict[target];
            targetGroup.Targets.Remove(delTarget);
            targetDict.Remove(target);
        }
        else
        {
            // 삭제 중인 타겟으로 표시
            removingTargets.Add(target);

            // 가중치 0으로 업데이트 (자동 삭제)
            UpdateTargetWeight(target, duration, 0, true);
        }
    }

    /// <summary>
    /// 모든 카메라 추적 타겟 제거
    /// </summary>
    /// <param name="duration">전환 시간 (0 이하는 즉시 제거)</param>
    public void RemoveAllTargets(float duration = 0.5f)
    {
        // 타겟 목록 복사 (foreach 중 수정 방지)
        List<Transform> targetsToRemove = new List<Transform>(targetDict.Keys);

        foreach (Transform target in targetsToRemove)
        {
            RemoveTarget(target, duration);
        }
    }


    /// <summary>
    /// 타겟의 가중치 업데이트
    /// </summary>
    /// <param name="target">업데이트할 타겟</param>
    /// <param name="duration">전환 시간 (0 이하는 즉시 적용)</param>
    /// <param name="weight">새 가중치 값</param>
    /// <param name="isEndDel">완료 후 삭제 여부</param>
    /// <returns>성공적으로 업데이트 시작했으면 true, 이미 실행 중이면 false</returns>
    public bool UpdateTargetWeight(Transform target, float duration, float weight, bool isEndDel)
    {
        if (target == null || !targetDict.ContainsKey(target)) return false;

        CinemachineTargetGroup.Target currentTarget = targetDict[target];

        // 즉시 적용 시에는 항상 진행
        if (duration <= 0)
        {
            currentTarget.Weight = weight;
            targetDict[target] = currentTarget;

            // 가중치가 0이면 타겟 제거
            if (weight <= 0.1f && isEndDel)
            {
                targetGroup.Targets.Remove(currentTarget);
                targetDict.Remove(target);
            }

            return true;
        }
        else
        {
            string targetId = "Target_" + target.GetInstanceID();

            // 이미 해당 타겟에 대한 트윈이 실행 중이면 새로 시작하지 않음
            if (IsTweenRunningForTarget(targetId))
            {
                return false;
            }

            float startWeight = currentTarget.Weight;

            Tweener tweener = DOTween.To(() => startWeight,
                    w =>
                    {
                        if (targetDict.ContainsKey(target))
                        {
                            currentTarget.Weight = w;
                            targetDict[target] = currentTarget;
                        }
                    },
                    weight, duration)
                .SetEase(defaultSettings != null ? defaultSettings.targetCurve : null)
                .SetId(targetId)
                .OnComplete(() =>
                {
                    // 가중치가 0이면 타겟 제거
                    if (weight <= 0.1f && isEndDel)
                    {
                        CinemachineTargetGroup.Target targetToRemove = targetDict[target];
                        targetGroup.Targets.Remove(targetToRemove);
                        targetDict.Remove(target);
                        removingTargets.Remove(target);
                    }

                    DelTweener(targetId);
                });

            AddTweener(tweener);
            return true;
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
                UpdateTargetWeight(target, 1f, duration, false);
            }
            else
            {
                UpdateTargetWeight(kvp.Key, 0f, duration, false);
            }
        }
    }

    /*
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
         = targets.ToArray();
    }*/

    //---------------------------------------------------------------------------------------------------


    /// <summary>
    /// 카메라 설정 적용
    /// </summary>
    /// <param name="settings">적용할 카메라 설정</param>
    /// <param name="duration">전환 시간 (-1은 설정 내 기본값 사용)</param>
    public void ApplySettings(CameraSettings settings, float duration = -1)
    {
        if (settings == null || composer == null) return;

        float actualDuration = duration >= 0
            ? duration
            : (settings.transitionSettings.useTransitionSettings ? settings.transitionSettings.duration : 0.5f);

        StopAllTweens();
        SetpreviousSetting(currentSettings);
        currentSettings = settings;
        var composerSettings = currentSettings.composerSettings;

        if (actualDuration <= 0)
        {
            ApplyComposerSettingsImmediate(composerSettings);
        }
        else
        {
            AnimationCurve curve = settings.transitionSettings.useTransitionSettings
                ? settings.transitionSettings.transitionCurve
                : AnimationCurve.EaseInOut(0, 0, 1, 1);
            ApplyComposerSettingsSmooth(composerSettings, actualDuration, curve);
        }
    }

    /// <summary>
    /// Composer 설정을 즉시 적용
    /// </summary>
    /// <param name="settings">적용할 설정</param>
    private void ApplyComposerSettingsImmediate(CameraSettings.PositionComposerSettings settings)
    {
        // 카메라 거리 설정
        if (settings.useCameraDistance)
        {
            composer.CameraDistance = settings.cameraDistance;
        }

        // 하드 리밋 설정
        if (settings.useHerdLimits)
        {
            composer.Composition.HardLimits.Enabled = true;
            composer.Composition.HardLimits.Size = settings.herdLimitsSize;
            composer.Composition.HardLimits.Offset = settings.herdLimitsOffset;
        }

        // 데드존 설정
        if (settings.useDeadZone)
        {
            composer.Composition.DeadZone.Enabled = true;
            composer.Composition.DeadZone.Size = settings.deadZoneSize;
        }

        // 스크린 포지션(바이어스) 설정
        if (settings.useScreenPosition)
        {
            composer.Composition.ScreenPosition = settings.screenPosition;
        }

        // 타겟 오프셋 설정
        if (settings.useTargetOffset)
        {
            composer.TargetOffset = settings.targetOffset;
        }

        // 센터 온 액티베이트 설정
        if (settings.useCenterOnActivate)
        {
            composer.CenterOnActivate = settings.centerOnActivate;
        }
    }

    /// <summary>
    /// Composer 설정을 부드럽게 전환하여 적용
    /// </summary>
    /// <param name="settings">적용할 설정</param>
    /// <param name="duration">전환 시간</param>
    /// <param name="curve">전환 애니메이션 커브</param>
    private void ApplyComposerSettingsSmooth(CameraSettings.PositionComposerSettings settings, float duration,
        AnimationCurve curve)
    {
        // 카메라 거리 애니메이션
        if (settings.useCameraDistance)
        {
            float currentCameraDistance = composer.CameraDistance;
            AddTweener(DOTween.To(
                () => currentCameraDistance,
                distance => composer.CameraDistance = distance,
                settings.cameraDistance,
                duration
            ).SetEase(curve));
        }

        // 데드존 크기 애니메이션
        if (settings.useDeadZone)
        {
            AddTweener(DOTween.To(
                () => composer.Composition.DeadZone.Size,
                size => composer.Composition.DeadZone.Size = size,
                settings.deadZoneSize,
                duration
            ).SetEase(curve));
        }

// 스크린 포지션(바이어스) 애니메이션
        if (settings.useScreenPosition)
        {
            AddTweener(DOTween.To(
                () => composer.Composition.ScreenPosition,
                position => composer.Composition.ScreenPosition = position,
                settings.screenPosition,
                duration
            ).SetEase(curve));
        }

// 하드 리밋 크기 애니메이션
        if (settings.useHerdLimits)
        {
            AddTweener(DOTween.To(
                () => composer.Composition.HardLimits.Size,
                size => composer.Composition.HardLimits.Size = size,
                settings.herdLimitsSize,
                duration
            ).SetEase(curve));
        }

// 타겟 오프셋 애니메이션
        if (settings.useTargetOffset)
        {
            AddTweener(DOTween.To(
                () => composer.TargetOffset,
                offset => composer.TargetOffset = offset,
                settings.targetOffset,
                duration
            ).SetEase(curve));
        }

// 센터 온 액티베이트는 즉시 적용 (애니메이션 불필요)
        if (settings.useCenterOnActivate)
        {
            composer.CenterOnActivate = settings.centerOnActivate;
        }
    }


    //------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    private IEnumerator SwapConfiner(BoxCollider newVolume)
    {
        if (confiner == null)
            yield break;

        // 1) 비활성화 & null로 한 번 끊고
        confiner.enabled = false;
        confiner.BoundingVolume = null;

        // 필요시 한 프레임 대기 (겜에 따라 0 또는 EndOfFrame/FixedUpdate)
        if (rebindDelayOneFrame > 0f)
            yield return null;

        // 2) 새 볼륨 연결 & 재활성화
        confiner.BoundingVolume = newVolume;
        confiner.enabled = true;
    }

    public void SetConfinerBox(BoxCollider box)
    {
        if (confiner == null) return;

        // 같은 볼륨이면 생략
        if (confiner.BoundingVolume == box) return;

        StartCoroutine(SwapConfiner(box));
    }


    // 플레이어가 새로운 박스에 들어갔을 때 호출
    public void RequestConfinerSwitch(CameraConfinersBox newBox)
    {
        if (newBox == null || newBox == currentBox)
            return;

        // 이미 전환 중이면 취소
        if (switchCoroutine != null)
        {
            StopCoroutine(switchCoroutine);
            switchCoroutine = null;
        }

        // 지연 후 전환
        switchCoroutine = StartCoroutine(DelayedSwitch(newBox));
    }

    private CameraConfinersBox PickBestBox()
    {
        if (_activeBoxes.Count == 0) return null;

        // 1) Priority 내림차순
        var cand = _activeBoxes
            .OrderByDescending(b => b.Priority)
            .ToList();

        if (cand.Count == 1) return cand[0];

        // 2) 우선순위가 같다면: 부피로 결정 (작을수록 우선)
        if (preferSmallerVolume)
        {
            return cand
                .OrderBy(b =>
                {
                    var c = b.ChildCollider;
                    var s = Vector3.Scale(c.size, c.transform.lossyScale);
                    return s.x * s.y * s.z;
                })
                .First();
        }
        else
        {
            // (원하면 큰 것 우선 등 다른 정책도 가능)
            return cand.First();
        }
    }

// 🔹 박스 진입/이탈을 매니저가 소유
    public void NotifyEnter(CameraConfinersBox box)
    {
        if (box == null) return;

        if (!_activeBoxes.Contains(box))
            _activeBoxes.Add(box);

        // 안정적 전환: 지연 후 현재 최적 박스로 스위치
        RequestConfinerSwitch(PickBestBox());
    }

    private IEnumerator DelayedSwitch(CameraConfinersBox newBox)
    {
        yield return new WaitForSeconds(hysteresisDelay);

        // 아직 플레이어가 그 박스 안에 있다면 전환
        if (newBox.IsPlayerInside)
        {
            currentBox = newBox;
            SetConfinerBox(newBox.ChildCollider);
        }

        switchCoroutine = null;
    }

    // 현재 박스를 떠났을 때
    public void NotifyExit(CameraConfinersBox box)
    {
        if (box == null) return;

        _activeBoxes.Remove(box);

        // 현재 후보가 바뀌므로 다시 고르기
        var next = PickBestBox();
        if (next != currentBox)
            RequestConfinerSwitch(next);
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

        float actualDuration = duration >= 0
            ? duration
            : (defaultSettings != null ? defaultSettings.transitionSettings.duration : 0.5f);

        AnimationCurve actualCurve = curve ??
                                     (defaultSettings != null
                                         ? defaultSettings.transitionSettings.transitionCurve
                                         : null);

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
                w =>
                {
                    var deadZone = composer.Composition.DeadZone;
                    deadZone.Enabled = true;
                    deadZone.Size = new Vector2(w, deadZone.Size.y);
                },
                width, actualDuration).SetEase(actualCurve));

            AddTweener(DOTween.To(
                () => currentSize.y,
                h =>
                {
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

        float actualDuration = duration >= 0
            ? duration
            : (defaultSettings != null ? defaultSettings.transitionSettings.duration : 0.5f);

        AnimationCurve actualCurve = curve ??
                                     (defaultSettings != null
                                         ? defaultSettings.transitionSettings.transitionCurve
                                         : null);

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
                w =>
                {
                    var hardLimits = composer.Composition.HardLimits;
                    hardLimits.Enabled = true;
                    hardLimits.Size = new Vector2(w, hardLimits.Size.y);
                },
                width, actualDuration).SetEase(actualCurve));

            AddTweener(DOTween.To(
                () => currentSize.y,
                h =>
                {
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

        float actualDuration = duration >= 0
            ? duration
            : (defaultSettings != null ? defaultSettings.transitionSettings.duration : 0.5f);

        AnimationCurve actualCurve = curve ??
                                     (defaultSettings != null
                                         ? defaultSettings.transitionSettings.transitionCurve
                                         : null);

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
                x =>
                {
                    composer.Composition.ScreenPosition = new Vector2(
                        x,
                        composer.Composition.ScreenPosition.y
                    );
                },
                biasX, actualDuration).SetEase(actualCurve));

            AddTweener(DOTween.To(
                () => currentScreenPosition.y,
                y =>
                {
                    composer.Composition.ScreenPosition = new Vector2(
                        composer.Composition.ScreenPosition.x,
                        y
                    );
                },
                biasY, actualDuration).SetEase(actualCurve));
        }
    }

    public void SetpreviousSetting(CameraSettings changeSetting)
    {
        previousSettings = changeSetting;
    }

    public CameraSettings GetPreviousSetting()
    {
        return previousSettings;
    }

    public CameraSettings GetReCurrentSettings()
    {
        return currentSettings;
    }

    /// <summary>
    /// 현재 카메라 설정 가져오기
    /// </summary>
    /// <returns>현재 카메라 설정</returns>
    public CameraSettings GetCurrentSettings()
    {
        if (composer == null) return null;

        CameraSettings AAcurrentSettings = ScriptableObject.CreateInstance<CameraSettings>();

        // 새 Cinemachine 버전의 필드들에서 값을 가져옴
        Vector2 deadZoneSize = composer.Composition.DeadZone.Size;
        Vector2 hardLimitsSize = composer.Composition.HardLimits.Size;
        Vector2 screenPosition = composer.Composition.ScreenPosition;

        // Composer Settings - 모든 bool 플래그를 true로 설정하고 현재 값들을 저장
        AAcurrentSettings.composerSettings.useCameraDistance = true;
        AAcurrentSettings.composerSettings.cameraDistance = composer.CameraDistance;

        AAcurrentSettings.composerSettings.useScreenPosition = true;
        AAcurrentSettings.composerSettings.screenPosition = screenPosition;

        AAcurrentSettings.composerSettings.useDeadZone = true;
        AAcurrentSettings.composerSettings.deadZoneSize = deadZoneSize;

        AAcurrentSettings.composerSettings.useHerdLimits = true;
        AAcurrentSettings.composerSettings.herdLimitsSize = hardLimitsSize;
        AAcurrentSettings.composerSettings.herdLimitsOffset = composer.Composition.HardLimits.Offset;

        AAcurrentSettings.composerSettings.useTargetOffset = true;
        AAcurrentSettings.composerSettings.targetOffset = composer.TargetOffset;

        AAcurrentSettings.composerSettings.useCenterOnActivate = true;
        AAcurrentSettings.composerSettings.centerOnActivate = composer.CenterOnActivate;

        // 기본 설정에서 전환 설정과 타겟 설정을 가져옴 (있는 경우)
        if (defaultSettings != null)
        {
            AAcurrentSettings.transitionSettings.useTransitionSettings = true;
            AAcurrentSettings.transitionSettings.transitionCurve = defaultSettings.transitionSettings.transitionCurve;
            AAcurrentSettings.transitionSettings.duration = defaultSettings.transitionSettings.duration;

            AAcurrentSettings.useTargetSettings = true;
            AAcurrentSettings.targetCurve = defaultSettings.targetCurve;
            AAcurrentSettings.defaultTargetWeight = defaultSettings.defaultTargetWeight;
            AAcurrentSettings.defaultTargetRadius = defaultSettings.defaultTargetRadius;
        }
        else
        {
            // 기본값으로 설정
            AAcurrentSettings.transitionSettings.useTransitionSettings = true;
            AAcurrentSettings.transitionSettings.transitionCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
            AAcurrentSettings.transitionSettings.duration = 0.5f;

            AAcurrentSettings.useTargetSettings = true;
            AAcurrentSettings.targetCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
            AAcurrentSettings.defaultTargetWeight = 1f;
            AAcurrentSettings.defaultTargetRadius = 1f;
        }

        return AAcurrentSettings;
    }

    /// <summary>
    /// 트윈 애니메이션 추가 및 관리
    /// </summary>
    /// <param name="tweener">추가할 트윈 애니메이션</param>
    private void AddTweener(Tweener tweener)
    {
        activeTweeners.Add(tweener);
    }

    private void DelTweener(string targetId)
    {
        foreach (var tweener in activeTweeners.ToList())
        {
            if (tweener.ToString().Contains(targetId))
            {
                activeTweeners.Remove(tweener);
            }
        }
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
    /// 특정 타겟에 대한 트윈이 실행 중인지 확인
    /// </summary>
    /// <param name="targetId">확인할 타겟 ID</param>
    /// <returns>트윈 실행 중이면 true, 아니면 false</returns>
    private bool IsTweenRunningForTarget(string targetId)
    {
        foreach (var tweener in activeTweeners)
        {
            if (tweener.ToString().Contains(targetId) && tweener.IsActive() && !tweener.IsComplete())
            {
                return true;
            }
        }

        return false;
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