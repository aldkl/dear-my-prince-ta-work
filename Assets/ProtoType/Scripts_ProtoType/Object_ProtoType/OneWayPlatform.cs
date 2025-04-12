using UnityEngine;
using System.Collections.Generic;

[RequireComponent(typeof(BoxCollider))]
public class OneWayPlatform : MonoBehaviour
{
    [SerializeField] private Vector3 entryDirection = Vector3.up;
    [SerializeField] private bool localDirection = false;
    [SerializeField] private OneWayTriggerDetector triggerChild = null; // Inspector에서 할당할 자식 오브젝트
    [SerializeField] private float entryThreshold = 0.3f;
    
    private new BoxCollider collider = null;
    private Dictionary<Collider, bool> playerPassStates = new Dictionary<Collider, bool>();
    
    private void Awake()
    {
        // 메인 콜라이더 설정
        collider = GetComponent<BoxCollider>();
        collider.isTrigger = false;
        
        // 할당된 자식 오브젝트 확인
        if (triggerChild != null)
        {
            triggerChild.SetupPlatform(this);
        }
        else
        {
            Debug.LogError("OneWayPlatform: Trigger child not assigned in inspector!");
        }
    }
    
    private void Update()
    {
        // 현재 추적 중인 모든 플레이어 콜라이더에 대해 충돌 상태 적용
        foreach (var playerEntry in playerPassStates)
        {
            Physics.IgnoreCollision(collider, playerEntry.Key, playerEntry.Value);
        }
    }
    
    public void HandleTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            Rigidbody rb = other.attachedRigidbody;
            if (rb == null) return;
            
            Vector3 approachDirection;
            
            // 속도로 방향 파악, 속도가 너무 낮으면 위치 기반으로 판단
            if (rb.linearVelocity.magnitude > 0.1f)
            {
                approachDirection = -rb.linearVelocity.normalized;
            }
            else
            {
                approachDirection = (other.bounds.center - transform.position).normalized;
            }
            
            bool shouldPass = CheckShouldPassPlatform(approachDirection);
            
            // 통과 상태 저장
            playerPassStates[other] = shouldPass;
            
            // 디버그 로그
            if (shouldPass)
            {
                Debug.Log("플랫폼 통과 허용: " + other.name);
            }
            else
            {
                Debug.Log("플랫폼 충돌 활성화: " + other.name);
            }
        }
    }
    
    public void HandleTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            // 트리거에서 나갈 때 플레이어 상태 제거
            if (playerPassStates.ContainsKey(other))
            {
                playerPassStates.Remove(other);
                
                // 충돌 상태 복원
                Physics.IgnoreCollision(collider, other, false);
                
                Debug.Log("플레이어 트리거 이탈, 충돌 복원: " + other.name);
            }
        }
    }
    
    private bool CheckShouldPassPlatform(Vector3 approachDirection)
    {
        Vector3 platformDirection = GetPlatformDirection();
        float dot = Vector3.Dot(platformDirection, approachDirection);
        
        // 디버그 정보
        Debug.DrawRay(transform.position, platformDirection * 2f, Color.green, 1f);
        Debug.DrawRay(transform.position, approachDirection * 2f, Color.red, 1f);
        
        // 엔트리 방향의 반대 방향에서 접근하면 통과 허용
        return dot < -entryThreshold;
    }
    
    private Vector3 GetPlatformDirection()
    {
        if (localDirection)
        {
            return transform.TransformDirection(entryDirection.normalized);
        }
        return entryDirection.normalized;
    }
    
    private void OnDrawGizmosSelected()
    {
        // 플랫폼 방향 시각화
        Vector3 direction = localDirection ? 
            transform.TransformDirection(entryDirection.normalized) : 
            entryDirection.normalized;
        
        Gizmos.color = Color.green;
        Gizmos.DrawRay(transform.position, direction * 2f);
        
        Gizmos.color = Color.red;
        Gizmos.DrawRay(transform.position, -direction * 2f);
    }
    
    private void OnDestroy()
    {
        // 모든 충돌 무시 상태 초기화
        foreach (var playerEntry in playerPassStates)
        {
            Physics.IgnoreCollision(collider, playerEntry.Key, false);
        }
        playerPassStates.Clear();
    }
}