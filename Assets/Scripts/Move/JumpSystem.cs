using AnimationEventSystem;
using Cysharp.Threading.Tasks;
using UnityEngine;
using LogSystem;

public class JumpSystem : MonoBehaviour
{
    [Header("Jump Settings")] 
    [SerializeField] private float jumpForce = 5f;
    [SerializeField] private float secondjumpForce = 5f;
    [SerializeField] private int maxJumpCount = 2;
    [SerializeField] private float jumpCooldown = 0.3f;

    [Header("Gravity Settings")]
    [SerializeField] private float defaultGravityScale = 1f;     // 평상시
    [SerializeField] private float jumpGravityScale = 0.9f;      // 상승 중(살짝 약하게)
    [SerializeField] private float fallGravityScale = 2.2f;      // 하강 중(살짝 강하게)
    [SerializeField] private float wallJumpGravityScale = 2.8f;  // 벽점프/직후 가속

    // ▼ 벽점프 직후 '다음 점프 1회' 중력 보정(곱연산)
    [SerializeField] private float secondJumpUpGravityMul   = 1.20f; // (상승) 점프 중력 배수
    [SerializeField] private float secondJumpFallGravityMul = 1.35f; // (하강) 낙하 중력 배수
    [SerializeField] private float secondJumpBoostMaxDur    = 0.60f; // 부스트 최대 지속(초)

    [Header("Wall Jump – Time Based")]
    [Tooltip("벽점프 시작 시 수평 초기 속도")]
    [SerializeField] private float wallJumpStartSpeed = 12f;

    [Tooltip("감속 종료 시점의 수평 속도(0~)")]
    [SerializeField] private float wallJumpEndSpeed = 1.5f;

    [Tooltip("속도를 시간으로 제어하는 총 지속 시간(초)")]
    [SerializeField] private float wallJumpDuration = 0.35f;

    [Tooltip("속도 감쇠 커브(0~1 구간). 0에서 1로 갈수록 느려짐")]
    [SerializeField] private AnimationCurve wallJumpSpeedCurve =
        AnimationCurve.EaseInOut(0f, 0f, 1f, 1f); // t=0 빠름 -> t=1 느림

    [Tooltip("살짝 포물선 느낌을 주는 추가 상승 보정(가벼운 양수면 초반 ‘살짝’ 더 뜸)")]
    [SerializeField] private float wallJumpLiftAccel = 0f;

