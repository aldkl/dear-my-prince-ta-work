using UnityEngine;

public class AirMovementController : MonoBehaviour
{
    [Header("Air Control Settings")]
    [SerializeField] private float airControlMultiplier = 0.6f;
    [SerializeField] private float airAcceleration = 15f;
    [SerializeField] private float airDirectionChangeLimit = 0.2f;
    [SerializeField] private float maxAirSpeed = 7f;

    [Header("Wall Slide Settings")]
    [SerializeField] private float wallSlideStartDelay = 0.16f;
    [SerializeField] private float wallSlideSpeed = -3.2f;

    private Rigidbody rb;
    private GroundDetector groundDetector;
    private WallDetector wallDetector;
    private Animator animator;
    private MovementInputHandler inputHandler;
    private MovementPhysics movementPhysics;

    // 상태 변수
    private Vector3 lastAirMoveDirection = Vector3.zero;
    private float lastDirectionChangeTime = 0f;

    public bool isWallJumping = false;
    private float wallJumpControlLockTimer = 0f;
    private Vector3 forcedJumpDirection = Vector3.zero;

    private bool isWallSliding = false;
    private float wallSlideTimer = 0f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        groundDetector = GetComponent<GroundDetector>();
        wallDetector = GetComponent<WallDetector>();
        animator = GetComponentInChildren<Animator>();
        inputHandler = GetComponent<MovementInputHandler>();
        movementPhysics = gameObject.GetComponent<MovementPhysics>();
    }

    public void StartWallJump(Vector3 direction, float lockDuration)
    {
        isWallJumping = true;
        forcedJumpDirection = direction.normalized;
        wallJumpControlLockTimer = lockDuration;
        isWallSliding = false;
        wallDetector.IsWallLanding = false;
        
        wallSlideTimer = 0f;
    }
    

    public void ProcessAirMovement(Vector3 inputDirection, float moveSpeed)
    {
        if (groundDetector.IsGrounded)
        {
            // 지상일 경우 상태 초기화
            lastAirMoveDirection = inputDirection.magnitude > 0.1f ? inputDirection.normalized : Vector3.zero;
            isWallSliding = false;
            ResetAirMovementState();
            wallSlideTimer = 0f;
            return;
        }

        Vector3 inputDir = inputHandler.MovementDirection;
        if (wallDetector.IsWallLanding || isWallJumping)
        {    
            float inputX = inputDir.x;
            bool pressingSameAsFacing = (!movementPhysics.IsRight && inputX > 0.1f) || (movementPhysics.IsRight && inputX < -0.1f);
            if (pressingSameAsFacing)
            {
                lastAirMoveDirection = inputDirection.magnitude > 0.1f ? inputDirection.normalized : Vector3.zero;
                ResetAirMovementState();
                wallSlideTimer = 0f;
                
                
                return;
            }
        }
        // 벽 슬라이드 상태 감지
        if (!isWallJumping && wallDetector != null && wallDetector.IsWallLanding)
        {
            wallSlideTimer += Time.fixedDeltaTime;
            
            rb.useGravity = false; // 중력 제거
            rb.linearVelocity = Vector3.zero;
            
            
            if (wallSlideTimer >= wallSlideStartDelay)
            {
                isWallSliding = true;
                
                AnimationUtil.SetBool(animator, ParamHash.BIsWallSlideOn, true);
            }
        }
        else
        {
            isWallSliding = false;
            wallDetector.IsWallLanding = false;
            wallSlideTimer = 0f;
        }

        // 벽 슬라이딩 상태
        if (isWallSliding)
        {
            if (!wallDetector.IsAgainstWall)
            {
                ResetAirMovementState();
                return;
            }
            float inputX = inputDir.x;

            bool pressingAwayFromWall = (movementPhysics.IsRight && inputX < -0.1f)   // 벽이 오른쪽, 왼쪽 입력
                                        || (!movementPhysics.IsRight && inputX > 0.1f); // 벽이 왼쪽, 오른쪽 입력

            if (pressingAwayFromWall)
            {
                // 즉시 벽에서 떨어짐
                isWallSliding = false;
                rb.useGravity = true;
                return;
            }
            
            rb.useGravity = false; // 중력 제거
            Vector3 velocity = rb.linearVelocity;
            velocity.y = wallSlideSpeed; // 확실하게 고정
            rb.linearVelocity = velocity;
            
            
            return;
        }

        // 벽 점프 후 에어컨트롤 잠금 처리
        if (isWallJumping)
        {
            wallJumpControlLockTimer -= Time.fixedDeltaTime;
            if (wallJumpControlLockTimer <= 0f)
            {
                Vector3 direction;
                direction = !movementPhysics.IsRight ? Vector3.left : Vector3.right;
                
                transform.rotation = Quaternion.LookRotation(direction);
                
                isWallJumping = false;
                wallDetector.iswallCheckReverse = 1;
                AnimationUtil.SetFloat(animator, ParamHash.BLeftTrue, movementPhysics.IsRight ? 0 : 1);
                AnimationUtil.SetBool(animator, ParamHash.BIsWallCling, false);
                AnimationUtil.SetBool(animator, ParamHash.BIsWallJump, false);
                AnimationUtil.SetBool(animator, ParamHash.BIsWallSlideOn, false);
                inputHandler.StartGettingMovementInput();
                inputHandler.StartGettingDashInput();
                inputHandler.StartGettingAttackInput();
                inputHandler.StartGettingJumpInput();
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
        Vector3 targetVelocity = moveDirection * (moveSpeed * airControlMultiplier);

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

    public void ReSlidingReset()
    {
        isWallJumping = false;
        isWallSliding = false;
        wallSlideTimer = 0f;
                
        AnimationUtil.SetBool(animator, ParamHash.BIsWallCling, false);
        AnimationUtil.SetBool(animator, ParamHash.BIsWallJump, false);
        AnimationUtil.SetBool(animator, ParamHash.BIsWallSlideOn, false);
        inputHandler.StartGettingMovementInput();
        inputHandler.StartGettingDashInput();
        inputHandler.StartGettingAttackInput();
        inputHandler.StartGettingJumpInput();
    }
    
    public void ResetAirMovementState()
    {
        lastAirMoveDirection = Vector3.zero;
        isWallJumping = false;
        isWallSliding = false;
        wallSlideTimer = 0f;
        wallDetector.IsWallLanding = false;
        wallDetector.overrideInputDir =  Vector2.zero;
        rb.useGravity = true; // 중력 복구
        
        AnimationUtil.SetBool(animator, ParamHash.BIsWallCling, false);
        AnimationUtil.SetBool(animator, ParamHash.BIsWallJump, false);
        AnimationUtil.SetBool(animator, ParamHash.BIsWallSlideOn, false);
        
        inputHandler.StartGettingMovementInput();
        inputHandler.StartGettingDashInput();
        inputHandler.StartGettingAttackInput();
        inputHandler.StartGettingJumpInput();
        Debug.Log("중력 온");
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
