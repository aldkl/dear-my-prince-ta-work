using UnityEngine;
using System.Collections;
using System;
using FMODUnity;
using LogSystem;

// 대시 시스템 전용 클래스
public class DashSystem : MonoBehaviour
{
    [Header("Dash Settings")]
    [SerializeField] private float dashSpeed = 15f;          // 대시 최대 속도
    [SerializeField] private float dashCooldown = 1.0f;      // 대시 쿨다운 시간
    [SerializeField] private float jumpDashDownYSpeed = -0.5f;

    [Header("Dash Rules")]
    [SerializeField] private bool canAirDash = true;         // 공중 대시 허용(초기치)
    [SerializeField] private bool respectInputDirection = true; // 입력 방향으로 대시

    [Header("Animation Control (파라미터로 속도 제어)")]
    // Animator의 Dash 상태 Speed Multiplier를 'FDashSpeed' 같은 Float 파라미터에 연결해두세요.
    // 아래 값으로 그 파라미터를 세팅합니다.
    [SerializeField] private float dashAnimSpeed = 1.0f;     // 애니 재생 속도(배속)
    [SerializeField] private bool alsoAffectAnimatorSpeed = false; // 필요시 전체 animator.speed에도 반영
    [SerializeField] private float fallbackDashMaxDuration = 0f;   // (옵션) 애니 이벤트 누락시 강제 종료 타임아웃(0이면 미사용)

    // 상태 변수
    private bool isDashing = false;
    private bool canDash = true;
    private bool isDashAttackReady = false;
    private Vector3 dashDirection;
    private float currentDashSpeed;

    // 참조
    private Rigidbody rb;
    private MovementInputHandler inputHandler;
    private GroundDetector groundDetector;
    private Animator animator;
    private AttackSystem attackSystem;
    private MovementPhysics movementPhysics;

    // 이벤트
    public event Action OnDashStart;
    public event Action OnDashEnd;

    // 프로퍼티
    public bool IsDashing => isDashing || isDashAttackReady;
    public bool CanDash => canDash;
    public bool CanAirDash => canAirDash;
    public Vector3 DashDirection => dashDirection;
    public bool IsDashAttackReady => isDashAttackReady;

    private Coroutine safetyTimeoutRoutine;

    private void Awake()
    {
        rb               = GetComponent<Rigidbody>();
        animator         = GetComponentInChildren<Animator>();
        inputHandler     = GetComponent<MovementInputHandler>();
        groundDetector   = GetComponent<GroundDetector>();
        attackSystem     = GetComponent<AttackSystem>();
        movementPhysics  = GetComponent<MovementPhysics>();

        if (rb == null) Debug.LogWarning("Rigidbody 컴포넌트가 없습니다.");
        if (animator == null) Debug.LogWarning("animator 컴포넌트가 없습니다.");
        if (inputHandler == null) Debug.LogWarning("MovementInputHandler 컴포넌트가 없습니다.");
        if (groundDetector == null) Debug.LogWarning("GroundDetector 컴포넌트가 없습니다.");
        if (attackSystem == null) Debug.LogWarning("attackSystem 컴포넌트가 없습니다.");
        if (movementPhysics == null) Debug.LogWarning("movementPhysics 컴포넌트가 없습니다.");
    }

    private void Update()
    {
        // 대시 입력 처리 (스플라인 중엔 금지)
        if (inputHandler.DashRequested && canDash && !isDashing && CanAirDash && !movementPhysics.IsSpline)
        {
            StartDash();
        }
    }

    private void FixedUpdate()
    {
        if (isDashing)
        {
            rb.linearVelocity = dashDirection * currentDashSpeed;
        }
    }

    public void SetData(CharacterData data)
    {
        dashCooldown = data.Char_DashCooldown / 100f;
    }

    public Vector3 GetEffectiveDirection()
    {
        return dashDirection;
    }

