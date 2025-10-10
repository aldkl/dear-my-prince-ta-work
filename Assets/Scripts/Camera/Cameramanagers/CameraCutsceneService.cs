using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

/// <summary>
/// 컷신 재생/종료 + 플레이어/Supporter 렌더러 토글을 담당
/// </summary>
public sealed class CameraCutsceneService
{
    private readonly PlayableDirector director;
    private readonly TimelineAsset[] timelines;
    private readonly GameObject cutscenePlayer;

    private readonly DirectorWrapMode wrapMode;
    private readonly bool hideByRenderers;
    private readonly LayerMask extraRendererLayers;
    private readonly float extraSearchRadius;
    private readonly bool copyRotationOnReturn;
    private readonly bool zeroVelocityOnReturn;

    private readonly List<(Renderer r, bool wasEnabled)> rendererCache = new();

    private GameObject currentPlayerRoot;
    private Rigidbody currentPlayerRb;
    private bool subscribed;
    private bool isPlaying;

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

        if (this.director) this.director.extrapolationMode = this.wrapMode;
    }

    public bool Play(CameraManager.CutsceneId id, GameObject playerRoot)
    {
        if (isPlaying || director == null || timelines == null) return false;

        int idx = (int)id;
        if (idx < 0 || idx >= timelines.Length || timelines[idx] == null)
        {
            Debug.LogError($"[CutsceneService] 타임라인 누락: {id}");
            return false;
        }

        currentPlayerRoot = playerRoot != null ? playerRoot : GameObject.FindGameObjectWithTag("Player")?.transform.root.gameObject;
        currentPlayerRb   = currentPlayerRoot ? currentPlayerRoot.GetComponent<Rigidbody>() : null;

        if (hideByRenderers && currentPlayerRoot != null)
        {
            HidePlayerAndExtras();

            // Supporter(Object008) 렌더러도 OFF
            var playerComp = currentPlayerRoot.GetComponentInChildren<Player>(true);
            if (playerComp != null)
            {
                GameObject supporterRoot = null;
                try { supporterRoot = playerComp.GetSupporterGameObject(); } catch { }
                if (supporterRoot != null)
                {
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
            }
        }

        if (cutscenePlayer && !cutscenePlayer.activeSelf) cutscenePlayer.SetActive(true);

        // 프로젝트 로직 유지
        MonsterPoolManager.Instance.MonsterAllStopPlay(false);
        MonsterPoolManager.Instance.PlayerStopPlay(false);

        Subscribe();
        isPlaying = true;
        director.Play(timelines[idx]);
        return true;
    }

    private void Subscribe()
    {
        if (subscribed || director == null) return;
        director.stopped += OnDirectorStopped;
        subscribed = true;
    }
    private void Unsubscribe()
    {
        if (!subscribed || director == null) return;
        director.stopped -= OnDirectorStopped;
        subscribed = false;
    }

    private void OnDirectorStopped(PlayableDirector d)
    {
        // 위치/회전 복귀
        if (cutscenePlayer && currentPlayerRoot)
        {
            currentPlayerRoot.transform.position = cutscenePlayer.transform.position;
            if (copyRotationOnReturn)
                currentPlayerRoot.transform.rotation = cutscenePlayer.transform.rotation;
        }
        if (zeroVelocityOnReturn && currentPlayerRb) currentPlayerRb.linearVelocity = Vector3.zero;

        if (hideByRenderers) RestoreRenderers();
        if (cutscenePlayer)  cutscenePlayer.SetActive(false);

        // 프로젝트 로직 되돌리기
        MonsterPoolManager.Instance.MonsterAllStopPlay(true);
        MonsterPoolManager.Instance.PlayerStopPlay(true);

        currentPlayerRoot = null;
        currentPlayerRb   = null;
        isPlaying = false;
        Unsubscribe();
    }

    // ---- 렌더러 토글 ----
    private void HidePlayerAndExtras()
    {
        rendererCache.Clear();

        // 플레이어 내부
        foreach (var r in currentPlayerRoot.GetComponentsInChildren<Renderer>(true))
        {
            rendererCache.Add((r, r.enabled));
            r.enabled = false;
        }

        // 플레이어 외부(무기/의상 등) : 레이어+반경 필터
        if (extraRendererLayers.value != 0 && extraSearchRadius > 0f)
        {
            var all = Object.FindObjectsOfType<Renderer>(true);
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

    private void RestoreRenderers()
    {
        foreach (var (r, wasEnabled) in rendererCache)
            if (r) r.enabled = wasEnabled;
        rendererCache.Clear();
    }
}
