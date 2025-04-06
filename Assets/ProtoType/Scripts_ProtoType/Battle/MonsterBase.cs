using UnityEngine;
using System;

// 몬스터의 기본 상태를 관리하는 추상 클래스
public abstract class MonsterBase : MonoBehaviour
{
    // 몬스터 관련 컴포넌트
    protected MonsterFSM monsterFSM;
    protected CatchableMonster catchableMonster;
    protected MeshRenderer meshRenderer;
    protected Animator animator;
    protected Rigidbody rb;
    
    // 몬스터 기본 속성
    [SerializeField] protected float moveSpeed = 3f;
    [SerializeField] protected float rotationSpeed = 5f;
    [SerializeField] protected int damage = 10;
    [SerializeField] protected int maxHealth = 100;
    [SerializeField] protected int currentHealth;
    [SerializeField] protected float stunTime = 3f;
    [SerializeField] protected bool isCatching = false;
    [SerializeField] private HPBar hpBar;
    
    protected Vector3 originalPosition;
    protected bool isStunned = false;
    protected bool isOnceStunned = false;
    //protected bool isCatching = false;
    protected bool isChasing = false;
    protected bool isDieing = false;
    protected Vector3 targetPosition;

    // 체력 관련 이벤트
    public event Action OnDeath;
    
    protected virtual void Awake()
    {
        // 컴포넌트 초기화
        monsterFSM = GetComponent<MonsterFSM>();
        catchableMonster = GetComponent<CatchableMonster>();
        animator = GetComponent<Animator>();
        meshRenderer = GetComponent<MeshRenderer>();
        rb = GetComponent<Rigidbody>();
        hpBar ??= GetComponentInChildren<HPBar>();
        // 초기 위치 저장
        originalPosition = transform.position;
        
        // 체력 초기화
        currentHealth = maxHealth;
        hpBar.SetHP(GetHealthPercentage());
    }
    
    public float MoveSpeed
    {
        get { return moveSpeed; }
        set { moveSpeed = value; }
    }
    public bool IsChasing
    {
        get { return isChasing; }
        set { isChasing = value; }
    }
    public bool IsCatching
    {
        get { return isCatching; }
        set { isCatching = value; }
    }    public int CurrentHealth
    {
        get { return currentHealth; }
        set { currentHealth = value; }
    }
    
    
    // 체력 관련 메서드
    public bool IsAlive()
    {
        return currentHealth > 0;
    }
    
    
    public void TakeDamage(int damage)
    {
        if (!IsAlive())
        {
            hpBar.SetHP(0);
            return;
        }
        
        currentHealth -= damage;
        hpBar.SetHP(GetHealthPercentage());

        // 체력이 0 이하면 사망
        if (currentHealth <= 0)
        {
            currentHealth = 0;
            OnDeath?.Invoke();
            Die();
            hpBar.SetHP(0);
        }
    }
    public void SetTargetPosition(Vector3 position)
    {
        targetPosition = position;
    }
    public float GetHealthPercentage()
    {
        return currentHealth / maxHealth;
    }
    
    // 피격 시 호출되는 함수
    public abstract void Hit(int damage);
    
    // 사망 시 호출되는 함수
    public abstract void Die();
    public abstract void Move();
    
    // 공격 패턴을 실행하는 함수
    public abstract void Attack(int attackType);
    
    // 기절 상태로 만드는 함수
    public abstract void Stun(float duration);
    
    // 지정된 방향으로 회전하는 함수
    public abstract void RotateTo(Vector3 targetDirection);
    public abstract void SetAniTrigger(string trigger);
    
    // 원래 위치로 돌아가는 함수
    public abstract void ReturnToOriginalPosition();
}