using UnityEngine;
using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Cysharp.Threading.Tasks.Triggers;
using LogSystem;
using Unity.Mathematics;
using Unity.VisualScripting;
using CancellationTokenSource = System.Threading.CancellationTokenSource;

public enum LastAttackType
{
    None,
    PlayerNormalAttack,
    Shaking,
    Dragging,
    Throwing
}

// 몬스터의 기본 상태를 관리하는 추상 클래스
public abstract class MonsterBase : MonoBehaviour
{

    // 몬스터 관련 컴포넌트
    protected MonsterFSM monsterFSM;
    protected CatchableMonster catchableMonster;
    protected MeshRenderer meshRenderer;
    protected Animator animator;
    protected Rigidbody rb;
    protected Collider collider;
    
    // 몬스터 기본 속성
    [SerializeField] protected float moveSpeed = 3f;
    [SerializeField] protected float rotationSpeed = 5f;
    [SerializeField] protected int damage = 10;
    [SerializeField] protected float stunTime = 3f;
    [SerializeField] protected bool isCatching = false;
	[SerializeField] protected bool isLookLeft = false;
	[SerializeField] protected HPBar hpBar;
	[SerializeField] protected StunBar stunBar;
	[SerializeField] protected GroundDetector groundDetector;
    [SerializeField] protected float detectionRange = 5f;
    [SerializeField] protected float attackRange = 1f;
    [SerializeField] protected float cameraRange = 6f;
    private int maxHealth;
    private int maxStunPoint;
    
    protected SurprisingState currentSurprisingState;
    protected Vector3 originalPosition;
    protected Vector3 targetPosition;
    protected bool isStunned = false;
    private int currentHealth;
    protected int currentStunPoint;
    //protected bool isCatching = false;
    protected bool isChasing = false;
    protected bool isReturning = false;
    protected bool isDieing = false;
    
    
    protected internal LastAttackType LastAttackType { get; set; } = LastAttackType.None;

    // 체력 관련 이벤트
    public event Action OnDeath;

    public virtual void Init()
    {
        // 컴포넌트 초기화
        monsterFSM = GetComponent<MonsterFSM>();
        catchableMonster = GetComponent<CatchableMonster>();
        animator = GetComponent<Animator>();
        meshRenderer = GetComponent<MeshRenderer>();
        rb = GetComponent<Rigidbody>();
        collider = GetComponent<Collider>();
        hpBar = GetComponentInChildren<HPBar>();
        stunBar = GetComponentInChildren<StunBar>();
        groundDetector = GetComponentInChildren<GroundDetector>();
        // 초기 위치 저장
        originalPosition = transform.position;
        
        // 체력 초기화
        currentHealth = maxHealth;
        currentStunPoint = maxStunPoint;
        hpBar.SetHP(GetHealthPercentage());
		stunBar.SetStunPoint(GetStunPointPercentage());
        AnimationUtil.SetBool(animator, ParamHash.BIsGrounded, true);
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
    
    public SurprisingState SurprisingState
    {
        get { return currentSurprisingState; }
        set { currentSurprisingState = value; }
    }
    public bool IsStun => isStunned;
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
    public bool IsReturning
    {
        get { return isReturning; }
        set { isReturning = value; }
    }
    public bool IsDieing
    {
        get { return isDieing; }
        set { isDieing = value; }
    }
    public bool IsCatching
    {
        get { return isCatching; }
        set { isCatching = value; }
    }    
    public int CurrentHealth
    {
        get { return currentHealth; }
        set { currentHealth = value; }
    }
    public int MaxHealth
    {
        get { return maxHealth; }
        set { maxHealth = value; }
    }
	public int CurrentStunPoint
	{
		get { return currentStunPoint; }
		set { currentStunPoint = value; }
	}
	public int MaxStun
	{
		get { return maxStunPoint; }
		set { maxStunPoint = value; }
	}
	public bool IsLookLeft
	{
		get { return isLookLeft; }
		set { isLookLeft = value; }
	}
    
    public float DetectionRange
    {
        get { return detectionRange; }
        set { detectionRange = value; }
    }

	public float AttackSpeed { get; set; }
    public float AttackRange { get; set; }

    
    
    

    public void AniLeftRightChange()
    {
        AnimationUtil.SetFloat(animator, ParamHash.BLeftTrue, isLookLeft ? 1f : 0f);
    }
    
    // 체력 관련 메서드
    public bool IsAlive()
    {
        return currentHealth > 0;
    }
    
    
    public void TakeDamage(int damage, int stunDamage)
    {
        if (!IsAlive())
        {
            hpBar.SetHP(0);
            return;
        }
        DevLog.Log(this.damage+" damage");
        currentHealth -= damage;
        hpBar.SetHP(GetHealthPercentage());
        if (!isStunned)
        {
            currentStunPoint -= stunDamage;
            stunBar.SetStunPoint(GetStunPointPercentage());
        }
        
        // 체력이 0 이하면 사망
        if (currentHealth <= 0)
        {
            currentHealth = 0;
            OnDeath?.Invoke();
            Die();
            hpBar.SetHP(0);
        }    
    }

	private void HandleGroundStateChanged(bool isGrounded)
	{
		if (isGrounded)
		{
			Debug.LogWarning("asd");
            AnimationUtil.SetBool(animator, ParamHash.BIsGrounded, true);
		}
		else
		{
            AnimationUtil.SetBool(animator, ParamHash.BIsGrounded, false);
		}
	}
	public void SetTargetPosition(Vector3 position)
    {
        targetPosition = position;
    }
    public float GetHealthPercentage()
    {
        return currentHealth / (float)maxHealth;
    }
    public float GetStunPointPercentage()
    {
        return currentStunPoint / (float)maxStunPoint;
    }


    public void SetCameraMngAddTarget(bool isAdd)
    {
        if (isAdd)
        {
            CameraManager.Instance.AddTarget(transform, 0, 1, 0.5f);
            
        }
        else
        {
            CameraManager.Instance.RemoveTarget(transform, 1f);
        }
    }
    
    public virtual void StartCatch()
    {
        AnimationUtil.SetBool(animator, ParamHash.BIsCatch, true);
        isCatching = true;
    }
    public virtual void EndCatch()
    {
        AnimationUtil.SetBool(animator, ParamHash.BIsCatch, false);
        isCatching = false;
    }
    
    // 피격 시 호출되는 함수
    public abstract void Hit(int damage, int stunDamage);
    
    // 사망 시 호출되는 함수
    public abstract void Die();
    public abstract void Move();
    
    // 공격 패턴을 실행하는 함수
    public abstract void Attack(int attackType);
    
    // 기절 상태로 만드는 함수
    public abstract void Stun(float duration);
    public abstract bool CheckPlayerInDetectionRange();
    public abstract bool CheckPlayerInAttackRange();
    public abstract bool CheckIsInSpawnPosition();

    public abstract void LookSide(Vector3 isLeft);
    // 지정된 방향으로 회전하는 함수
    public abstract void RotateTo(Vector3 targetDirection);
    public abstract void SetAniTrigger(string trigger);
    public abstract void SetStateIdle();
    public abstract void AniEventDieDissove();
    
    // 원래 위치로 돌아가는 함수
    public abstract bool ReturnToOriginalPosition();

    public virtual void Patrol()
    {
        DevLog.Log("Patrolling");
    }

    public abstract float GetDistanceToPlayer(Vector3 Checkpos);
    public abstract void CheckCameraInclude();
}