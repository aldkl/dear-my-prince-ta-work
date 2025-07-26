using UnityEngine;

public class AirMovementController : MonoBehaviour
{
    [Header("Air Control Settings")]
    [SerializeField] private float airControlMultiplier = 0.6f;
    [SerializeField] private float airAcceleration = 15f;
    [SerializeField] private float airDirectionChangeLimit = 0.2f;
    [SerializeField] private float maxAirSpeed = 7f;

    [Header("Wall Slide Settings")]
    [SerializeField] private float wallSlideStartDelay = 0.2f;
    [SerializeField] private float wallSlideSpeed = -2f;

    private Rigidbody rb;
    private GroundDetector groundDetector;
    private WallDetector wallDetector;

    // 상태 변수
    private Vector3 lastAirMoveDirection = Vector3.zero;
    private float lastDirectionChangeTime = 0f;

    private bool isWallJumping = false;
    private float wallJumpControlLockTimer = 0f;
    private Vector3 forcedJumpDirection = Vector3.zero;

    private bool isWallSliding = false;
    private float wallSlideTimer = 0f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        groundDetector = GetComponent<GroundDetector>();
        wallDetector = GetComponent<WallDetector>();
    }

    public void StartWallJump(Vector3 direction, float lockDuration)
    {
        isWallJumping = true;
        forcedJumpDirection = direction.normalized;
        wallJumpControlLockTimer = lockDuration;
        isWallSliding = false;
        wallSlideTimer = 0f;
    }

    public void ProcessAirMovement(Vector3 inputDirection, float moveSpeed)
    {
        if (groundDetector.IsGrounded)
        {
            // 지상일 경우 상태 초기화
            lastAirMoveDirection = inputDirection.magnitude > 0.1f ? inputDirection.normalized : Vector3.zero;
            isWallSliding = false;
            wallSlideTimer = 0f;
            return;
        }

        // 벽 슬라이드 상태 감지
        if (!isWallJumping && wallDetector != null && wallDetector.IsWallLanding)
        {
            wallSlideTimer += Time.fixedDeltaTime;

            if (wallSlideTimer >= wallSlideStartDelay)
            {
                isWallSliding = true;
            }
        }
        else
        {
            isWallSliding = false;
            wallSlideTimer = 0f;
        }

        // 벽 슬라이딩 상태
        if (isWallSliding)
        {
            Vector3 velocity = rb.linearVelocity;
            velocity.y = Mathf.Max(velocity.y, wallSlideSpeed); // 천천히 내려감
            rb.linearVelocity = velocity;
            return; // 슬라이딩 중엔 입력 무시
        }

        // 벽 점프 후 에어컨트롤 잠금 처리
        if (isWallJumping)
        {
            wallJumpControlLockTimer -= Time.fixedDeltaTime;
            if (wallJumpControlLockTimer <= 0f)
            {
                isWallJumping = false;
            }

            inputDirection = forcedJumpDirection;
        }

        // 입력 방향 정규화
        Vector3 moveDirection = inputDirection.normalized;

        // 방향 전환 제한 처리
        float currentTime = Time.time;
        float directionDifference = 0f;

        if (lastAirMoveDirection.magnitude > 0.1f && moveDirection.magnitude > 0.1f)
        {
            directionDifference = Vector3.Angle(lastAirMoveDirection, moveDirection);
        }

        if (directionDifference > 90 && currentTime - lastDirectionChangeTime < airDirectionChangeLimit)
        {
            moveDirection = Vector3.Lerp(lastAirMoveDirection, moveDirection, 0.2f).normalized;
        }
        else if (directionDifference > 90)
        {
            lastDirectionChangeTime = currentTime;
            lastAirMoveDirection = moveDirection;
        }

        // 현재 수평 속도 계산
        Vector3 horizontalVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        Vector3 targetVelocity = moveDirection * moveSpeed * airControlMultiplier;

        // 부드러운 이동
        Vector3 newHorizontalVelocity = Vector3.MoveTowards(
            horizontalVelocity,
            targetVelocity,
            airAcceleration * Time.fixedDeltaTime
        );

        // 속도 제한
        if (newHorizontalVelocity.magnitude > maxAirSpeed)
        {
            newHorizontalVelocity = newHorizontalVelocity.normalized * maxAirSpeed;
        }

        // 수직 속도 유지하며 적용
        rb.linearVelocity = new Vector3(newHorizontalVelocity.x, rb.linearVelocity.y, newHorizontalVelocity.z);
    }

    public void ResetAirMovementState()
    {
        lastAirMoveDirection = Vector3.zero;
        isWallJumping = false;
        isWallSliding = false;
        wallSlideTimer = 0f;
    }

    public void PreserveHorizontalVelocityForJump()
    {
        if (!groundDetector.IsGrounded)
        {
            Vector3 horizontalVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
            if (horizontalVelocity.magnitude > 0.1f)
            {
                lastAirMoveDirection = horizontalVelocity.normalized;
            }
        }
    }

    public void ProcessAirRotation(Vector3 direction, Transform characterTransform)
    {
        if (direction.magnitude < 0.1f || groundDetector.IsGrounded)
            return;

        Quaternion targetRotation = Quaternion.LookRotation(direction);
        characterTransform.rotation = Quaternion.Slerp(characterTransform.rotation, targetRotation, 0.15f);
    }

    public bool IsWallSliding => isWallSliding;
}
