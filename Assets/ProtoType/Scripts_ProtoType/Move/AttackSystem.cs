using UnityEngine;
using System.Collections;
using System;
using Cysharp.Threading.Tasks;

public class AttackSystem : MonoBehaviour
{
    [Header("Attack Settings")] [SerializeField]
    private int attackDamage = 10; // 공격 데미지

    [SerializeField] private int maxComboCount = 3; // 최대 콤보 횟수

    [Header("Jump Attack Settings")] [SerializeField]
    private int jumpAttackDamage = 15; // 점프 공격 데미지

    [SerializeField] private float jumpAttackCooldown = 1.0f; // 점프 공격 쿨다운

    [Header("Dash Attack Settings")] [SerializeField]
    private int dashAttackDamage = 12; // 대시 공격 데미지

    [SerializeField] private float dashAttackCooldown = 1.2f; // 대시 공격 쿨다운
    [SerializeField] private float dashAttackForce = 10f; // 대시 공격 속도
    [SerializeField] private float dashAttackDuration = 0.5f; // 대시 공격 지속 시간

    // 공격 상태 변수
    private bool isAttacking = false;
    private bool canAttack = true;
    private Vector3 attackDirection;
    private float lastAttackTime;
    private int currentComboCount = 0;
    private bool isComboRequested = false;
    private bool isCanCombo = false;

    // 점프 공격 변수
    private bool isJumpAttacking = false;
    private bool canJumpAttack = true;
    private float lastJumpAttackTime = 0f;
    private int lastJumpAttackType = 0; // 마지막으로 사용한 점프 공격 유형 (애니메이션 선택용)

    // 대시 공격 변수
    private bool isDashAttacking = false;
    private bool canDashAttack = true;
    private float lastDashAttackTime = 0f;

    // 참조
    private Rigidbody rb;
    private MovementInputHandler inputHandler;
    private Animator animator;
    private GroundDetector groundDetector;
    private JumpSystem jumpSystem;
    private DashSystem dashSystem;
    private AttackSystemArea attackManager;

    // 이벤트
    public event Action OnAttackStart;
    public event Action OnAttackEnd;
    public event Action OnJumpAttackStart;
    public event Action OnJumpAttackEnd;
    public event Action OnDashAttackStart;
    public event Action OnDashAttackEnd;

    // 프로퍼티
    public bool IsAttacking => isAttacking || isJumpAttacking || isDashAttacking;
    public bool CanAttack => canAttack && !isJumpAttacking && !isDashAttacking;
    public bool CanJumpAttack => canJumpAttack && !isAttacking && !isDashAttacking;
    public bool CanDashAttack => canDashAttack && !isAttacking && !isJumpAttacking;
    public Vector3 AttackDirection => attackDirection;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        animator = GetComponentInChildren<Animator>(); // 자식에서 첫 번째 Animator 컴포넌트 가져오기
        inputHandler = GetComponent<MovementInputHandler>();
        groundDetector = GetComponent<GroundDetector>();
        jumpSystem = GetComponent<JumpSystem>();
        dashSystem = GetComponent<DashSystem>();

        // 애니메이터가 있는 자식 오브젝트에서 PlayerAttackManager 찾기
        if (animator != null)
        {
            attackManager = animator.gameObject.GetComponent<AttackSystemArea>();
            if (attackManager == null)
            {
                Debug.LogWarning("Animator 오브젝트에 PlayerAttackManager가 없습니다.");
            }
            else
            {
                // 몬스터 충돌 이벤트 연결
                attackManager.OnMonsterHit += OnMonsterHit;
            }
        }