    // --- 대시 시작 ---
    private void StartDash()
    {
        // 방향 결정
        if (respectInputDirection && inputHandler.MovementDirection.magnitude >= 0.1f)
            dashDirection = inputHandler.MovementDirection.normalized;
        else
            dashDirection = transform.forward;

        // 상태 세팅
        isDashing = true;
        canDash = false;
        currentDashSpeed = dashSpeed;

        // 입력 잠금 & 이동 리셋
        inputHandler.StopGettingMovementInput();
        inputHandler.StopGettingDashInput();
        inputHandler.StopGettingAttackInput();
        inputHandler.StopGettingJumpInput();
        movementPhysics.ResetMovement();

        // 공중 1회 제한 처리
        if (!groundDetector.IsGrounded)
            canAirDash = false;

        // 애니메이션 파라미터 세팅
        // 1) 대시 상태 On
        AnimationUtil.SetBool(animator, ParamHash.BIsDash, true);
        AnimationUtil.SetBool(animator, ParamHash.BJumpUp, false);
        AnimationUtil.SetBool(animator, ParamHash.BJumpDown, false);
        AnimationUtil.SetBool(animator, ParamHash.BJumpLanding, false);

        // 2) 대시 속도 파라미터(Animator의 Dash 상태 Speed Multiplier에 연결해 둘 것)
        if (alsoAffectAnimatorSpeed && animator) animator.speed = Mathf.Max(0.01f, dashAnimSpeed);

        // SFX
        FMODManager.Instance.PlayOneShot("event:/Master/SFX/PC/SFX_PC_Dash", FMODPlus.AudioType.SFX, transform.position);

        // 공격 중이면 캔슬
        if (attackSystem.IsAttacking)
            attackSystem.CancelAttack();

        // 이벤트
        OnDashStart?.Invoke();

        // (옵션) 애니 이벤트 누락 대비 안전 타임아웃
        if (fallbackDashMaxDuration > 0f)
        {
            if (safetyTimeoutRoutine != null) StopCoroutine(safetyTimeoutRoutine);
            safetyTimeoutRoutine = StartCoroutine(SafetyTimeoutRoutine(fallbackDashMaxDuration));
        }
    }

    // --- 애니메이션 이벤트에서 호출: 대시 끝 ---
    // 대시 애니메이션의 마지막 프레임에 Animation Event로 이 메서드를 연결하세요.
    
    public void OnDashAnimationEnd()
    {
        DashEnd();
    }

    private IEnumerator SafetyTimeoutRoutine(float maxDuration)
    {
        yield return new WaitForSeconds(maxDuration);
        if (isDashing) DashEnd();
    }

    // --- 대시 종료 ---
    private void DashEnd()
    {
        // 중복 호출 방지
        if (!isDashing && !isDashAttackReady)
            return;

        // 애니 파라미터 원복
        AnimationUtil.SetBool(animator, ParamHash.BIsDash, false);
        if (alsoAffectAnimatorSpeed && animator) animator.speed = 1f;

        // 상태 종료
        isDashing = false;
        isDashAttackReady = false;

        // 입력 해제
        inputHandler.StartGettingMovementInput();
        inputHandler.StartGettingDashInput();
        inputHandler.StartGettingAttackInput();
        inputHandler.StartGettingJumpInput();

        // 낙하 Y속도 보정
        //rb.linearVelocity = new Vector3(rb.linearVelocity.x, jumpDashDownYSpeed, rb.linearVelocity.z);

        // 이벤트
        OnDashEnd?.Invoke();

        // 쿨다운 시작 (쿨다운이 끝난 뒤 canDash = true)
        if (safetyTimeoutRoutine != null) { StopCoroutine(safetyTimeoutRoutine); safetyTimeoutRoutine = null; }
        StartCoroutine(DashCooldownRoutine());
    }

    // --- 대시 강제 취소 → 대시 공격 준비 상태 전환(기존 동작 유지) ---
    public void CancelDash()
    {
        if (isDashing)
        {
            isDashing = false;
            isDashAttackReady = true;

            // 애니 파라미터는 대시 공격 애니메이션 쪽에서 처리한다고 가정
            // AnimationUtil.SetBool(animator, ParamHash.BIsDash, false);

            // 안전 타임아웃 정리
            if (safetyTimeoutRoutine != null) { StopCoroutine(safetyTimeoutRoutine); safetyTimeoutRoutine = null; }

            // 준비 상태 유지 코루틴
            StartCoroutine(DashAttackReadyRoutine());
        }
    }

    private IEnumerator DashCooldownRoutine()
    {
        yield return new WaitForSeconds(dashCooldown);
        canDash = true;
    }

    private IEnumerator DashAttackReadyRoutine()
    {
        // 대시 공격 준비 유지 시간 (필요 시 조정)
        yield return new WaitForSeconds(0.2f);

        if (isDashAttackReady)
        {
            isDashAttackReady = false;

            // 애니 상태 업데이트
            AnimationUtil.SetBool(animator, ParamHash.BIsDash, false);
            if (alsoAffectAnimatorSpeed && animator) animator.speed = 1f;

            // 이벤트
            OnDashEnd?.Invoke();

            // 쿨다운
            StartCoroutine(DashCooldownRoutine());
        }
    }

    public void OnDashAttackExecuted()
    {
        isDashAttackReady = false;
        StartCoroutine(DashCooldownRoutine());
    }

    public void AirDashOn()
    {
        canAirDash = true;
    }
}
