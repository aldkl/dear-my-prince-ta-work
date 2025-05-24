using UnityEngine;
using System.Collections;
using System;

// 대시 시스템 전용 클래스
public class DashSystem : MonoBehaviour
{

    [Header("Dash Settings")]
    [SerializeField] private float dashSpeed = 15f;           // 대시 최대 속도
    [SerializeField] private float dashDuration = 0.3f;       // 대시 가속 지속 시간
    [SerializeField] private float dashDecayDuration = 0.7f;  // 대시 감속 지속 시간
    [SerializeField] private float dashCooldown = 1.0f;       // 대시 쿨다운 시간
    
    // 대시 상태 변수
    private bool isDashing = false;
    private bool isDecelerating = false;
    private bool canDash = true;
    private bool canAirDash = true;
    private Vector3 dashDirection;
    private float currentDashSpeed;
    private float dashDecayStartTime;
    
    // 대시 공격 관련 상태
    private bool isDashAttackReady = false;  // 대시 공격 가능 상태
    
    // 참조
    private Rigidbody rb;
    private MovementInputHandler inputHandler;
    private GroundDetector groundDetector;
    private Animator animator;
    private AttackSystem attackSystem;
    private JumpSystem jumpSystem;
    private MovementPhysics movementPhysics;
    

    // 이벤트
    public event Action OnDashStart;
    public event Action OnDashEnd;
    
    // 프로퍼티
    public bool IsDashing => isDashing || isDashAttackReady;  // 대시 중 또는 대시 공격 준비 상태
    public bool IsDecelerating => isDecelerating;
    public bool CanDash => canDash;
    public bool CanAirDash => canAirDash;
    public Vector3 DashDirection => dashDirection;
    public bool IsDashAttackReady => isDashAttackReady;
    
    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        animator = GetComponentInChildren<Animator>(); // 자식에서 첫 번째 Animator 컴포넌트 가져오기
        inputHandler = GetComponent<MovementInputHandler>();
        groundDetector = GetComponent<GroundDetector>();
        attackSystem = GetComponent<AttackSystem>();
        jumpSystem = GetComponent<JumpSystem>();
        movementPhysics = GetComponent<MovementPhysics>();
        
