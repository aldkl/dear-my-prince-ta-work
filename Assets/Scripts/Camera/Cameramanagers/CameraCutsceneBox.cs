using UnityEngine;

[RequireComponent(typeof(Collider))]
public class CameraCutsceneBox : MonoBehaviour
{
    public enum PostTriggerAction { DisableComponent, DisableGameObject, DoNothing }

    [Header("Trigger Settings")]
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private bool triggerOnce = true;

    [Header("Cutscene")]
    [SerializeField] private CameraManager.CutsceneId cutsceneId = CameraManager.CutsceneId.Prologue;

    [Header("After Trigger")]
    [SerializeField] private PostTriggerAction onTriggered = PostTriggerAction.DisableGameObject;

    private bool _hasTriggered;

    private void Reset()
    {
        var col = GetComponent<Collider>();
        col.isTrigger = true;              // 충돌이 아니라 트리거로 사용
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag(playerTag)) return;
        if (_hasTriggered && triggerOnce) return;

        // 컷신 재생
        bool ok = CameraManager.Instance != null && CameraManager.Instance.PlayCutscene(cutsceneId);
        if (!ok) return;

        _hasTriggered = true;

        // 재진입 방지: 즉시 끄기(요청 사양)
        switch (onTriggered)
        {
            case PostTriggerAction.DisableComponent:
                enabled = false;          // 이 스크립트만 비활성화
                break;
            case PostTriggerAction.DisableGameObject:
                gameObject.SetActive(false); // 오브젝트 자체 비활성화
                break;
            case PostTriggerAction.DoNothing:
                // 유지
                break;
        }
    }
}