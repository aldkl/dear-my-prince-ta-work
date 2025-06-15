using UnityEngine;

public class GroundDetector : MonoBehaviour
{
    [Header("Ground Detection Settings")]
    [SerializeField] private float raycastDistance = 0.15f;
    [SerializeField] private float raycastOriginHeight = 0.1f;
    [SerializeField] private float raycastSpread = 0.4f;
    [SerializeField] private float raycastOffestX = 0.6f;
    [SerializeField] private LayerMask groundLayer = ~0;
    [SerializeField] private LayerMask platformLayer = ~0;
    [SerializeField] private int minimumHitsRequired = 1;
    
    [Header("Raycast Configuration")]
    [SerializeField] private bool useMultipleRays = false;
    
    private bool isGrounded = false;
    private bool isOneWayPlatform = false;
    private Vector3[] raycastOffsets;
    
    public delegate void GroundStateChangedHandler(bool isGrounded);
    public event GroundStateChangedHandler OnGroundStateChanged;
    
    public bool IsGrounded => isGrounded;
    public bool IsPlatform => isOneWayPlatform;
    public LayerMask PlatformLayer => platformLayer;
    
    private void Awake()
    {
        InitializeRaycastOffsets();
    }
    
    /// <summary>
    /// 3개의 레이캐스트 오프셋 위치를 초기화합니다 (중심, 정면, 뒷면)
    /// </summary>
    private void InitializeRaycastOffsets()
    {
        raycastOffsets = new Vector3[3];
        
        raycastOffsets[0] = Vector3.zero;
        raycastOffsets[1] = new Vector3(raycastOffestX, 0, 0) * raycastSpread;
        raycastOffsets[2] = new Vector3(-raycastOffestX, 0, 0) * raycastSpread;
    }
    
    private void LateUpdate()
    {
        CheckGround();
    }
    
    /// <summary>
    /// 설정된 개수의 레이캐스트를 사용하여 지면을 감지합니다
    /// </summary>
    private void CheckGround()
    {
        bool wasGrounded = isGrounded;
        
        int groundHits = 0;
        int platformHits = 0;
        
        Vector3 basePosition = transform.position + Vector3.up * raycastOriginHeight;
        
        int rayCount = useMultipleRays ? raycastOffsets.Length : 1;
        
        for (int i = 0; i < rayCount; i++)
        {
            Vector3 rayOrigin = basePosition + raycastOffsets[i];
            
            if (Physics.Raycast(rayOrigin, Vector3.down, raycastDistance, groundLayer))
            {
                groundHits++;
            }
            
            if (Physics.Raycast(rayOrigin, Vector3.down, raycastDistance, platformLayer))
            {
                platformHits++;
            }
        }
        
        isGrounded = groundHits >= minimumHitsRequired;
        isOneWayPlatform = platformHits >= minimumHitsRequired;
        
        if (wasGrounded != isGrounded)
        {
            OnGroundStateChanged?.Invoke(isGrounded);
        }
    }
    
    /// <summary>
    /// 디버깅을 위한 레이캐스트 시각화
    /// </summary>
    private void OnDrawGizmosSelected()
    {
        if (raycastOffsets == null) InitializeRaycastOffsets();
        
        Vector3 basePosition = transform.position + Vector3.up * raycastOriginHeight;
        int rayCount = useMultipleRays ? raycastOffsets.Length : 1;
        
        for (int i = 0; i < rayCount; i++)
        {
            Vector3 rayOrigin = basePosition + raycastOffsets[i];
            
            Gizmos.color = isGrounded ? Color.green : Color.red;
            Gizmos.DrawLine(rayOrigin, rayOrigin + Vector3.down * raycastDistance);
            
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(rayOrigin, 0.02f);
        }
    }
}