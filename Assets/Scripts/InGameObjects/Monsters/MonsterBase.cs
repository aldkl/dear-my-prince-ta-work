using UnityEngine;
using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Cysharp.Threading.Tasks.Triggers;
using DG.Tweening;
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
    protected bool isWaiting;
    protected bool isHitting;
    
    
    private Renderer[] allRenderers;
    private CancellationTokenSource waitCts;

    protected MonsterAttackArea attackArea;

    protected internal LastAttackType LastAttackType { get; set; } = LastAttackType.None;

    // 체력 관련 이벤트
    public event Action OnDeath;

    public virtual UniTask Init()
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
        
        allRenderers = GetComponentsInChildren<Renderer>();
        
        // 체력 초기화
        currentHealth = maxHealth;
        currentStunPoint = maxStunPoint;
        hpBar.SetHP(GetHealthPercentage());
		stunBar.SetStunPoint(GetStunPointPercentage());
        AnimationUtil.SetBool(animator, ParamHash.BIsGrounded, true);
        return UniTask.CompletedTask;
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
    
    public bool IsWaiting
    {
        get { return isWaiting; }
        set { isWaiting = value; }
    }
    
    public Vector3 OriginalPosition
    {
        get { return originalPosition; }
        set { originalPosition = value; }
    }

    public float AttackSpeed { get; set; }
    public float AttackDelayTime { get; set; }
    public float AttackRange { get; set; }
    public float CatchTime { get; set; }

    public void AniLeftRightChange()
    {
        AnimationUtil.SetFloat(animator, ParamHash.BLeftTrue, isLookLeft ? 1f : 0f);
    }
    
    // 체력 관련 메서드
    public bool IsAlive()
    {
        return currentHealth > 0;
    }

    /// <summary>
    /// 지정된 시간(초) 동안 대기하는 비동기 메서드입니다.
    /// 이미 대기 중인 경우 기존 대기를 취소하고 새로운 대기를 시작합니다.
    /// </summary>
    /// <param name="sec">대기할 시간(초)</param>
    /// <returns>대기가 정상적으로 완료되면 true, 취소되면 false를 반환합니다</returns>
    public async UniTask<bool> WaitForSeconds(float sec)
    {
        // 이미 대기 중이라면 기존 대기 취소
        if (isWaiting && waitCts != null)
        {
            waitCts.Cancel();
            waitCts.Dispose();
        }
        
        // 새로운 CancellationTokenSource 생성
        waitCts = new CancellationTokenSource();
        
        // 게임오브젝트 파괴 시 자동 취소를 위한 토큰 생성
        var destroyToken = this.GetCancellationTokenOnDestroy();
        
        // 두 토큰을 연결해 하나라도 취소되면 작업이 취소되도록 함
        var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(waitCts.Token, destroyToken);
        
        isWaiting = true;
        
        try
        {
            await UniTask.Delay(
                TimeSpan.FromSeconds(sec),
                ignoreTimeScale: false,
                delayTiming: PlayerLoopTiming.Update,
                cancellationToken: linkedCts.Token);
            
            return true; // 정상적으로 완료됨
        }
        catch (OperationCanceledException)
        {
            return false; // 작업이 취소됨
        }
        finally
        {
            linkedCts.Dispose();
            isWaiting = false;
        }
    }
    
    public void TakeDamage(int damage, int stunDamage)
    {
        if (!IsAlive())
        {
            hpBar.SetHP(0);
            return;
        }
        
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
        return Mathf.Max(0, currentHealth / (float)maxHealth * 100);
    }
    public float GetStunPointPercentage()
    {
        return Mathf.Max(0, currentStunPoint / (float)maxStunPoint * 100);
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
    public void ResetForPool()
    {
        // 체력 및 스텟 초기화
        CurrentHealth = MaxHealth;
        CurrentStunPoint = MaxStun;
    
        // 상태 플래그 초기화
        isDieing = false;
        isStunned = false;
        isCatching = false;
        isChasing = false;
        isReturning = false;
        isWaiting = false;
    
        // 공격 타입 초기화
        LastAttackType = LastAttackType.None;
    
        // 대기 취소
        if (waitCts != null)
        {
            waitCts.Cancel();
            waitCts.Dispose();
            waitCts = null;
        }
    
        // 물리 초기화
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = false;
        }
    
        // 컬라이더 활성화
        if (collider != null)
        {
            collider.enabled = true;
        }
    
        // 애니메이션 초기화
        if (animator != null)
        {
            animator.Rebind();
            animator.Update(0f);
            AnimationUtil.SetBool(animator, ParamHash.BIsCatch, false);
            AnimationUtil.SetBool(animator, ParamHash.BIsGrounded, false);
        }
    
        // UI 초기화
        if (hpBar != null)
        {
            hpBar.SetHP(GetHealthPercentage());
            hpBar.gameObject.SetActive(true);
        }
    
        if (stunBar != null)
        {
            stunBar.SetStunPoint(GetStunPointPercentage());
            stunBar.gameObject.SetActive(true);
        }
    
        // FSM 초기화
        if (monsterFSM != null)
        {
            SetStateIdle();
        }
    
        // 카메라 타겟에서 제거
        SetCameraMngAddTarget(false);
    
        // 코루틴 정리
        StopAllCoroutines();
    
        // 놀라는 상태 초기화
        currentSurprisingState = SurprisingState.NonSurprised;
    
        // 위치는 풀 매니저에서 처리하므로 여기서는 제외
    }
    
    private void SetMaterialPropertyForAll(string propertyName, float value)
    {
        foreach (var renderer in allRenderers)
        {
            foreach (var material in renderer.materials)
            {
                material.SetFloat(propertyName, value);
            }
        }
    }
    protected void PlayMaterialTween(string propertyName, float startValue, float endValue, float duration = 1)
    {
        // 기존 트윈이 있다면 정리
        DOTween.Kill(this, "HitEffect" + GetInstanceID());
    
        // 0에서 1로 증가했다가 다시 0으로 감소하는 애니메이션
        DOTween.To(() => 0f, value => SetMaterialPropertyForAll(propertyName, value), startValue, duration)
            .SetEase(Ease.OutQuad)
            .SetId("HitEffect" + GetInstanceID())
            .OnComplete(() => {
                DOTween.To(() => 1f, value => SetMaterialPropertyForAll(propertyName, value), endValue, duration)
                    .SetEase(Ease.InQuad)
                    .SetId("HitEffect" + GetInstanceID());
            });
    }

    
    
    
    
    // 피격 시 호출되는 함수
    public abstract void Hit(int damage, int stunDamage, Vector3 attackFrom);
    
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
    }

    public abstract float GetDistanceToPlayer(Vector3 Checkpos);
    public abstract void CheckCameraInclude();
    public abstract void AniEventAttackAreaStart();
    public abstract void AniEventAttackAreaEnd();
}