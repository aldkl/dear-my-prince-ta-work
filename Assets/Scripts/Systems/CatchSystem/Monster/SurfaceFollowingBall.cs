using UnityEngine;

public class SurfaceFollowingBall : MonoBehaviour
{
    public float moveSpeed = 5f;
    public float surfaceDistance = 0.5f;
    public float raycastDistance = 1f;
    public int raycastCount = 8;
    public LayerMask surfaceLayer;
    
    private Vector3 moveDirection;
    private Vector3 surfaceNormal;
    private bool isOnSurface;
    
    void Update()
    {
        DetectSurfaces();
        
        if (isOnSurface)
        {
            Vector2 inputDirection = new Vector2(Input.GetAxis("Horizontal"), Input.GetAxis("Vertical")).normalized;
            
            if (inputDirection.magnitude > 0.1f)
            {
                CalculateMoveDirection(inputDirection);
                MoveAlongSurface();
            }
        }
    }
    
    void DetectSurfaces()
    {
        RaycastHit closestHit = new RaycastHit();
        float closestDistance = float.MaxValue;
        bool hitAnySurface = false;
        Vector3 avgNormal = Vector3.zero;
        int surfaceCount = 0;
        
        // XY 평면에 대해서만 레이캐스트 발사
        for (int i = 0; i < raycastCount; i++)
        {
            float angle = i * (360f / raycastCount);
            // XY 평면에서의 방향 벡터 (Z=0)
            Vector3 direction = new Vector3(
                Mathf.Cos(angle * Mathf.Deg2Rad), 
                Mathf.Sin(angle * Mathf.Deg2Rad), 
                0
            );
            
            RaycastHit hit;
            if (Physics.Raycast(transform.position, direction, out hit, raycastDistance, surfaceLayer))
            {
                hitAnySurface = true;
                
                if (hit.distance < closestDistance)
                {
                    closestDistance = hit.distance;
                    closestHit = hit;
                }
                
                // 법선의 Z 성분은 무시하고 XY 평면에 투영
                Vector3 projectedNormal = new Vector3(hit.normal.x, hit.normal.y, 0).normalized;
                avgNormal += projectedNormal;
                surfaceCount++;
                
                Debug.DrawRay(transform.position, direction * hit.distance, Color.red);
            }
            else
            {
                Debug.DrawRay(transform.position, direction * raycastDistance, Color.green);
            }
        }
        
        isOnSurface = hitAnySurface;
        
        if (isOnSurface)
        {
            if (surfaceCount > 1)
            {
                // 다중 표면 접촉 시 평균 법선 사용 (코너 부분)
                surfaceNormal = (avgNormal / surfaceCount).normalized;
            }
            else
            {
                // 단일 표면 접촉
                // 법선의 Z 성분은 무시하고 XY 평면에 투영
                surfaceNormal = new Vector3(closestHit.normal.x, closestHit.normal.y, 0).normalized;
            }
            
            // 표면과의 거리 유지
            if (closestDistance < surfaceDistance)
            {
                transform.position += surfaceNormal * (surfaceDistance - closestDistance);
            }
            
            // 항상 Z 위치 유지
            Vector3 pos = transform.position;
            transform.position = pos;
        }
    }
    
    void CalculateMoveDirection(Vector2 inputDirection)
    {
        // 2D 전용 접선 계산
        // 법선의 수직 방향 (시계 방향으로 90도 회전)을 계산하지만 3D 벡터로 유지
        Vector3 tangent = new Vector3(-surfaceNormal.y, surfaceNormal.x, 0).normalized;
        
        // 입력 방향을 3D로 변환 (Z=0)
        Vector3 input3D = new Vector3(inputDirection.x, inputDirection.y, 0);
        
        // 입력 방향과 접선 방향의 내적을 통해 이동 방향 결정
        float directionMultiplier = Vector3.Dot(input3D, tangent);
        moveDirection = tangent * Mathf.Sign(directionMultiplier);
    }
    
    void MoveAlongSurface()
    {
        // 이동 적용
        transform.position += moveDirection * moveSpeed * Time.deltaTime;
        
        // Z축 위치 유지
        Vector3 pos = transform.position;
        pos.z = 0;
        transform.position = pos;
        
        // 이동 방향으로 추가 레이캐스트 (앞쪽 방향)
        RaycastHit forwardHit;
        if (Physics.Raycast(transform.position, moveDirection, out forwardHit, raycastDistance, surfaceLayer))
        {
            // 앞쪽 표면 감지 시 (코너 접근 중) - 앞쪽 법선 반영
            Vector3 forwardNormal = new Vector3(forwardHit.normal.x, forwardHit.normal.y, 0).normalized;
            Vector3 newNormal = Vector3.Lerp(surfaceNormal, forwardNormal, 0.5f).normalized;
            
            // 앞쪽 표면과 충돌을 피하도록 위치 조정
            if (forwardHit.distance < surfaceDistance)
            {
                transform.position += newNormal * 0.01f;
                
                // 새 법선에 기반한 새 이동 방향 계산
                Vector3 newTangent = new Vector3(-newNormal.y, newNormal.x, 0).normalized;
                float directionMultiplier = Vector3.Dot(moveDirection, newTangent);
                moveDirection = newTangent * Mathf.Sign(directionMultiplier);
            }
        }
    }
    
    void OnDrawGizmos()
    {
        if (isOnSurface)
        {
            // 표면 법선 시각화
            Gizmos.color = Color.blue;
            Gizmos.DrawRay(transform.position, surfaceNormal);
            
            // 이동 방향 시각화
            Gizmos.color = Color.yellow;
            Gizmos.DrawRay(transform.position, moveDirection);
        }
    }
}