        if (rb == null) Debug.LogWarning("Rigidbody 컴포넌트가 없습니다.");
        if (animator == null) Debug.LogWarning("animator 컴포넌트가 없습니다.");
        if (inputHandler == null) Debug.LogWarning("MovementInputHandler 컴포넌트가 없습니다.");
        if (groundDetector == null) Debug.LogWarning("GroundDetector 컴포넌트가 없습니다.");
        if (attackSystem == null) Debug.LogWarning("attackSystem 컴포넌트가 없습니다.");
        if (jumpSystem == null) Debug.LogWarning("jumpSystem 컴포넌트가 없습니다.");
        if (movementPhysics == null) Debug.LogWarning("movementPhysics 컴포넌트가 없습니다.");
    }
    
    private void Update()
    {
        // 대시 입력 처리
        if (inputHandler.DashRequested && canDash && !isDashing && !isDecelerating && canAirDash && !movementPhysics.IsSpline && !attackSystem.IsAttacking)
        {
            StartDash();
        }
    }
    
    public void ProcessDashMovement(float normalMoveSpeed)
    {
        if (isDashing)
        {
            // 대시 중에는 대시 방향으로 빠르게 이동
            rb.linearVelocity = dashDirection * currentDashSpeed;
        }
        else if (isDecelerating)
        {
            // 감속 단계
            float timeSinceDecayStart = Time.time - dashDecayStartTime;
            float decelerationProgress = Mathf.Clamp01(timeSinceDecayStart / dashDecayDuration);
            
            // 선형 보간으로 대시 속도에서 일반 이동 속도로 부드럽게 감속
            float lerpedSpeed = Mathf.Lerp(currentDashSpeed, normalMoveSpeed, decelerationProgress);
            
            // 플레이어가 입력한 방향으로 이동 중이라면 부드럽게 전환
            Vector3 targetDirection = inputHandler.MovementDirection.magnitude > 0.1f 
                ? inputHandler.MovementDirection 
                : dashDirection;
            
            Vector3 newVelocity = targetDirection * lerpedSpeed;
            newVelocity.y = rb.linearVelocity.y; // Y축 속도 유지
            rb.linearVelocity = newVelocity;
            
            // 감속이 완료되면 일반 이동으로 전환
            if (decelerationProgress >= 1.0f)
            {
                EndDeceleration();
            }
        }
    }
    
    public Vector3 GetEffectiveDirection()
    {
        // 대시 중 또는 감속 중에 사용할 방향 결정
        if (isDashing)
        {
            return dashDirection;
        }
        else if (isDecelerating && inputHandler.MovementDirection.magnitude < 0.1f)
        {
            return dashDirection; // 감속 중 입력이 없으면 대시 방향 유지
        }
        
        return inputHandler.MovementDirection;
    }
    
    // 대시 시작
    private void StartDash()
    {
        if (inputHandler.MovementDirection.magnitude < 0.1f)
        {
            // 이동 방향이 없으면 현재 바라보는 방향으로 대시
            dashDirection = transform.forward;
        }
        else
        {
            // 이동 방향으로 대시
            dashDirection = inputHandler.MovementDirection.normalized;
        }
        
        // 대시 상태 활성화
        isDashing = true;
        canDash = false;
        currentDashSpeed = dashSpeed;
        if (!groundDetector.IsGrounded)
        {
            canAirDash = false;
        }
        
        // 대시 상태 설정 (애니메이션 등에 사용)
        AnimationUtil.SetBool(animator, ParamHash.BIsDash, true);
        AnimationUtil.SetBool(animator, ParamHash.BJumpUp, false);
        AnimationUtil.SetBool(animator, ParamHash.BJumpDown, false);
        AnimationUtil.SetBool(animator, ParamHash.BJumpLanding, false);
        
        // 이벤트 발생
        OnDashStart?.Invoke();
        if (attackSystem.IsAttacking)
        {
            attackSystem.CancelAttack();
        }
        // 대시 타이머 시작
        StartCoroutine(DashRoutine());
    }
    
    // 감속 종료
    private void EndDeceleration()
    {
        isDecelerating = false;
        
        AnimationUtil.SetBool(animator, ParamHash.BIsDash, false);
        // 이벤트 발생
        OnDashEnd?.Invoke();
    }
    
    // 대시 코루틴
    private IEnumerator DashRoutine()
    {
        // 대시 가속 단계
        yield return new WaitForSeconds(dashDuration);
        
        // 대시 종료, 감속 시작
        isDashing = false;
        isDecelerating = true;
        dashDecayStartTime = Time.time;
        
        // 감속이 끝나면 쿨다운 시작 - 감속은 ProcessDashMovement에서 처리됨
        yield return new WaitForSeconds(dashDecayDuration);
        
        // 쿨다운 대기
        yield return new WaitForSeconds(dashCooldown);
        
        // 다시 대시 가능
        canDash = true;
    }
    
    // 대시 강제 취소 (대시 공격 준비를 위해 수정)
    public void CancelDash()
    {
        if (isDashing || isDecelerating)
        {
            // 원래 대시 상태 비활성화
            isDashing = false;
            isDecelerating = false;
            
            // 대시 공격 준비 상태로 전환
            isDashAttackReady = true;
            Debug.Log("대시 취소 -> 대시 공격 준비 상태로 전환");
            
            // 애니메이션은 유지 (대시 공격 애니메이션에서 처리)
            // animator.SetBool("bIsDash", false);
            
            // 코루틴 중단
            StopCoroutine("DashRoutine");
            
            // 대시 공격 준비 상태 유지 코루틴 시작
            StartCoroutine(DashAttackReadyRoutine());
        }
    }
    // 대시 쿨다운만 처리하는 코루틴
    private IEnumerator DashCooldownRoutine()
    {
        yield return new WaitForSeconds(dashCooldown);
        canDash = true;
    }
    
    
    // 대시 공격 준비 상태 유지 코루틴 (짧은 시간 동안 대시 공격 가능 유지)
    private IEnumerator DashAttackReadyRoutine()
    {
        // 대시 공격 준비 상태 유지 (0.2초)
        yield return new WaitForSeconds(0.2f);
        
        // 대시 공격이 실행되지 않았다면 상태 초기화
        if (isDashAttackReady)
        {
            isDashAttackReady = false;
            Debug.Log("대시 공격 준비 상태 종료");
            
            // 애니메이션 상태 업데이트
            AnimationUtil.SetBool(animator, ParamHash.BIsDash, false);
            
            // 이벤트 발생
            OnDashEnd?.Invoke();
            
            // 쿨다운 시작
            StartCoroutine(DashCooldownRoutine());
        }
    }
    
    // 대시 공격 실행 후 호출되는 메서드
    public void OnDashAttackExecuted()
    {
        // 대시 공격 준비 상태 종료
        isDashAttackReady = false;
        Debug.Log("대시 공격 실행됨 - 대시 공격 준비 상태 종료");
        
        // 쿨다운 시작
        StartCoroutine(DashCooldownRoutine());
    }

    public void AirDashOn()
    {
        canAirDash = true;
    }
}