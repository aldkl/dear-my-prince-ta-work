using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class OneWayPlatform : MonoBehaviour
{
    [SerializeField] private Vector3 entryDirection = Vector3.up;
    [SerializeField] private bool localDirection = false;
    [SerializeField] private OneWayTriggerDetector triggerChild = null;
    [SerializeField] private float entryThreshold = 0.3f;

    private new BoxCollider collider = null;
    private bool allowPlayerToPass = false;
    private bool playerToPass = false;
    private Collider playerCollider = null;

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
        // 플레이어가 있고 통과 상태가 설정된 경우 충돌 무시 적용
        if (playerCollider != null)
        {
            Physics.IgnoreCollision(collider, playerCollider, playerToPass);
        }
    }

    public void HandleTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") && !allowPlayerToPass)
        {
            Rigidbody rb = other.attachedRigidbody;
            if (rb == null) return;

            playerCollider = other;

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

            playerToPass = CheckShouldPassPlatform(approachDirection);

            // 디버그 로그
            if (allowPlayerToPass)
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
        if (other.CompareTag("Player") && other == playerCollider)
        {
            // 충돌 상태 복원
            Physics.IgnoreCollision(collider, playerCollider, false);

            // 플레이어 참조 제거
            playerCollider = null;
            allowPlayerToPass = false;

            Debug.Log("플레이어 트리거 이탈, 충돌 복원: " + other.name);
        }

        if (allowPlayerToPass)
        {
            allowPlayerToPass = false;
            Debug.Log("플레이어!!!!");
        }
    }

    // 아래 점프용 메서드 - 플레이어 충돌 상태를 무조건 통과로 설정
    public void IgnorePlatformCollision(Collider other)
    {
        // 충돌 상태를 통과로 설정
        allowPlayerToPass = true;
        // 즉시 적용
        Physics.IgnoreCollision(collider, other, true);

        Debug.Log($"아래 점프 요청: 플랫폼 {gameObject.name}과 플레이어 간의 충돌 무시 설정");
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
        Vector3 direction = localDirection
            ? transform.TransformDirection(entryDirection.normalized)
            : entryDirection.normalized;

        Gizmos.color = Color.green;
        Gizmos.DrawRay(transform.position, direction * 2f);

        Gizmos.color = Color.red;
        Gizmos.DrawRay(transform.position, -direction * 2f);
    }

    private void OnDestroy()
    {
        // 충돌 무시 상태 초기화
        if (playerCollider != null)
        {
            Physics.IgnoreCollision(collider, playerCollider, false);
        }
    }
}