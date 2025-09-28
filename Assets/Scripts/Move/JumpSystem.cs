using AnimationEventSystem;
using Cysharp.Threading.Tasks;
using UnityEngine;
using LogSystem;

// 점프 시스템 전용 클래스
public class JumpSystem : MonoBehaviour
{
    [Header("Jump Settings")] [SerializeField] private float jumpForce = 5;
    [SerializeField] private int maxJumpCount = 2;
    [SerializeField] private float jumpCooldown = 0.3f;
    
    [Header("Gravity Settings")]
    [Tooltip("일반적인 상태의 중력 배수입니다. Rigidbody의 Use Gravity가 체크되어 있다면 1이 기본입니다.")]
    [SerializeField] private float defaultGravityScale = 1f;

    [Tooltip("점프 상승 시 적용될 중력 배수입니다. 1보다 작게 설정하면 더 높이 뜹니다.")]
    [SerializeField] private float jumpGravityScale = 0.8f;

    [Tooltip("점프 하강 시 적용될 중력 배수입니다. 1보다 크게 설정하면 더 빨리 떨어집니다.")]
    [SerializeField] private float fallGravityScale = 2.5f;

    [Tooltip("점프 버튼에서 일찍 손을 떼면 적용될 추가 하강 힘입니다.")]
    [SerializeField] private float earlyJumpReleaseForce = 2f;
    
    [Tooltip("벽 점프 직후에 적용될 특수 하강 중력 배수. 일반 하강보다 높게 설정하여 빠르게 떨어지게 합니다.")]
    [SerializeField] private float wallJumpGravityScale = 4.0f;
    
  
    [Header("Wall Jump Settings")]
    public Vector2 wallJumpForce = new Vector2(5f, 7f);
    [SerializeField] private float wallJumpControlLockTime = 0.5f;
    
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


// 물리 업데이트를 위해 FixedUpdate를 사용할 것이므로, 원래 중력 값을 저장해 둡니다.
    private Vector3 gravityBase;

   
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
        
        // 프로젝트의 기본 중력 값을 저장합니다. (보통 (0, -9.81, 0))
        gravityBase = Physics.gravity;
        // 중력은 이 스크립트에서만 제어하도록 Rigidbody의 기본 중력을 끕니다.
        rb.useGravity = false; 
    }


    private void Update()
    {
        UpdateJumpAnimationState();
        SafetyJumpCountReset(); // 안전 체크 추가
    }

    // JumpSystem.cs에 FixedUpdate 함수를 추가하거나 기존 것이 있다면 내용을 합칩니다.

    private void FixedUpdate()
    {
        // 캐릭터의 수직 속도를 확인합니다.
        float verticalVelocity = rb.linearVelocity.y;
        float currentGravityScale; // 사용할 중력 배수를 담을 변수
        // 1. 상승 중일 때 (수직 속도가 0보다 클 때)
        // 1. 만약 벽 점프 중이고 하강하고 있다면, 특별히 더 강한 중력을 적용합니다.
        if (airMovementController.isWallJumping && verticalVelocity < 0)
        {
            currentGravityScale = wallJumpGravityScale;
        }
        // 2. 그 외의 모든 공중 상황
        else if (verticalVelocity > 0)
        {
            
            currentGravityScale = jumpGravityScale;
            // 항상 상승 중력(jumpGravityScale)을 적용합니다.
            //rb.AddForce(gravityBase * jumpGravityScale, ForceMode.Acceleration);

            // // 1-1. 점프 버튼을 계속 누르고 있는가?
            // if (inputHandler.IsJumpHeld) // MovementInputHandler에 'IsJumpHeld' 프로퍼티가 필요합니다. (아래 설명 참고)
            // {
            //     // 상승 중이고 점프 버튼을 누르고 있다면, 낮은 중력을 적용해 더 높이 뜹니다.
            //     rb.AddForce(gravityBase * (jumpGravityScale - defaultGravityScale), ForceMode.Acceleration);
            // }
            // // 1-2. 점프 버튼에서 손을 뗐는가?
            // else
            // {
            //     // 상승 중에 점프 버튼에서 손을 떼면, 더 강한 중력을 적용해 상승을 멈추고 빠르게 하강을 시작합니다.
            //     rb.AddForce(gravityBase * (fallGravityScale - defaultGravityScale), ForceMode.Acceleration);
            //     // 추가적인 하강 힘을 줘서 더 즉각적으로 떨어지는 느낌을 줄 수 있습니다.
            //     rb.AddForce(Vector3.down * earlyJumpReleaseForce, ForceMode.VelocityChange);
            // }
        }
        // 2. 하강 중일 때 (수직 속도가 0보다 작을 때)
        else if (verticalVelocity < 0)
        {
            // 항상 하강 중력(fallGravityScale)을 적용하여 빠르게 떨어지게 합니다.
            currentGravityScale = fallGravityScale;
            //rb.AddForce(gravityBase * fallGravityScale, ForceMode.Acceleration);
            
            //rb.AddForce(gravityBase * (fallGravityScale - defaultGravityScale), ForceMode.Acceleration);
        }
        // 3. 지상에 있거나 속도가 0에 가까울 때
        else
        {
            // 기본 중력만 적용하여 땅에 붙어있도록 합니다.
            currentGravityScale = defaultGravityScale;
            //rb.AddForce(gravityBase * defaultGravityScale, ForceMode.Acceleration);
        }
        rb.AddForce(gravityBase * currentGravityScale, ForceMode.Acceleration);
    }
    
    public void SetData(CharacterData data)
    {
        //jumpForce = data.Char_JumpPower;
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
                    else if (verticalVelocity < -0.1f && !wallDetector.IsWallLanding)
                    {
                        SetJumpState(JumpState.Down);
                    }
                }
            }
            else
            {
                if (!dashSystem.IsDashing)
                {
                    inputHandler.StartGettingMovementInput();
                    inputHandler.StartGettingDashInput();
                    inputHandler.StartGettingAttackInput();
                    inputHandler.StartGettingJumpInput();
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
        //rb.useGravity = true;

        // 방향 기준 설정
        Vector3 horizontalJumpDir = movementPhysics.IsRight ? Vector3.left : Vector3.right;
        Vector3 jumpDirection = new Vector3(horizontalJumpDir.x * wallJumpForce.x, wallJumpForce.y, 0f);

        // 점프 힘 적용
        rb.linearVelocity = Vector3.zero;
        rb.AddForce(jumpDirection, ForceMode.Impulse);
        wallDetector.SetTemporaryInput(horizontalJumpDir);
        //movementPhysics.IsRight = !movementPhysics.IsRight;
        // 에어컨트롤 잠금 요청 (수평 방향 기준만 넘김)
        airMovementController.StartWallJump(horizontalJumpDir, wallJumpControlLockTime);

        IsJumping = true;
        //currentJumpCount = 1;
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
        // y축 속도를 0으로 만들어, 이전 점프의 상승/하강 속도에 관계없이 일정한 힘으로 점프하게 합니다.
        Vector3 velocity = rb.linearVelocity;
        velocity.y = 0;
        rb.linearVelocity = velocity;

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