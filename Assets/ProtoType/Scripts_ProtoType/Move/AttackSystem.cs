using UnityEngine;
using System.Collections;
using System;

// 대시 시스템 전용 클래스
public class AttackSystem : MonoBehaviour
{
    [Header("Attack Settings")]
    [SerializeField] private float attackDamage = 10f;        // 공격 데미지
    [SerializeField] private float attackSpeed = 1.2f;        // 공격 속도 (초당 공격 가능 횟수)
    [SerializeField] private float attackDuration = 0.2f;     // 공격 지속 시간
    [SerializeField] private float attackCooldown = 0.5f;     // 공격 쿨다운 시간
    [SerializeField] private GameObject attackAreaObj;           // 공격 범위

// 공격 상태 변수
    private bool isAttacking = false;
    private bool canAttack = true;
    private Vector3 attackDirection;
    private float lastAttackTime;

// 참조
    private Rigidbody rb;
    private MovementInputHandler inputHandler;
    private Animator animator;
    private GroundDetector groundDetector;
    private PlayerAttackArea playerAttackArea;

// 이벤트
    public event Action OnAttackStart;
    public event Action OnAttackEnd;

// 프로퍼티
    public bool IsAttacking => isAttacking;
    public bool CanAttack => canAttack;
    public Vector3 AttackDirection => attackDirection;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        animator = GetComponent<Animator>();
        inputHandler = GetComponent<MovementInputHandler>();
        groundDetector = GetComponent<GroundDetector>();
        playerAttackArea = attackAreaObj.GetComponent<PlayerAttackArea>();
        
        if (rb == null) Debug.LogWarning("Rigidbody 컴포넌트가 없습니다.");
        if (animator == null) Debug.LogWarning("Animator 컴포넌트가 없습니다.");
        if (inputHandler == null) Debug.LogWarning("MovementInputHandler 컴포넌트가 없습니다.");
        if (groundDetector == null) Debug.LogWarning("GroundDetector 컴포넌트가 없습니다.");
        if (playerAttackArea == null) Debug.LogWarning("playerAttackArea 컴포넌트가 없습니다.");
        // attackAreaObject에서 PlayerAttackArea 컴포넌트 가져오기
        
            playerAttackArea.MonsterHit += OnMonsterHit;
        
    }
    
    private void Update()
    {
        // 어택 입력 처리
        if (inputHandler.AttackRequested && canAttack && !isAttacking && groundDetector.IsGrounded)
        {
            StartAttack();
        }
    }
    
    private void OnDestroy()
    {
        // 이벤트 구독 해제 (메모리 누수 방지)
        if (playerAttackArea != null)
        {
            playerAttackArea.MonsterHit -= OnMonsterHit;
        }
    }

    public void ProcessAttackMovement()
    {
        if (isAttacking)
        {
            

        }
    }
    
    // 몬스터 피격 시 호출될 메서드
    private void OnMonsterHit(Collider monsterCollider)
    {
        // 몬스터 피격 처리 로직
        Debug.Log($"몬스터가 공격당했습니다: {monsterCollider.gameObject.name}");
        
        // 여기에 추가 공격 처리 로직 구현
        
    }
    // 어택 시작
    private void StartAttack()
    {
        if (inputHandler.MovementDirection.magnitude < 0.1f)
        {
            // 이동 방향이 없으면 현재 바라보는 방향으로 어택
            attackDirection = transform.forward;
        }
        else
        {
            // 이동 방향으로 어택
            attackDirection = inputHandler.MovementDirection.normalized;
        }
        
        // 어택 상태 활성화
        isAttacking = true;
        canAttack = false;
        rb.linearVelocity = Vector3.zero;
        // 어택 상태 설정 (애니메이션 등에 사용)
        animator.SetBool("bIsAttack", true);
        
        // 이벤트 발생
        OnAttackStart?.Invoke();
        
    }

    public void AniEventAttackStart()
    {
        attackAreaObj.SetActive(true);
    }
    public void AniEventAttackArea()
    {
        attackAreaObj.SetActive(false);
    }
    public void AniEventAttackEnd()
    {
        CancelAttack();
    }
    
    // 어택 강제 취소
    public void CancelAttack()
    {
        if (isAttacking)
        {
            isAttacking = false;
            animator.SetBool("bIsAttack", false);
            canAttack = true;
            OnAttackEnd?.Invoke();
            
            // 코루틴 중단은 필요시 처리
            StopAllCoroutines();
            
            // 쿨다운 시작
            //StartCoroutine(DashCooldownRoutine());
        }
    }
    
    // 어택 쿨다운만 처리하는 코루틴
    private IEnumerator DashCooldownRoutine()
    {
        yield return new WaitForSeconds(attackCooldown);
        canAttack = true;
    }
}