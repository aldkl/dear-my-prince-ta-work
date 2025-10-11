using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

public sealed class CameraCutsceneService
{
    // --- 주입 ---
    private readonly PlayableDirector director;
    private readonly TimelineAsset[] timelines;
    private readonly GameObject cutscenePlayer;

    private readonly DirectorWrapMode wrapMode;
    private readonly bool hideByRenderers;
    private readonly LayerMask extraRendererLayers;
    private readonly float extraSearchRadius;
    private readonly bool copyRotationOnReturn;
    private readonly bool zeroVelocityOnReturn;

    // --- 상태 ---
    private readonly List<(Renderer r, bool wasEnabled)> rendererCache = new();
    private GameObject currentPlayerRoot;
    private Rigidbody currentPlayerRb;
    private bool subscribed;
    private bool isPlaying;

    // 컷별 파라미터
    private Transform endTeleportPoint;
    private bool useFade;
    private float fadeOut, fadeWait, fadeIn;

    public CameraCutsceneService(
        PlayableDirector director,
        TimelineAsset[] timelines,
        GameObject cutscenePlayer,
        DirectorWrapMode wrapMode,
        bool hideByRenderers,
        LayerMask extraRendererLayers,
        float extraSearchRadius,
        bool copyRotationOnReturn,
        bool zeroVelocityOnReturn)
    {
        this.director = director;
        this.timelines = timelines;
        this.cutscenePlayer = cutscenePlayer;

        this.wrapMode = wrapMode;
        this.hideByRenderers = hideByRenderers;
        this.extraRendererLayers = extraRendererLayers;
        this.extraSearchRadius = extraSearchRadius;
        this.copyRotationOnReturn = copyRotationOnReturn;
        this.zeroVelocityOnReturn = zeroVelocityOnReturn;

        if (this.director)
            this.director.extrapolationMode = this.wrapMode;
    }

    // ------------------------ Public API ------------------------

    public bool Play(CameraManager.CutsceneId id, GameObject playerRoot)
        => Play(id, playerRoot, null, false, 0f, 0f, 0f);

    public bool Play(CameraManager.CutsceneId id, GameObject playerRoot,
                     Transform endTeleportPoint, bool useFade, float fadeOut, float fadeWait, float fadeIn)
    {
        if (!ValidateAndCache(id, playerRoot, out int idx)) return false;

        CachePerCutParameters(endTeleportPoint, useFade, fadeOut, fadeWait, fadeIn);
        PrepareForPlay();

        SubscribeDirector();
        isPlaying = true;
        director.Play(timelines[idx]);
        return true;
    }

    // ------------------------ 공통 로직 ------------------------

    private bool ValidateAndCache(CameraManager.CutsceneId id, GameObject playerRoot, out int timelineIndex)
    {
        timelineIndex = -1;
        if (isPlaying || director == null || timelines == null) return false;

        int idx = (int)id;
        if (idx < 0 || idx >= timelines.Length || timelines[idx] == null)
        {
            Debug.LogError($"[CutsceneService] 타임라인 누락: {id}");
            return false;
        }
        timelineIndex = idx;

        currentPlayerRoot = playerRoot != null
            ? playerRoot
            : GameObject.FindGameObjectWithTag("Player")?.transform.root.gameObject;

        currentPlayerRb = currentPlayerRoot ? currentPlayerRoot.GetComponent<Rigidbody>() : null;
        return true;
    }

    private void CachePerCutParameters(Transform endPoint, bool useFade, float outT, float waitT, float inT)
    {
        endTeleportPoint = endPoint;
        this.useFade = useFade;
        fadeOut  = Mathf.Max(0f, outT);
        fadeWait = Mathf.Max(0f, waitT);
        fadeIn   = Mathf.Max(0f, inT);
    }

    private void PrepareForPlay()
    {
        if (hideByRenderers && currentPlayerRoot != null)
        {
            HidePlayerAndExtras();
            HideSupporterIfExists();
        }

        if (cutscenePlayer && !cutscenePlayer.activeSelf)
            cutscenePlayer.SetActive(true);

        // 프로젝트 로직: 정지
        MonsterPoolManager.Instance.MonsterAllStopPlay(false);
        MonsterPoolManager.Instance.PlayerStopPlay(false);
    }

    private void SubscribeDirector()
    {
        if (subscribed || director == null) return;
        director.stopped += OnDirectorStopped;
        subscribed = true;
    }
    private void UnsubscribeDirector()
    {
        if (!subscribed || director == null) return;
        director.stopped -= OnDirectorStopped;
        subscribed = false;
    }

