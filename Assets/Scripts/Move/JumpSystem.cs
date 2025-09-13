using AnimationEventSystem;
using Cysharp.Threading.Tasks;
using UnityEngine;
using LogSystem;

// 점프 시스템 전용 클래스
public class JumpSystem : MonoBehaviour
{
    [Header("Jump Settings")] [SerializeField]
    private int jumpForce = 5;

    [SerializeField] private int maxJumpCount = 2;
    [SerializeField] private float jumpCooldown = 0.3f;
    [SerializeField] private float wallJumpControlLockTime = 0.5f;
    [Header("Wall Jump Settings")]
    public Vector2 wallJumpForce = new Vector2(5f, 7f);
    // 참조
    private Rigidbody rb;
    private GroundDetector groundDetector;
    private Animator animator;
    private Collider myCollider;
    private MovementPhysics movementPhysics;
    private MovementInputHandler inputHandler;
    private DashSystem dashSystem;

    private WallDetector wallDetector;
    private AirMovementController airMovementController;




    // 상태
    internal int currentJumpCount = 0;
    private float lastJumpTime = -1f;
    internal bool IsJumping = false;
    private float lastGroundCheckTime = -1f; // 안전 체크용 타이머 추가
    // 이벤트 - 외부에서 점프 애니메이션 트리거 등을 위해 사용 가능
    public delegate void JumpEventHandler(int jumpCount);

