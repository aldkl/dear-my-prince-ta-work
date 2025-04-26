using UnityEngine;
using Unity.Cinemachine;

public class CinemachinePositionComposerZoom : MonoBehaviour
{
    [Header("Zoom Settings")]
    public float zoomSpeed = 1f;
    public float minDistance = 1f;
    public float maxDistance = 10f;
    
    private CinemachineCamera virtualCamera;
    private CinemachinePositionComposer positionComposer;
    
    void Start()
    {
        virtualCamera = GetComponent<CinemachineCamera>();
        
        if (virtualCamera != null)
        {
            positionComposer = GetComponent<CinemachinePositionComposer>();
        }
    }
    
    void Update()
    {
        if (positionComposer != null)
        {
            float scrollWheel = Input.GetAxis("Mouse ScrollWheel");
            
            if (scrollWheel != 0)
            {
                // 마우스 휠 위로 = 줌인(거리 감소), 마우스 휠 아래로 = 줌아웃(거리 증가)
                float newDistance = positionComposer.CameraDistance - scrollWheel * zoomSpeed;
                
                // 최소 및 최대 거리 제한
                positionComposer.CameraDistance = Mathf.Clamp(newDistance, minDistance, maxDistance);
            }
        }
    }
}