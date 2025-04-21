using UnityEngine;

public class WallDetector : MonoBehaviour
{
    [Header("Wall Detection Settings")]
    [SerializeField] private float wallCheckDistance = 0.5f;
    [SerializeField] private LayerMask wallLayer;
    [SerializeField] private Vector3 wallCheckOffset;
    
    public bool IsAgainstWall { get; private set; }
    public Vector3 WallNormal { get; private set; }
    
    // 이벤트 정의
    public delegate void WallStateChangedHandler(bool isAgainstWall, Vector3 wallNormal);
    public event WallStateChangedHandler OnWallStateChanged;
    
    private void Update()
    {
        CheckWall();
    }
    
    private void CheckWall()
    {
        RaycastHit hit;
        bool wasAgainstWall = IsAgainstWall;
        Vector3 forwardDirection = transform.forward;
        
        // 전방 방향으로만 레이캐스트 발사
        bool hitWall = Physics.Raycast(transform.position + wallCheckOffset, forwardDirection, out hit, wallCheckDistance, wallLayer);
        
        if (hitWall)
        {
            // 벽에 닿았을 때
            IsAgainstWall = true;
            WallNormal = hit.normal;
            
            // 디버그용 레이 표시
            Debug.DrawRay(transform.position + wallCheckOffset, forwardDirection * wallCheckDistance, Color.red);
            Debug.DrawRay(hit.point, hit.normal * 0.5f, Color.green);
        }
        else
        {
            IsAgainstWall = false;
            WallNormal = Vector3.zero;
        }
        
        // 상태가 변경되었을 때만 이벤트 발생
        if (wasAgainstWall != IsAgainstWall)
        {
            OnWallStateChanged?.Invoke(IsAgainstWall, WallNormal);
        }
    }
    
    // 인스펙터에서 디버깅을 위한 시각화
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.magenta;
        Gizmos.DrawRay(transform.position + wallCheckOffset, transform.forward * wallCheckDistance);
    }
}