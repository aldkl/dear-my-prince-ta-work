using UnityEngine;
using System.Collections;
using System;

public class AttackSystem : MonoBehaviour
{
    [Header("Attack Settings")]
    [SerializeField] private float attackDamage = 10f;        // 공격 데미지
    [SerializeField] private int maxComboCount = 3;           // 최대 콤보 횟수
    [SerializeField] private GameObject attackAreaObj;        // 공격 범위

    // 공격 상태 변수
    private bool isAttacking = false;
    private bool canAttack = true;
    private Vector3 attackDirection;
    private float lastAttackTime;
    private int currentComboCount = 0;
    private bool isComboRequested = false;
    private bool isCanCombo = false;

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
        
        playerAttackArea.MonsterHit += OnMonsterHit;
    }
    
    private void Update()
    {
        // 공격 입력 처리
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
        }
        
        //AniEventAttackComboNext();
    }
    private void OnDestroy()
    {
        // 이벤트 구독 해제 (메모리 누수 방지)
        if (playerAttackArea != null)
        {
            playerAttackArea.MonsterHit -= OnMonsterHit;
        }
    }

    // 몬스터 피격 시 호출될 메서드
    private void OnMonsterHit(Collider monsterCollider)
    {
        
    }

    // 어택 시작
    private void StartAttack()
    {
        // 이동 방향 설정
        if (inputHandler.MovementDirection.magnitude < 0.1f)
        {
            attackDirection = transform.forward;
        }
        else
        {
            attackDirection = inputHandler.MovementDirection.normalized;
        }
        
        // 콤보 카운트 및 애니메이션 파라미터 설정
        currentComboCount = (currentComboCount % maxComboCount) + 1;
        animator.SetInteger("ComboCount", currentComboCount);
        
        // 어택 상태 활성화
        isAttacking = true;
        canAttack = false;
        rb.linearVelocity = Vector3.zero;
        
        // 어택 상태 설정 (애니메이션 등에 사용)
        animator.SetBool("bIsAttack", true);
        
        // 이벤트 발생
        OnAttackStart?.Invoke();
    }


    public void ProcessAttackMovement()
    {
        
    }
    
    
    public void AniEventAttackStart()
    {
        attackAreaObj.SetActive(true);
    }

    public void AniEventAttackArea()
    {
        attackAreaObj.SetActive(false);
    }
    public void AniEventAttackComboStart()
    {
        isCanCombo = true;
    }

    public void AniEventAttackComboEnd()
    {
        isCanCombo = false;
    }

    public void AniEventAttackComboNext()
    {
        // 콤보 요청이 있으면 즉시 다음 공격 시작
        if (isComboRequested && currentComboCount <= maxComboCount)
        {
            StartAttack();
            isComboRequested = false;
        }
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
            animator.SetInteger("ComboCount", 0);
            canAttack = true;
            currentComboCount = 0;
            isComboRequested = false;
            OnAttackEnd?.Invoke();
            
            StopAllCoroutines();
        }
    }
}