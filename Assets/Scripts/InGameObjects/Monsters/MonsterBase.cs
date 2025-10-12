using System;
using System.Collections;
using System.Runtime.CompilerServices;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using Unity.Behavior;
using UnityEngine;
using Action = System.Action;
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
    // 몬스터 기본 속성
    [SerializeField] protected float moveSpeed = 3;
    [SerializeField] protected int rotationSpeed = 5;
    [SerializeField] protected int damage = 10;
    [SerializeField] protected float stunTime = 3;
    [SerializeField] protected bool isCatching;
    [SerializeField] protected bool isLookLeft;
    [SerializeField] protected HPBar hpBar;
    [SerializeField] protected StunBar stunBar;
    [SerializeField] protected GroundDetector groundDetector;
    [SerializeField] protected float detectionRange = 5f;
    [SerializeField] protected float attackRange = 1f;
    [SerializeField] protected float cameraRange = 6f;
    [SerializeField] protected float KnockbackForce = 1.3f;


    private Renderer[] allRenderers;
    protected Animator animator;
    protected Player player;
    protected Smash smash;

    protected MonsterAttackArea attackArea;
    protected CatchableMonster catchableMonster;
    protected Collider collider;
    protected int currentStunPoint;
    protected bool IsInited { get; set; }
    
    protected SurprisingState currentSurprisingState;

    //protected bool isCatching = false;
    protected bool isChasing;
    protected bool isDieing;
    protected bool isHitting;
    protected bool isReturning;
    protected bool isStunned;
    protected bool isWaiting;
    protected MeshRenderer meshRenderer;

    // 몬스터 관련 컴포넌트
    protected MonsterFSM monsterFSM;
    protected BehaviorGraphAgent agent;
    protected Vector3 originalPosition;
    protected Rigidbody rb;
    protected Vector3 targetPosition;
    protected bool canMove;
    private CancellationTokenSource waitCts;

    protected internal LastAttackType LastAttackType { get; set; } = LastAttackType.None;

    public SurprisingState SurprisingState
    {
        get => currentSurprisingState;
        set => currentSurprisingState = value;
    }

    public bool CanMove { 
        get => canMove;
        set => canMove = value;
    }

    public bool IsStun => isStunned;

    public float MoveSpeed
    {
        get => moveSpeed;
        set => moveSpeed = value;
    }

    public bool IsChasing
    {
        get => isChasing;
        set => isChasing = value;
    }

    public bool IsReturning
    {
        get => isReturning;
        set => isReturning = value;
    }

    public bool IsDieing
    {
        get => isDieing;
        set => isDieing = value;
    }

    public bool IsCatching
    {
        get => isCatching;
        set => isCatching = value;
    }

    public int CurrentHealth { get; set; }

    public int MaxHealth { get; set; }
    public int MonsterType { get; set; }

    public int CurrentStunPoint
    {
        get => currentStunPoint;
        set => currentStunPoint = value;
    }

    public int MaxStun { get; set; }

    public float StunTime
    {
        get { return stunTime; }
        set
        {
            stunTime = value;
        }
    }

    public bool IsLookLeft
    {
        get => isLookLeft;
        set => isLookLeft = value;
    }

    public float AttackRange
    {
        get => attackRange;
        set => attackRange = value;
    }
    public float DetectionRange
    {
        get => detectionRange;
        set => detectionRange = value;
    }

    public bool IsWaiting
    {
        get => isWaiting;
        set => isWaiting = value;
    }

    public Vector3 OriginalPosition
    {
        get => originalPosition;
        set => originalPosition = value;
    }

    public float AttackSpeed { get; set; }
    public float CatchTime { get; set; }

    private void OnEnable()
    {
        if (groundDetector != null) groundDetector.OnGroundStateChanged += HandleGroundStateChanged;
    }

    private void OnDisable()
    {
        if (groundDetector != null) groundDetector.OnGroundStateChanged -= HandleGroundStateChanged;
    }

    // 체력 관련 이벤트
    public event Action OnDeath;

    public virtual UniTask Init()
    {
        ResetProperty();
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
        agent = GetComponent<BehaviorGraphAgent>();

        // 체력 초기화
        CurrentHealth = MaxHealth;
        currentStunPoint = MaxStun;
        agent.enabled = true;
        rb.useGravity = true;
        rb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
        collider.isTrigger = false;
        hpBar.SetHP(GetHealthPercentage());
        stunBar.SetStunPoint(GetStunPointPercentage());
        AnimationUtil.SetBool(animator, ParamHash.BIsGrounded, true);
        smash = GetComponent<Smash>();
        GetPlayerAsync().Forget();
        CanMove = true;
        IsInited = true;
        SetMaterialPropertyForAll("_FresnelValue", 0f);

        //자식 오브젝트 활성화
        GameObject Capsuleobject = transform.Find("Capsule").gameObject;
        if (Capsuleobject != null)
        {
            var capsulecollidercomponent = Capsuleobject.GetComponent<CapsuleCollider>(); ;
            if (capsulecollidercomponent != null) { 
                capsulecollidercomponent.enabled = true;
            }
        }


        return UniTask.CompletedTask;
    }

    private async UniTask GetPlayerAsync()
    {
        player = await BattleController.Instance.GetPlayer();
    }

    private void ResetProperty()
    {
        currentSurprisingState = SurprisingState.NonSurprised;
        targetPosition = Vector3.zero;
        isStunned = false;
        CurrentHealth = 0;
        currentStunPoint = 0;
        isCatching = false;
        isChasing = false;
        isReturning = false;
        isDieing = false;
        isWaiting = false;
        isHitting = false;
    }

    public void AniLeftRightChange()
    {
        AnimationUtil.SetFloat(animator, ParamHash.BLeftTrue, isLookLeft ? 1f : 0f);
    }

    // 체력 관련 메서드
    public bool IsAlive()
    {
        return CurrentHealth > 0;
    }

    /// <summary>
    ///     지정된 시간(초) 동안 대기하는 비동기 메서드입니다.
    ///     이미 대기 중인 경우 기존 대기를 취소하고 새로운 대기를 시작합니다.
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
                false,
                PlayerLoopTiming.Update,
                linkedCts.Token);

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

        CurrentHealth -= damage;
        hpBar.SetHP(GetHealthPercentage());
        if (!isStunned)
        {
            currentStunPoint -= stunDamage;
            stunBar.SetStunPoint(GetStunPointPercentage());
        }

        // 체력이 0 이하면 사망
        if (CurrentHealth <= 0)
        {
            CurrentHealth = 0;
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
        if (MaxHealth == 0) return 0;
        return Mathf.Max(0, CurrentHealth / (float)MaxHealth * 100);
    }

    public float GetStunPointPercentage()
    {
        if (MaxStun == 0) return 0;
        return Mathf.Max(0, currentStunPoint / (float)MaxStun * 100);
    }


    public void SetCameraMngAddTarget(bool isAdd)
    {
        if (isAdd)
            CameraManager.Instance.AddTarget(transform, 0, 1);
        else
            CameraManager.Instance.RemoveTarget(transform, 1f);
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
        if (collider != null) collider.enabled = true;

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
        if (monsterFSM != null) SetStateIdle();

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
        foreach (var material in renderer.materials)
            material.SetFloat(propertyName, value);
    }

    protected void PlayMaterialTween(string propertyName, float startValue, float endValue, float duration = 1)
    {
        string tweenId = "HitEffect" + GetInstanceID();
        DOTween.Kill(this, tweenId);

        // 첫 번째: startValue에서 endValue로
        DOTween.To(() => startValue, 
                value => SetMaterialPropertyForAll(propertyName, value), 
                endValue, 
                duration)
            .SetEase(Ease.OutQuad)
            .SetId(tweenId)
            .OnComplete(() =>
            {
                // 두 번째: endValue에서 startValue로
                DOTween.To(() => endValue, 
                        value => SetMaterialPropertyForAll(propertyName, value), 
                        startValue, 
                        duration)
                    .SetEase(Ease.InQuad)
                    .SetId(tweenId);
            });
    }


    // 피격 시 호출되는 함수
    public virtual void Hit(int damage, int stunDamage, Vector3 attackFrom)
    {
        if (Mathf.Approximately(attackFrom.magnitude, Vector3.negativeInfinity.magnitude))
            attackFrom = player.transform.position;
        AnimationUtil.SetTrigger(animator, ParamHash.THit);
        TakeDamage(damage, stunDamage);
        WidgetManager.Instance.TryGetWidget("BattleUI", out var battleUI);
        ((BattleUI)battleUI).AddMp(10);
        if(LastAttackType == LastAttackType.PlayerNormalAttack)
            catchableMonster.KnockBackHandler.ApplyKnockback(collider.bounds.center, transform.position - attackFrom, KnockbackForce);

        // 히트 이펙트 재생
        //if (hitEffect != null)
        //    hitEffect.Play();
        PlayMaterialTween("_FresnelValue",  0.0f, 1.0f, 0.2f);

        FMODManager.Instance.PlayOneShot("event:/Master/SFX/Monster/SFX_Mon_Hit", FMODPlus.AudioType.SFX, transform.position);
        
        
        
        StartCoroutine(ResetHitEffect(0.4f));
    }

    protected virtual IEnumerator ResetHitEffect(float hitEffectDuration)
    {
        yield return new WaitForSeconds(hitEffectDuration);

        SetMaterialPropertyForAll("_FresnalValue", 0);
    }
    // 사망 시 호출되는 함수
    public abstract void Die();

    // 사망 애니메이션이 끝날 때 objectpool로 리턴하는 함수 (애니메이션 event를 사용함)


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