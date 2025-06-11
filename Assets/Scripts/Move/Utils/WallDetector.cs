using UnityEngine;

public class WallDetector : MonoBehaviour
{
    [Header("Wall Detection Settings")]
    [SerializeField] private float wallCheckDistance = 0.5f;
    [SerializeField] private LayerMask wallLayer;
    [SerializeField] private Vector3 wallCheckOffset;
    [SerializeField] private Vector3 boxSize = new Vector3(0.5f, 1f, 0.1f);
    
    public bool IsAgainstWall { get; private set; }
    public Vector3 WallNormal { get; private set; }
    
    public delegate void WallStateChangedHandler(bool isAgainstWall, Vector3 wallNormal);
    public event WallStateChangedHandler OnWallStateChanged;
    
    private void Update()
    {
        CheckWall();
    }
    
    private void CheckWall()
    {
        bool wasAgainstWall = IsAgainstWall;
        Vector3 boxCenter = transform.position + wallCheckOffset + transform.forward * (wallCheckDistance * 0.5f);
        
        bool hitWall = Physics.CheckBox(boxCenter, boxSize * 0.5f, transform.rotation, wallLayer);
        
        if (hitWall)
        {
            // 정확한 벽 노멀을 얻기 위해 추가 레이캐스트 수행
            if (Physics.Raycast(transform.position + wallCheckOffset, transform.forward, out RaycastHit hit, wallCheckDistance, wallLayer))
            {
                IsAgainstWall = true;
                WallNormal = hit.normal;
                
                Debug.DrawRay(transform.position + wallCheckOffset, transform.forward * wallCheckDistance, Color.red);
                Debug.DrawRay(hit.point, hit.normal * 0.5f, Color.green);
            }
            else
            {
                IsAgainstWall = true;
                WallNormal = -transform.forward; // 기본값으로 반대 방향 사용
            }
        }
        else
        {
            IsAgainstWall = false;
            WallNormal = Vector3.zero;
        }
        
        if (wasAgainstWall != IsAgainstWall)
        {
            OnWallStateChanged?.Invoke(IsAgainstWall, WallNormal);
        }
    }
    
    private void OnDrawGizmosSelected()
    {
        Vector3 boxCenter = transform.position + wallCheckOffset + transform.forward * (wallCheckDistance * 0.5f);
        
        Gizmos.color = Color.magenta;
        Gizmos.matrix = Matrix4x4.TRS(boxCenter, transform.rotation, Vector3.one);
        Gizmos.DrawWireCube(Vector3.zero, boxSize);
        Gizmos.matrix = Matrix4x4.identity;
    }
}