    [Tooltip("Lift 가중 커브(0~1 구간에서 초반만 살짝 위로)")]
    [SerializeField] private AnimationCurve wallJumpLiftCurve =
        new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.25f, 0f), new Keyframe(1f, 0f));

    [Header("Wall Jump Impulse (Vertical)")]
    [Tooltip("수직 임펄스는 기존처럼 사용(포물선의 높이 결정)")]
    public Vector2 wallJumpForce = new Vector2(5f, 7f);

    [Tooltip("입력 잠금 시간(에어컨트롤 해제까지)")]
    [SerializeField] private float wallJumpControlLockTime = 0.4f;

    [Tooltip("반대 벽에 부딪히면 시간 제어 즉시 해제")]
    [SerializeField] private bool cancelOnOppositeWall = true;

    // refs
    private Rigidbody rb;
    private GroundDetector groundDetector;
    private Animator animator;
    private Collider myCollider;
    private MovementPhysics movementPhysics;
    private MovementInputHandler inputHandler;
    private DashSystem dashSystem;
    private WallDetector wallDetector;
    private AirMovementController airMovementController;

    // state
    private Vector3 gravityBase;
    internal int currentJumpCount = 0;
    private float lastJumpTime = -1f;
    internal bool IsJumping = false;
    private float lastGroundCheckTime = -1f;

    private bool useJumpGravityAfterWallJump = false; // 벽점프 종료 직후 벽점프 중력 강제

    // --- Time-based wall jump state ---
    private bool timedWallJumpActive = false;
    private float timedWallJumpTimer = 0f;     // 0~duration
    private Vector3 timedWallJumpDir = Vector3.zero;


    // events
    public delegate void JumpEventHandler(int jumpCount);
    public event JumpEventHandler OnJump;
    public event JumpEventHandler OnLand;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        animator = GetComponentInChildren<Animator>();
        groundDetector = GetComponent<GroundDetector>();
        myCollider = GetComponent<Collider>();
        movementPhysics = GetComponent<MovementPhysics>();
        dashSystem = GetComponent<DashSystem>();
        wallDetector = GetComponent<WallDetector>();
        airMovementController = GetComponent<AirMovementController>();
        inputHandler = GetComponent<MovementInputHandler>();

        gravityBase = Physics.gravity;
        rb.useGravity = false; // 중력은 여기서만 제어
    }

    private void Update()
    {
        UpdateJumpAnimationState();
        SafetyJumpCountReset();
    }

    private void FixedUpdate()
    {
        if (timedWallJumpActive)
            UpdateTimedWallJump();

        float vy = rb.linearVelocity.y;
        bool inAir = !groundDetector.IsGrounded;

        // ✅ 2번째(더블) 점프 판단: 공중 + 점프 중 + 점프카운트 2 이상
        bool isSecondJump = inAir && IsJumping && currentJumpCount >= 2;

        // ✅ 벽점프 직후 강제 벽점프 중력: 공중 + 듀레이션 아님 + 플래그 on
        bool afterWallJump = inAir && !timedWallJumpActive && useJumpGravityAfterWallJump;

        float gScale;

        // 우선순위: 벽점프 듀레이션 > 2번째 점프 > 벽점프 직후 강제 > 일반
        if (timedWallJumpActive)
        {
            gScale = wallJumpGravityScale;
        }
        else if (isSecondJump)
        {
            gScale = (vy > 0f)
                ? jumpGravityScale * secondJumpUpGravityMul
                : fallGravityScale * secondJumpFallGravityMul;
            //DevLog.Log(" currentJumpCount :  " + currentJumpCount);
        }
        else if (afterWallJump)
        {
            gScale = wallJumpGravityScale;
        }
        else
        {
            gScale = (vy > 0f) ? jumpGravityScale
                : (vy <= 0f ? fallGravityScale : defaultGravityScale);
        }

        //DevLog.Log($"[Gravity] vy:{vy:F3} inAir:{inAir} 2nd:{isSecondJump} wallDur:{timedWallJumpActive} after:{afterWallJump} g:{gScale:F3}");
        rb.AddForce(gravityBase * gScale, ForceMode.Acceleration);
    }



    private void UpdateTimedWallJump()
    {
        timedWallJumpTimer += Time.fixedDeltaTime;
        float t = Mathf.Clamp01(timedWallJumpTimer / Mathf.Max(0.0001f, wallJumpDuration));

        // 속도 감쇠: 시작은 빠르게, 점차 느리게
        float speed01 = wallJumpSpeedCurve != null ? Mathf.Clamp01(wallJumpSpeedCurve.Evaluate(t)) : t;
        float targetSpeed = Mathf.Lerp(wallJumpStartSpeed, wallJumpEndSpeed, speed01);

        // 수평 속도 적용(포물선의 x축 감속)
        Vector3 v = rb.linearVelocity;
        v.x = timedWallJumpDir.x * targetSpeed;
        v.z = 0f;
        rb.linearVelocity = v;

        // ‘살짝’ 포물선 미학용 추가 상승(선택)
        if (wallJumpLiftAccel > 0f && wallJumpLiftCurve != null && vyPositiveWindow())
        {
            float lift = wallJumpLiftCurve.Evaluate(t) * wallJumpLiftAccel;
            if (lift > 0f) rb.AddForce(Vector3.up * lift, ForceMode.Acceleration);
        }

        // 조기 종료 조건
        // 종료 시점
        if (groundDetector.IsGrounded ||
            t >= 1f ||
            (cancelOnOppositeWall && wallDetector != null && wallDetector.IsWallLanding))
        {
            timedWallJumpActive = false;
            airMovementController.isWallJumping = false;

            // ✅ 공중에서 끝났다면 '직후 프레임'에 벽점프 중력 유지
            useJumpGravityAfterWallJump = !groundDetector.IsGrounded;
        }


        bool vyPositiveWindow() => rb.linearVelocity.y >= -0.1f; // 상승/정점 근방에서만 보정
    }

    public void SetData(CharacterData data) { /* jumpForce = data.Char_JumpPower; */ }

    private void UpdateJumpAnimationState()
    {
        if (rb == null) return;
        float vy = rb.linearVelocity.y;

        if (IsJumping || !groundDetector.IsGrounded)
        {
            if (!movementPhysics.IsSpline)
            {
                if (vy > 0.1f) SetJumpState(JumpState.Up);
                else if (vy < -0.1f && !wallDetector.IsWallLanding) SetJumpState(JumpState.Down);
            }
        }
        else
        {
            if (!dashSystem.IsDashing)
            {
                inputHandler.StartGettingMovementInput("TryWallJump");
                inputHandler.StartGettingDashInput("TryWallJump");
                inputHandler.StartGettingAttackInput("TryWallJump");
                inputHandler.StartGettingJumpInput("TryWallJump");
            }
        }

        if (!groundDetector.IsGrounded && animator.GetBool("bJumpLanding"))
        {
            AnimationUtil.SetBool(animator, ParamHash.BJumpLanding, false);
            AnimationUtil.SetBool(animator, ParamHash.BIsWallJump, false);
            AnimationUtil.SetBool(animator, ParamHash.BIsGrounded, true);
            AnimationUtil.SetBool(animator, ParamHash.BJumpUp, false);
            AnimationUtil.SetBool(animator, ParamHash.BJumpDown, false);
            AnimationUtil.SetBool(animator, ParamHash.BIsRun, false);
            IsJumping = false;
        }
    }

    private void SafetyJumpCountReset()
    {
        if (groundDetector.IsGrounded && IsJumping)
        {
            if (lastGroundCheckTime < 0f) lastGroundCheckTime = Time.time;
            if (Time.time - lastGroundCheckTime >= 0.2f)
            {
                int prev = currentJumpCount;
                ResetJumpCount();
                SetJumpState(JumpState.Landing);
                AnimationUtil.SetBool(animator, ParamHash.BIsGrounded, true);
                IsJumping = false;
                OnLand?.Invoke(prev);
            }
        }
        else lastGroundCheckTime = -1f;
    }

    private enum JumpState { Ready, Up, Down, Landing }
    private void SetJumpState(JumpState s)
    {
        AnimationUtil.SetBool(animator, ParamHash.BJumpUp, s == JumpState.Up);
        AnimationUtil.SetBool(animator, ParamHash.BJumpDown, s == JumpState.Down);
        AnimationUtil.SetBool(animator, ParamHash.BJumpLanding, s == JumpState.Landing);
    }

    private void OnEnable()  { if (groundDetector != null) groundDetector.OnGroundStateChanged += HandleGroundStateChanged; }
    private void OnDisable() { if (groundDetector != null) groundDetector.OnGroundStateChanged  -= HandleGroundStateChanged; }

    private void HandleGroundStateChanged(bool isGrounded)
    {
        if (isGrounded)
        {
            int prev = currentJumpCount;
            ResetJumpCount();

            // 모든 임시 보정 상태 정리
            useJumpGravityAfterWallJump = false;

            SetJumpState(JumpState.Landing);
            AnimationUtil.SetBool(animator, ParamHash.BIsGrounded, true);
            IsJumping = false;
            FMODManager.Instance.PlayOneShot("event:/Master/SFX/PC/SFX_PC_Jump", FMODPlus.AudioType.SFX, "Jump_Type", 2, transform.position);
            OnLand?.Invoke(prev);

            timedWallJumpActive = false; // 접지 시 종료
        }
        else
        {
            AnimationUtil.SetBool(animator, ParamHash.BIsGrounded, false);
            if (!IsJumping) currentJumpCount++; // 낙하 중 2단 점프 남용 방지
        }
    }

    public bool TryJump()
    {
        var cooldownPassed = IsCoolDownPassed();
        bool canFirst = groundDetector.IsGrounded && currentJumpCount < maxJumpCount && cooldownPassed;
        bool canDouble = !groundDetector.IsGrounded && currentJumpCount < maxJumpCount && cooldownPassed;

        if (!(canFirst || canDouble)) return false;

        airMovementController.isWallJumping = false;
        timedWallJumpActive = false;

        lastJumpTime = Time.time;
        FMODManager.Instance.PlayOneShot("event:/Master/SFX/PC/SFX_PC_Jump", FMODPlus.AudioType.SFX, "Jump_Type", currentJumpCount, transform.position);
        currentJumpCount++;
        OnJump?.Invoke(currentJumpCount);

        AnimationUtil.SetTrigger(animator, canDouble ? ParamHash.TSJump : ParamHash.TFJump);

        PerformJump();
        IsJumping = true;

        return true;
    }

    public bool TryUnderJump()
    {
        Vector3 rayPos = transform.position + Vector3.up * 0.1f;
        if (Physics.Raycast(rayPos, Vector3.down, out var hit, 0.3f, groundDetector.PlatformLayer))
        {
            var platform = hit.collider.GetComponent<OneWayPlatform>();
            if (platform != null)
            {
                platform.IgnorePlatformCollision(myCollider);
                rb.AddForce(Vector3.down * 1.5f, ForceMode.Impulse);
                return true;
            }
        }
        return false;
    }

    public bool TryWallJump()
    {
        if (!groundDetector.IsGrounded && wallDetector != null && wallDetector.IsWallLanding)
        {
            // 새 벽점프 시작: 임시 보정 상태 초기화
            useJumpGravityAfterWallJump = false;

            AnimationUtil.SetBool(animator, ParamHash.BIsWallSlideOn, false);
            AnimationUtil.SetBool(animator, ParamHash.BIsWallCling, false);
            AnimationUtil.SetBool(animator, ParamHash.BIsWallJump, true);
            inputHandler.StopGettingMovementInput("TryWallJump");
            inputHandler.StopGettingDashInput("TryWallJump");
            inputHandler.StopGettingAttackInput("TryWallJump");
            inputHandler.StopGettingJumpInput("TryWallJump");
            DelayUtils.DelaySeconds(0.1f,WallJump).Forget();
            return true;
        }
        return false;
    }

    //[AnimationBoolEvent("PlayerController_IsWallJump")]
    private void WallJump()
    {
        // 수평 방향(벽 반대 방향)
        Vector3 hDir = movementPhysics.IsRight ? Vector3.left : Vector3.right;

        // 수직 임펄스 → 포물선의 높이
        Vector3 jumpImpulse = new Vector3(hDir.x * wallJumpForce.x, wallJumpForce.y, 0f);
        rb.linearVelocity = Vector3.zero;
        rb.AddForce(jumpImpulse, ForceMode.Impulse);

        // 시간 기반 수평 제어 시작
        timedWallJumpActive = true;
        timedWallJumpTimer = 0f;
        timedWallJumpDir = hDir.normalized;

        // 에어컨트롤 잠금(시간)
        wallDetector.SetTemporaryInput(hDir);
        airMovementController.StartWallJump(hDir, wallJumpControlLockTime);

        IsJumping = true;
        wallDetector.RegisterWallJump();

        AnimationUtil.SetBool(animator, ParamHash.BIsWallSlideOn, false);
        AnimationUtil.SetBool(animator, ParamHash.BIsWallCling, false);
        AnimationUtil.SetBool(animator, ParamHash.BIsWallJump, true);

        OnJump?.Invoke(currentJumpCount);
    }

    public bool IsCoolDownPassed() => Time.time - lastJumpTime >= jumpCooldown;

    private void PerformJump()
    {
        Vector3 v = rb.linearVelocity;
        v.y = 0f;
        rb.linearVelocity = v;

        // ✅ 2번째(더블) 점프면 secondjumpForce 사용
        float force = (currentJumpCount >= 2) ? secondjumpForce : jumpForce;
        rb.AddForce(Vector3.up * force, ForceMode.Impulse);
    }


    public void ResetJumpCount() { if (currentJumpCount > 0) currentJumpCount = 0; }

    public int CurrentJumpCount => currentJumpCount;
    public bool CanJump => groundDetector.IsGrounded || currentJumpCount < maxJumpCount;
    public float LastJumpTime => lastJumpTime;
}