        // 필수 컴포넌트 확인
        ValidateComponents();
    }

    private void ValidateComponents()
    {
        if (rb == null) Debug.LogWarning("Rigidbody 컴포넌트가 없습니다.");
        if (animator == null) Debug.LogWarning("Animator 컴포넌트가 없습니다.");
        if (inputHandler == null) Debug.LogWarning("MovementInputHandler 컴포넌트가 없습니다.");
        if (groundDetector == null) Debug.LogWarning("GroundDetector 컴포넌트가 없습니다.");
        if (jumpSystem == null) Debug.LogWarning("JumpSystem 컴포넌트가 없습니다.");
        if (dashSystem == null) Debug.LogWarning("DashSystem 컴포넌트가 없습니다.");
        if (attackManager == null) Debug.LogWarning("PlayerAttackManager를 찾을 수 없습니다.");
    }

    private void Update()
    {
        // 일반 공격 입력 처리
        if (inputHandler.AttackRequested)
        {
            // 현재 공격 중이고 콤보 가능 시간 내에 있다면
            if (isAttacking && isCanCombo && currentComboCount < maxComboCount)
            {
                isComboRequested = true;
                isCanCombo = false;
            }
            // 새로운 공격 시작 조건
            else if (canAttack && !isAttacking && groundDetector.IsGrounded)
            {
                StartAttack();
            }
            // 공중에서 공격 요청 시 점프 공격 수행
            else if (canJumpAttack && !groundDetector.IsGrounded && jumpSystem.CurrentJumpCount > 0 && !isJumpAttacking)
            {
                StartJumpAttack();
            }
            // 대시 중 공격 요청 시 대시 공격 수행
            else if (canDashAttack && dashSystem.IsDashing && !isDashAttacking)
            {
                StartDashAttack();
            }
        }

        // 쿨다운 확인
        CheckCooldowns();
    }

    private void OnDestroy()
    {
        // 이벤트 구독 해제 (메모리 누수 방지)
        if (attackManager != null)
        {
            attackManager.OnMonsterHit -= OnMonsterHit;
        }
    }

    private void CheckCooldowns()
    {
        float currentTime = Time.time;

        // 점프 공격 쿨다운 확인
        if (!canJumpAttack && currentTime - lastJumpAttackTime >= jumpAttackCooldown)
        {
            canJumpAttack = true;
        }

        // 대시 공격 쿨다운 확인
        if (!canDashAttack && currentTime - lastDashAttackTime >= dashAttackCooldown)
        {
            canDashAttack = true;
        }
    }

    private void OnMonsterHit(Collider monsterCollider)
    {
        if (monsterCollider == null) return;

        // 충돌한 몬스터의 컴포넌트 가져오기 (MonsterHealth 대신 MonsterBase 사용)
        MonsterBase targetMonster = monsterCollider.GetComponent<MonsterBase>();

        if (targetMonster == null)
        {
            return;
        }

        // 공격 유형에 따른 데미지 계산
        int damage = attackDamage;

        if (isJumpAttacking)
        {
            damage = jumpAttackDamage;
        }
        else if (isDashAttacking)
        {
            damage = dashAttackDamage;
        }

        // 대상에게 데미지 적용 (MonsterBase의 TakeDamage 사용)
        //targetMonster.TakeDamage(damage);
        targetMonster.Hit(damage);
        ParticleManager.Instance.ShakeWhenParticle(0.1f);
        ParticleManager.Instance.PlayParticleAsync("attack",
                Vector3.Lerp(transform.position + Vector3.up * 2, monsterCollider.transform.position + Vector3.back,
                    0.8f))
            .Forget();

        Debug.Log("몬스터에게 데미지 적용: " + damage);
    }

    // 일반 어택 시작
    private void StartAttack()
    {
        // 이동 방향 설정
        if (MouseLeftisTrue())
        {
            transform.LookAt(transform.position + Vector3.left);
        }
        else
        {
            transform.LookAt(transform.position + Vector3.right);
        }


        // 콤보 카운트 및 애니메이션 파라미터 설정
        currentComboCount = (currentComboCount % maxComboCount) + 1;
        animator.SetInteger("ComboCount", currentComboCount);

        // 콤보 카운트에 따른 공격 로그
        Debug.Log($"기본 공격 시작 - 콤보 {currentComboCount}단계");

        // 어택 상태 활성화
        isAttacking = true;
        canAttack = false;
        rb.linearVelocity = Vector3.zero;

        // 어택 상태 설정 (애니메이션 등에 사용)
        animator.SetBool("bIsAttack", true);

        // 이벤트 발생
        OnAttackStart?.Invoke();
    }

    // 점프 공격 시작
    private void StartJumpAttack()
    {
        Debug.Log("점프 공격 시작");

        // 공격 방향 설정
        if (inputHandler.MovementDirection.magnitude < 0.1f)
        {
            attackDirection = transform.forward;
        }
        else
        {
            attackDirection = inputHandler.MovementDirection.normalized;
        }

        // 점프 공격 상태 활성화
        isJumpAttacking = true;
        canJumpAttack = false;
        lastJumpAttackTime = Time.time;

        // 랜덤 점프 공격 애니메이션 선택 (1 또는 2)
        lastJumpAttackType = (lastJumpAttackType == 1) ? 2 : 1; // 번갈아가며 사용하는 방식

        // 애니메이션 파라미터 설정
        animator.SetBool("bIsJumpAttack", true);
        animator.SetInteger("JumpAttackType", lastJumpAttackType);

        // 수직/수평 속도를 0으로 설정
        rb.linearVelocity = Vector3.zero;

        Debug.Log("현재 점프 공격 유형: " + lastJumpAttackType);

        // 이벤트 발생
        OnJumpAttackStart?.Invoke();
    }

    // 대시 공격 시작
    private void StartDashAttack()
    {
        Debug.Log("대시 공격 시작");

        // 대시 중단 요청 (대시 공격 가능 상태로 전환)
        dashSystem.CancelDash();

        // 대시 공격 실행 알림
        dashSystem.OnDashAttackExecuted();

        // 공격 방향 설정 (대시 방향으로)
        attackDirection = dashSystem.DashDirection;

        // 대시 공격 상태 활성화
        isDashAttacking = true;
        canDashAttack = false;
        lastDashAttackTime = Time.time;

        // 애니메이션 파라미터 설정
        animator.SetBool("bIsDashAttack", true);

        Debug.Log("대시 공격 방향: " + attackDirection);

        // 대시 공격 코루틴 시작
        StartCoroutine(DashAttackRoutine());

        // 이벤트 발생
        OnDashAttackStart?.Invoke();
    }

    private bool MouseLeftisTrue()
    {
        Vector3 mousePosition = Input.mousePosition;
        float screenCenterX = Camera.main.WorldToScreenPoint(transform.position).x; //Screen.width / 2f;
        //Camera.main.WorldToScreenPoint(transform.position).x / 2f;
        // 마우스 위치가 화면 중앙보다 왼쪽인지 오른쪽인지 확인
        if (mousePosition.x < screenCenterX)
        {
            return true;
        }

        return false;
    }

    // 대시 공격 코루틴
    private IEnumerator DashAttackRoutine()
    {
        // 대시 공격 속도 적용
        rb.linearVelocity = attackDirection * dashAttackForce;
        Debug.Log("대시 공격 속도 적용: " + (attackDirection * dashAttackForce));

        // 대시 공격 지속
        yield return new WaitForSeconds(dashAttackDuration);

        // 속도 감소
        rb.linearVelocity = rb.linearVelocity * 0.5f;
    }

    // 점프 공격 종료
    private void EndJumpAttack()
    {
        if (isJumpAttacking)
        {
            isJumpAttacking = false;
            animator.SetBool("bIsJumpAttack", false);

            Debug.Log("점프 공격 종료");

            // 이벤트 발생
            OnJumpAttackEnd?.Invoke();
        }
    }

    // 대시 공격 종료
    private void EndDashAttack()
    {
        if (isDashAttacking)
        {
            isDashAttacking = false;
            animator.SetBool("bIsDashAttack", false);

            Debug.Log("대시 공격 종료");

            // 이벤트 발생
            OnDashAttackEnd?.Invoke();
        }
    }

    public void ProcessAttackMovement()
    {
        AttackEnd();
        // 공격 중 이동 처리 (필요 시 구현)
    }

    // 애니메이션 이벤트 처리 함수들 - PlayerAttackManager에서 호출
    public void AniEventJumpAttackEnd()
    {
        EndJumpAttack();
    }

    public void AniEventDashAttackEnd()
    {
        EndDashAttack();
    }

    public void AniEventAttackComboStart()
    {
        isCanCombo = true;
        Debug.Log("콤보 입력 가능 시작");
    }

    public void AniEventAttackComboEnd()
    {
        isCanCombo = false;
        Debug.Log("콤보 입력 가능 종료");
    }

    public void AniEventAttackComboNext()
    {
        // 콤보 요청이 있으면 즉시 다음 공격 시작
        if (isComboRequested && currentComboCount <= maxComboCount)
        {
            StartAttack();
            isComboRequested = false;
            Debug.Log("다음 콤보 공격으로 전환");
        }
    }

    public void AttackEnd()
    {
        AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);

        // 공격 애니메이션 상태의 이름으로 체크
        if (stateInfo.normalizedTime >= 0.95f)
        {
            CancelAttack();
        }
    }

    // 어택 강제 취소
    public void CancelAttack()
    {
        // 일반 공격 취소
        if (isAttacking)
        {
            isAttacking = false;
            animator.SetBool("bIsAttack", false);
            animator.SetInteger("ComboCount", 0);
            canAttack = true;
            currentComboCount = 0;
            isComboRequested = false;
            OnAttackEnd?.Invoke();
            Debug.Log("일반 공격 취소");
        }

        // 점프 공격 취소
        if (isJumpAttacking)
        {
            EndJumpAttack();
            Debug.Log("점프 공격 취소");
        }

        // 대시 공격 취소
        if (isDashAttacking)
        {
            EndDashAttack();
            Debug.Log("대시 공격 취소");
        }

        // 공격 영역 비활성화
        if (attackManager != null)
        {
            attackManager.DisableAllAttackAreas();
        }

        // 모든 코루틴 중지
        StopAllCoroutines();
    }
}