using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 플레이어가 트리거 영역에 진입/퇴장할 때 카메라 타겟을 자동으로 추가/제거하는 컴포넌트
/// </summary>
[RequireComponent(typeof(Collider))]
public class CameraTargetTrigger : MonoBehaviour
{
    [Header("Camera Settings")]
    [SerializeField] private Transform targetPosition;
    
    [Header("Target Settings")]
    [SerializeField] private float targetRadius = 0.5f;
    [SerializeField] private float targetWeight = 1.0f;
    [SerializeField] private float transitionDuration = 0.5f;
    
    [Header("Player Detection")]
    [SerializeField] private string playerTag = "Player";
    
    private readonly HashSet<Transform> currentPlayers = new HashSet<Transform>();
    private Collider triggerCollider;
    
    private void Awake()
    {
        InitializeComponent();
    }
    
    private void InitializeComponent()
    {
        triggerCollider = GetComponent<Collider>();
        triggerCollider.isTrigger = true;
        
    }
    
    
    private void OnTriggerEnter(Collider other)
    {
        if (!IsValidPlayer(other)) return;
        
        Transform playerTransform = other.transform;
        
        if (currentPlayers.Add(playerTransform))
        {
            AddCameraTarget();
        }
    }
    
    private void OnTriggerExit(Collider other)
    {
        if (!IsValidPlayer(other)) return;
        
        Transform playerTransform = other.transform;
        
        if (currentPlayers.Remove(playerTransform))
        {
            if (currentPlayers.Count == 0)
            {
                RemoveCameraTarget();
            }
        }
    }
    
    private bool IsValidPlayer(Collider other)
    {
        return other.CompareTag(playerTag) && 
               targetPosition != null;
    }
    
    private void AddCameraTarget()
    {
        CameraManager.Instance.AddTarget(
            target: targetPosition,
            radius: targetRadius,
            weight: targetWeight,
            duration: transitionDuration
        );
        
        Debug.Log($"[CameraTargetTrigger] 카메라 타겟 추가: {gameObject.name}");
    }
    
    private void RemoveCameraTarget()
    {
        CameraManager.Instance.RemoveTarget(
            target: targetPosition,
            duration: transitionDuration
        );
        
        Debug.Log($"[CameraTargetTrigger] 카메라 타겟 제거: {gameObject.name}");
    }
    
    private void OnDrawGizmosSelected()
    {
        if (targetPosition != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(targetPosition.position, targetRadius);
            
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(targetPosition.position, Vector3.one * 0.1f);
        }
    }
    
}