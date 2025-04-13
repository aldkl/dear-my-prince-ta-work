using UnityEngine;

// 지면 감지 전용 클래스
public class GroundDetector : MonoBehaviour
{
    [Header("Ground Detection Settings")]
    [SerializeField] private float raycastDistance = 0.15f;
    [SerializeField] private float raycastOriginHeight = 0.1f;
    [SerializeField] private LayerMask groundLayer = ~0; // 기본값: 모든 레이어
    [SerializeField] private LayerMask platformLayer = ~0; // 기본값: 모든 레이어
    
    // 상태
    private bool isGrounded = false;
    private bool isOneWayPlatform = false;
    
    // 이벤트
    public delegate void GroundStateChangedHandler(bool isGrounded);
    public event GroundStateChangedHandler OnGroundStateChanged;
    
    public bool IsGrounded => isGrounded;
    public bool IsPlatform => isOneWayPlatform;
    public LayerMask PlatformLayer => platformLayer;
    
    private void FixedUpdate()
    {
        CheckGround();
    }
    
    private void CheckGround()
    {
        var raycasterPos = transform.position + Vector3.up * raycastOriginHeight;
        bool wasGrounded = isGrounded;
        
        // 레이캐스트로 지면 감지
        isGrounded = Physics.Raycast(raycasterPos, Vector3.down, raycastDistance, groundLayer);
        
        isOneWayPlatform = Physics.Raycast(raycasterPos, Vector3.down, raycastDistance, platformLayer);
        
        // 지면 상태가 변경되었을 때만 이벤트 발생
        if (wasGrounded != isGrounded)
        {
            OnGroundStateChanged?.Invoke(isGrounded);
        }
    }
    
    // 디버깅을 위한 시각화
    private void OnDrawGizmosSelected()
    {
        var raycasterPos = transform.position + Vector3.up * raycastOriginHeight;
        Gizmos.color = isGrounded ? Color.green : Color.red;
        Gizmos.DrawLine(raycasterPos, raycasterPos + Vector3.down * raycastDistance);
    }
}