    public event JumpEventHandler OnJump;
    public event JumpEventHandler OnLand;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        animator = GetComponentInChildren<Animator>(); // 자식에서 첫 번째 Animator 컴포넌트 가져오기
        groundDetector = GetComponent<GroundDetector>();
        myCollider = GetComponent<Collider>();
        movementPhysics = GetComponent<MovementPhysics>();
        dashSystem = GetComponent<DashSystem>();
        wallDetector = GetComponent<WallDetector>();
        airMovementController = GetComponent<AirMovementController>();
        inputHandler = GetComponent<MovementInputHandler>();
    }


    private void Update()
    {
        UpdateJumpAnimationState();
        SafetyJumpCountReset(); // 안전 체크 추가
    }

    public void SetData(CharacterData data)
    {
        jumpForce = data.Char_JumpPower;
    }

    private void UpdateJumpAnimationState()
    {
        if (rb != null)
        {
            float verticalVelocity = rb.linearVelocity.y;

            // 점프 중이거나 공중에 있을 때 상태 업데이트
            if (IsJumping || !groundDetector.IsGrounded)
            {
                if (!movementPhysics.IsSpline)
                {
                    if (verticalVelocity > 0.1f)
                    {
                        SetJumpState(JumpState.Up);
                    }
                    else if (verticalVelocity < -0.1f)
                    {
                        SetJumpState(JumpState.Down);
                    }
                }
            }

            if (!groundDetector.IsGrounded && animator.GetBool("bJumpLanding")) //점프 한 상태라고 잘못 되어있음. 6.13이거 안쓰는것 같음
            {
                Debug.Log("JumpLanding");
                AnimationUtil.SetBool(animator, ParamHash.BJumpLanding, false);
                AnimationUtil.SetBool(animator, ParamHash.BIsWallJump, false);
                AnimationUtil.SetBool(animator, ParamHash.BIsGrounded, true);
                
                IsJumping = false;
            }
        }
    }
    
    private void SafetyJumpCountReset()
    {
        // 바닥에 닿았는데 IsJumping이 여전히 true인 경우 강제 초기화
        if (groundDetector.IsGrounded && IsJumping)
        {
            if (lastGroundCheckTime < 0)
            {
                lastGroundCheckTime = Time.time;
            }
        
            // 바닥에 0.2초 이상 있으면 점프 상태 강제 해제
            if (Time.time - lastGroundCheckTime >= 0.2f)
            {
                DevLog.LogWarning("JumpSystem: Force resetting IsJumping flag (grounded but still jumping)");
                // 착지 시 점프 카운트 초기화
                int previousJumpCount = currentJumpCount;
                ResetJumpCount();

                SetJumpState(JumpState.Landing);
                AnimationUtil.SetBool(animator, ParamHash.BIsGrounded, true);
                //StateTriggerList.Instance.SetUsedAllJumpCount(false);
                IsJumping = false;
                OnLand?.Invoke(previousJumpCount);
            }
        }
        else
        {
            lastGroundCheckTime = -1f;
        }
    }
    private enum JumpState
    {
        Ready,
        Up,
        Down,
        Landing
    }

    private void SetJumpState(JumpState state)
    {
        AnimationUtil.SetBool(animator, ParamHash.BJumpUp, state == JumpState.Up);
        AnimationUtil.SetBool(animator, ParamHash.BJumpDown, state == JumpState.Down);
        AnimationUtil.SetBool(animator, ParamHash.BJumpLanding, state == JumpState.Landing);
    }


    private void OnEnable()
    {
        if (groundDetector != null)
        {
            groundDetector.OnGroundStateChanged += HandleGroundStateChanged;
        }
    }

    private void OnDisable()
    {
        if (groundDetector != null)
        {
            groundDetector.OnGroundStateChanged -= HandleGroundStateChanged;
        }
    }

    // 지면 상태 변경 이벤트 핸들러
    private void HandleGroundStateChanged(bool isGrounded)
    {
        if (isGrounded)
        {
            // 착지 시 점프 카운트 초기화
            int previousJumpCount = currentJumpCount;
            ResetJumpCount();

            SetJumpState(JumpState.Landing);
            AnimationUtil.SetBool(animator, ParamHash.BIsGrounded, true);
            //StateTriggerList.Instance.SetUsedAllJumpCount(false);
            IsJumping = false;
            FMODManager.Instance.PlayOneShot("event:/Master/SFX/PC/SFX_PC_Jump", FMODPlus.AudioType.SFX, "Jump_Type", 2, transform.position);
            // 착지 이벤트 발생 (이전 점프 카운트 정보 전달)
            OnLand?.Invoke(previousJumpCount);
        }
        else
        {
            AnimationUtil.SetBool(animator, ParamHash.BIsGrounded, false);
            if (!IsJumping)
            {
                currentJumpCount++; //점프 없이 내려갈때 2중 점프 방지 코드
            }
        }
    }

    // 점프 요청 처리
    public bool TryJump()
    {
        var cooldownPassed = IsCoolDownPassed();
        bool canFirstJump = groundDetector.IsGrounded && currentJumpCount < maxJumpCount && cooldownPassed;
        bool canDoubleJump = !groundDetector.IsGrounded && currentJumpCount < maxJumpCount && cooldownPassed;

        if (canFirstJump || canDoubleJump)
        {
            // 첫 번째 점프 또는 두 번째 점프 모두 처리
            lastJumpTime = Time.time;
            FMODManager.Instance.PlayOneShot("event:/Master/SFX/PC/SFX_PC_Jump", FMODPlus.AudioType.SFX, "Jump_Type", currentJumpCount, transform.position);
            currentJumpCount++;

            // 이벤트 발생
            OnJump?.Invoke(currentJumpCount);


            // 즉시 점프 상태로 설정 (두 번째 점프의 경우)
            if (canDoubleJump)
            {
                AnimationUtil.SetTrigger(animator, ParamHash.TSJump);
            }
            else
            {
                AnimationUtil.SetTrigger(animator, ParamHash.TFJump);
            }

            PerformJump();
            IsJumping = true;
            
            return true;
        }

        return false;
    }

    public bool TryUnderJump()
    {
        Vector3 raycasterPos = transform.position + Vector3.up * 0.1f;
        RaycastHit hit;
        if (Physics.Raycast(raycasterPos, Vector3.down, out hit, 0.3f, groundDetector.PlatformLayer))
        {
            // OneWayPlatform 컴포넌트 찾기
            OneWayPlatform platform = hit.collider.GetComponent<OneWayPlatform>();
            if (platform != null)
            {
                // 플랫폼 무시 설정
                platform.IgnorePlatformCollision(myCollider);

                //// 아래로 살짝 힘을 가해 플랫폼을 통과하게 함
                rb.AddForce(Vector3.down * 1.5f, ForceMode.Impulse);
                //
                //// 애니메이션 설정
                //animator.SetBool("bIsGrounded", false);
                return true;
            }
        }

        return false;
    }
    
    public bool TryWallJump()
    {
        
        if (!groundDetector.IsGrounded && wallDetector != null && wallDetector.IsWallLanding)
        {
            Debug.Log("Wall jump!!");
            // 애니메이션 처리
            AnimationUtil.SetBool(animator, ParamHash.BIsWallSlideOn, false);
            AnimationUtil.SetBool(animator, ParamHash.BIsWallCling, false);
            AnimationUtil.SetBool(animator, ParamHash.BIsWallJump, true);
            
            inputHandler.StopGettingMovementInput();
            inputHandler.StopGettingDashInput();
            inputHandler.StopGettingAttackInput();        
            inputHandler.StopGettingJumpInput();
            return true;
        }

        return false;
    }

    [AnimationBoolEvent("PlayerController_IsWallJump")]
    private void WallJump()
    {
        rb.useGravity = true;

        // 방향 기준 설정
        Vector3 horizontalJumpDir = movementPhysics.IsRight ? Vector3.left : Vector3.right;
        Vector3 jumpDirection = new Vector3(horizontalJumpDir.x * wallJumpForce.x, wallJumpForce.y, 0f);

        // 점프 힘 적용
        rb.linearVelocity = Vector3.zero;
        rb.AddForce(jumpDirection, ForceMode.Impulse);

        // 에어컨트롤 잠금 요청 (수평 방향 기준만 넘김)
        airMovementController.StartWallJump(horizontalJumpDir, wallJumpControlLockTime);

        IsJumping = true;
        currentJumpCount = 1;
        wallDetector.RegisterWallJump(); // 벽 감지 쿨타임 시작

        // 애니메이션 상태 설정
        AnimationUtil.SetBool(animator, ParamHash.BIsWallSlideOn, false);
        AnimationUtil.SetBool(animator, ParamHash.BIsWallCling, false);
        AnimationUtil.SetBool(animator, ParamHash.BIsWallJump, true);

        OnJump?.Invoke(currentJumpCount);
    }


    public bool IsCoolDownPassed()
    {
        bool cooldownPassed = Time.time - lastJumpTime >= jumpCooldown;
        return cooldownPassed;
    }

    // 실제 점프 물리 처리
    private void PerformJump()
    {
        if (currentJumpCount > 0)
        {
            // 이단 점프 시 상승 속도 초기화
            Vector3 velocity = rb.linearVelocity;
            velocity.y = 0;
            rb.linearVelocity = velocity;
        }

        // 점프 힘 적용
        rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
        
        
    }

    // 점프 카운트 초기화
    public void ResetJumpCount()
    {
        if (currentJumpCount > 0)
        {
            currentJumpCount = 0;
        }
    }

    // 현재 점프 상태 확인용 프로퍼티들
    public int CurrentJumpCount => currentJumpCount;
    public bool CanJump => groundDetector.IsGrounded || currentJumpCount < maxJumpCount;
    public float LastJumpTime => lastJumpTime;
}