    private void OnDirectorStopped(PlayableDirector d)
    {
        // 이벤트는 즉시 해제
        UnsubscribeDirector();

        if (useFade)
        {
            // 원하는 순서: FadeOut -> (검은화면) 텔포 & 렌더러 ON -> FadeIn
            HandleFadeSequence().Forget();
        }
        else
        {
            // 페이드 안 쓰면 즉시 적용
            TeleportAndRestore();   // 텔포 + 렌더러 복구 + 배우 OFF + 재개
            FinalizeAfterCut();     // 상태 정리
        }
    }

    private async UniTask HandleFadeSequence()
    {
        // 1) FadeOut(완전 검은 화면)  :contentReference[oaicite:1]{index=1}
        await FadeSystem.FadeOut(fadeOut);

        // 2) 필요시 대기
        if (fadeWait > 0.3f)
            await UniTask.Delay(TimeSpan.FromSeconds(fadeWait), DelayType.DeltaTime, PlayerLoopTiming.Update);

        // 3) (검은 화면인 채) 텔포 & 렌더러 ON & 배우 OFF & 게임 재개
        TeleportAndRestore();

        // 4) FadeIn(씬을 드러냄)  :contentReference[oaicite:2]{index=2}
        await FadeSystem.FadeIn(fadeIn);

        // 5) 상태 정리
        FinalizeAfterCut();
    }

    // --- 텔레포트 & 렌더러 복구(상태는 남겨둠) ---
    private void TeleportAndRestore()
    {
        if (currentPlayerRoot)
        {
            Vector3 pos; Quaternion rot;

            if (endTeleportPoint != null)
            {
                pos = endTeleportPoint.position;
                rot = endTeleportPoint.rotation;
            }
            else if (cutscenePlayer)
            {
                pos = cutscenePlayer.transform.position;
                rot = cutscenePlayer.transform.rotation;
            }
            else
            {
                pos = currentPlayerRoot.transform.position;
                rot = currentPlayerRoot.transform.rotation;
            }

            currentPlayerRoot.transform.SetPositionAndRotation(
                pos,
                copyRotationOnReturn ? rot : currentPlayerRoot.transform.rotation
            );

            if (zeroVelocityOnReturn && currentPlayerRb != null)
                currentPlayerRb.linearVelocity = Vector3.zero; // 프로젝트 확장 프로퍼티 존중
        }

        if (hideByRenderers) RestoreRenderers();
        if (cutscenePlayer)  cutscenePlayer.SetActive(false);

        // 게임 재개(화면은 아직 검은 상태, FadeIn으로 드러남)
        MonsterPoolManager.Instance.MonsterAllStopPlay(true);
        MonsterPoolManager.Instance.PlayerStopPlay(true);
    }

    // --- 컷 종료 후 상태 변수 초기화 ---
    private void FinalizeAfterCut()
    {
        currentPlayerRoot = null;
        currentPlayerRb   = null;
        isPlaying         = false;

        endTeleportPoint = null;
        useFade = false;
        fadeOut = fadeWait = fadeIn = 0f;
    }

    // ------------------------ 렌더러 토글 ------------------------

    private void HidePlayerAndExtras()
    {
        rendererCache.Clear();

        // 플레이어 내부 렌더러 OFF
        foreach (var r in currentPlayerRoot.GetComponentsInChildren<Renderer>(true))
        {
            rendererCache.Add((r, r.enabled));
            r.enabled = false;
        }

        // 플레이어 외부(무기/의상 등) : 레이어+반경 필터
        if (extraRendererLayers.value != 0 && extraSearchRadius > 0f)
        {
            var all = UnityEngine.Object.FindObjectsOfType<Renderer>(true);
            Vector3 center = currentPlayerRoot.transform.position;
            float r2 = extraSearchRadius * extraSearchRadius;

            foreach (var r in all)
            {
                if (!r) continue;
                if (((1 << r.gameObject.layer) & extraRendererLayers.value) == 0) continue;
                if (r.transform.IsChildOf(currentPlayerRoot.transform)) continue;
                if ((r.transform.position - center).sqrMagnitude > r2) continue;

                rendererCache.Add((r, r.enabled));
                r.enabled = false;
            }
        }
    }

    private void HideSupporterIfExists()
    {
        var playerComp = currentPlayerRoot.GetComponentInChildren<Player>(true);
        if (playerComp == null) return;

        GameObject supporterRoot = null;
        try { supporterRoot = playerComp.GetSupporterGameObject(); } catch { }
        if (supporterRoot == null) return;

        Transform entry = supporterRoot.transform.Find("Object008") ?? supporterRoot.transform;
        foreach (var r in entry.GetComponentsInChildren<Renderer>(true))
        {
            if (r && r.enabled)
            {
                rendererCache.Add((r, true));
                r.enabled = false;
            }
        }
    }

    private void RestoreRenderers()
    {
        foreach (var (r, wasEnabled) in rendererCache)
            if (r) r.enabled = wasEnabled;
        rendererCache.Clear();
    }
}
