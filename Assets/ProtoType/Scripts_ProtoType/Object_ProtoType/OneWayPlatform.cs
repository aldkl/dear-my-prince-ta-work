using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class OneWayPlatform : MonoBehaviour
{
    [SerializeField] private Vector3 entryDirection = Vector3.up;
    [SerializeField] private bool localDirection = false;
    [SerializeField] private OneWayTriggerDetector triggerChild = null; // Inspector에서 할당할 자식 오브젝트
    
    private new BoxCollider collider = null;
    private BoxCollider collisionCheckTrigger = null;

    private void Awake()
    {
        // 메인 콜라이더 설정
        collider = GetComponent<BoxCollider>();
        collider.isTrigger = false;
        
        // 할당된 자식 오브젝트에서 BoxCollider 가져오기
        if (triggerChild != null)
        {
            collisionCheckTrigger = triggerChild.GetComponent<BoxCollider>();
            triggerChild.SetupPlatform(this, collider);
            
        }
        else
        {
            Debug.LogError("OneWayPlatform: Trigger child not assigned in inspector!");
        }
    }
    
    public bool CheckCollisionDirection(Collider other)
    {
        Debug.Log("!!안돼!");
        if (Physics.ComputePenetration(
                collisionCheckTrigger, triggerChild.transform.position, triggerChild.transform.rotation,
                other, other.transform.position, other.transform.rotation,
                out Vector3 collisionDirection, out float penetrationDepth))
        {
            Vector3 direction;
            if (localDirection)
            {
                direction = transform.TransformDirection(entryDirection.normalized);
            }
            else
            {
                direction = entryDirection;
            }
            float dot = Vector3.Dot(direction, collisionDirection);

            if (dot < 0)
            {
                Physics.IgnoreCollision(collider, other, false);
                return false;
            }
            else
            {
                Physics.IgnoreCollision(collider, other, true);
                return true;
            }
        }
        return false;
    }
    
    private void OnDrawGizmosSelected()
    {
        Vector3 direction;
        if (localDirection)
        {
            direction = transform.TransformDirection(entryDirection.normalized);
        }
        else
        {
            direction = entryDirection;
        }
        
        Gizmos.color = Color.red;
        Gizmos.DrawRay(transform.position, direction);
        
        Gizmos.color = Color.green;
        Gizmos.DrawRay(transform.position, -direction);
    }
}