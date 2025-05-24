using UnityEngine;

[RequireComponent(typeof(Collider))]
public class CameraSettingsChangeBox : MonoBehaviour
{
    [Header("새 카메라 설정")]
    [SerializeField] private CameraSettings newSettings;

    [Header("박스에서 나갈 때 기존 설정으로 복원할지 여부")]
    [SerializeField] private bool restoreOnExit = true;

    private CameraSettings previousSettings;
    private bool hasEntered = false;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") && !hasEntered)
        {
            hasEntered = true;
            previousSettings = CameraManager.Instance.GetReCurrentSettings(); // 현재 설정 저장
            CameraManager.Instance.ApplySettings(newSettings);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player") && hasEntered)
        {
            hasEntered = false;

            if (restoreOnExit && previousSettings != null)
            {
                CameraManager.Instance.ApplySettings(previousSettings);
            }
        }
    }
}