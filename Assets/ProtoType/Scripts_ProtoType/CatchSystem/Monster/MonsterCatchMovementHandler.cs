using LogSystem;
using UnityEngine;

public class MonsterCatchMovementHandler : MonoBehaviour
{
    private CatchMonsterSO parameters;
    
    private CatchableMonster monster;
    private Rigidbody rb;
    private MonsterWallDetector wallDetector;
    
    public void Initialize(CatchableMonster monster, Rigidbody rb, MonsterWallDetector wallDetector)
    {
        this.monster = monster;
        this.rb = rb;
        this.wallDetector = wallDetector;
    }
    
    public void SetSO(CatchMonsterSO newParameters)
    {
        parameters = newParameters;
    }
    
    public void MoveTowards(Vector3 position, float speed)
    {
        if (!monster.IsCaught()) return;
        
        Vector3 targetPosition = position;
        Vector3 moveDirection = (targetPosition - transform.position);
        float distance = moveDirection.magnitude;
        
        if (IsAgainstWall(moveDirection, speed))
            return;
            
        if (DetectCollisionAlongPath(moveDirection, distance, speed))
            return;
        
        // 충돌이 없으면 목표 위치로 이동
        wallDetector.Reset();
        rb.MovePosition(targetPosition);
    }
    
    private bool IsAgainstWall(Vector3 moveDirection, float speed)
    {
        if (!wallDetector.IsAgainstWall() || !wallDetector.GetWallNormal().HasValue)
            return false;
            
        Vector3 wallNormal = wallDetector.GetWallNormal().Value;
        Vector3 wallPoint = transform.position + wallNormal * 0.01f;
        Vector3 directionToWallPoint = wallPoint - transform.position;
        bool isInsideWall = Vector3.Dot(directionToWallPoint, wallNormal) > 0;
        
        if (!isInsideWall)
            return false;
            
        // 벽을 따라 슬라이딩
        Vector3 wallDirection = Vector3.ProjectOnPlane(moveDirection, wallNormal);
        Vector3 slidePosition = transform.position + wallDirection.normalized * 
            (wallDirection.magnitude * speed * Time.deltaTime);
        slidePosition += wallNormal * 0.01f;
        wallDetector.OnWallSlide?.Invoke();
        rb.MovePosition(slidePosition);
        return true;
    }
    
    private bool DetectCollisionAlongPath(Vector3 moveDirection, float distance, float speed)
    {
        LayerMask raycastMask = ~0 & ~wallDetector.GetIgnoredLayers();
        
        RaycastHit hit;
        if (Physics.SphereCast(transform.position, monster.GetCollider().bounds.extents.magnitude * 0.5f, 
                moveDirection.normalized, out hit, distance, raycastMask))
        {
            if (!hit.collider.isTrigger && hit.collider.gameObject.layer != gameObject.layer)
            {
                // 충돌 감지 시 벽으로 인식하고 안전한 위치로 이동
                wallDetector.SetWallCollision(hit.normal);
                float safeDistance = Mathf.Max(hit.distance - 0.05f, 0);
                Vector3 wallNormal = wallDetector.GetWallNormal().Value;
                Vector3 wallDirection = Vector3.ProjectOnPlane(moveDirection, wallNormal);
                Vector3 safePosition = transform.position + moveDirection.normalized * safeDistance + wallDirection.normalized * 
                    (wallDirection.magnitude * speed * Time.deltaTime);
                
                rb.MovePosition(safePosition);
                return true;
            }
        }
        
        return false;
    }

    public CatchMonsterSO GetParam()
    {
        return parameters;
    }
}