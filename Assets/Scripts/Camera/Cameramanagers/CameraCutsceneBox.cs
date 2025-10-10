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

    private bool used;

    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag(playerTag)) return;
        if (used && triggerOnce) return;

        var mgr = CameraManager.Instance;
        if (mgr == null) { Debug.LogError("[CameraCutsceneBox] CameraManager 없음"); return; }

        // 플레이어 루트까지 함께 넘겨줌(더 견고)
        mgr.PlayCutscene(cutsceneId, other.transform.root.gameObject);

        used = true;
        if (disableBoxOnTrigger) gameObject.SetActive(false);
        else enabled = false;
    }
}