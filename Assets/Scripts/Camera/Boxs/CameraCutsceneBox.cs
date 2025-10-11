using UnityEngine;

[RequireComponent(typeof(Collider))]
public class CameraCutsceneBox : MonoBehaviour
{
    [Header("Trigger")]
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private bool triggerOnce = true;
    [SerializeField] private bool disableBoxOnTrigger = true;

    [Header("Cutscene")]
    [SerializeField] private CameraManager.CutsceneId cutsceneId = CameraManager.CutsceneId.Prologue;

    [Header("End Teleport")]
    [Tooltip("끝났을 때 텔레포트할 위치. 비워두면 자식 'SetPosition'을 자동 탐색")]
    [SerializeField] private Transform setPosition;

    [Header("Fade (Out / Wait / In)")]
    [SerializeField] private bool useFade = true;
    [SerializeField] private float fadeOut = 1f;
    [SerializeField] private float fadeWait = 0f;
    [SerializeField] private float fadeIn = 1f;

    private bool used;

    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnValidate()
    {
        // 인스펙터에서 비워두면 자식 "SetPosition" 자동 할당
        if (setPosition == null)
        {
            var t = transform.Find("SetPosition");
            if (t != null) setPosition = t;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag(playerTag)) return;
        if (used && triggerOnce) return;

        var mgr = CameraManager.Instance;
        if (mgr == null) { Debug.LogError("[CameraCutsceneBox] CameraManager 없음"); return; }

        // 플레이어 루트 + 텔레포트 위치 + 페이드 파라미터 전달
        mgr.PlayCutscene(
            cutsceneId,
            other.transform.root.gameObject,
            setPosition,
            useFade, fadeOut, fadeWait, fadeIn
        );

        used = true;
        if (disableBoxOnTrigger) gameObject.SetActive(false);
        else enabled = false;
    }
}