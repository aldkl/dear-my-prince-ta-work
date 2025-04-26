using UnityEngine;

// 공중 이동을 전문적으로 다루는 클래스
public class AirMovementController : MonoBehaviour
{
    [Header("Air Control Settings")]
    [SerializeField] private float airControlMultiplier = 0.6f;
    [SerializeField] private float airAcceleration = 15f;
    [SerializeField] private float airDirectionChangeLimit = 0.2f;
    [SerializeField] private float maxAirSpeed = 7f;
    
    // 참조
    private Rigidbody rb;
    private GroundDetector groundDetector;
    
    // 상태
    private Vector3 lastAirMoveDirection = Vector3.zero;
    private float lastDirectionChangeTime = 0f;
    
    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        groundDetector = GetComponent<GroundDetector>();
    }
    
    // 공중 이동 처리
    public void ProcessAirMovement(Vector3 inputDirection, float moveSpeed)
    {
        if (groundDetector.IsGrounded)
        {
            // 지상에서 이동 시 마지막 방향 업데이트
            if (inputDirection.magnitude > 0.1f)
            {
                lastAirMoveDirection = inputDirection.normalized;
            }
            return; // 지상에서는 공중 이동 로직 적용 안함
        }
        
        // 공중에서 방향 전환 제한 처리
        float currentTime = Time.time;
        Vector3 moveDirection = inputDirection.normalized;
        
        // 이전 방향과 현재 방향의 차이 계산
        float directionDifference = 0;
        if (lastAirMoveDirection.magnitude > 0.1f && moveDirection.magnitude > 0.1f)
        {
            directionDifference = Vector3.Angle(lastAirMoveDirection, moveDirection);
        }
        
        // 방향이 크게 바뀌는 경우 (90도 이상) 제한 시간 체크
        if (directionDifference > 90 && currentTime - lastDirectionChangeTime < airDirectionChangeLimit)
        {
            // 방향 전환 제한 - 이전 방향을 유지하되 약간의 입력 영향 허용
            moveDirection = Vector3.Lerp(lastAirMoveDirection, moveDirection, 0.2f).normalized;
        }
        else if (directionDifference > 90)
        {
            // 방향 전환 허용 및 시간 갱신
            lastDirectionChangeTime = currentTime;
            lastAirMoveDirection = moveDirection;
        }
        
        // 현재 수평 속도 계산
        Vector3 horizontalVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        
        // 목표 수평 속도 계산 (방향 제한 적용됨)
        Vector3 targetVelocity = moveDirection * moveSpeed * airControlMultiplier;
        
        // 현재 속도에서 목표 속도로 부드럽게 전환
        Vector3 newHorizontalVelocity = Vector3.MoveTowards(
            horizontalVelocity, 
            targetVelocity, 
            airAcceleration * Time.fixedDeltaTime
        );
        
        // 최대 공중 속도 제한
        if (newHorizontalVelocity.magnitude > maxAirSpeed)
        {
            newHorizontalVelocity = newHorizontalVelocity.normalized * maxAirSpeed;
        }
        
        // Y축 속도 유지하면서 XZ 평면 속도 적용
        rb.linearVelocity = new Vector3(newHorizontalVelocity.x, rb.linearVelocity.y, newHorizontalVelocity.z);
    }
    
    // 방향 전환 관련 상태 재설정
    public void ResetAirMovementState()
    {
        lastAirMoveDirection = Vector3.zero;
    }
    
    // 공중에서의 회전 처리
    public void ProcessAirRotation(Vector3 direction, Transform characterTransform)
    {
        if (direction.magnitude < 0.1f)
            return;
            
        if (!groundDetector.IsGrounded)
        {
            // 공중에서는 회전 속도를 제한하여 자연스럽게
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            characterTransform.rotation = Quaternion.Slerp(
                characterTransform.rotation, 
                targetRotation, 
                0.15f
            );
        }
    }
    
    // 특정 수평 속도를 유지하면서 점프
    public void PreserveHorizontalVelocityForJump()
    {
        if (!groundDetector.IsGrounded)
        {
            Vector3 horizontalVelocity = new Vector3(rb.linearVelocity.x, 0, rb.linearVelocity.z);
            if (horizontalVelocity.magnitude > 0.1f)
            {
                lastAirMoveDirection = horizontalVelocity.normalized;
            }
        }
    }
}