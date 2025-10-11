using System;
using UnityEngine;
using System.Collections;
using System.Threading;
using AnimationEventSystem;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using LogSystem;

// MonsterBase를 상속받은 Ira 클래스
public class SaccoMonster : MonsterBase
{
    [SerializeField] private ParticleSystem hitEffect;
    [SerializeField] private ParticleSystem deathEffect;
    [SerializeField] private ParticleSystem StunEffect;
    [SerializeField] private GameObject projective;
    [SerializeField] private Transform projectiveStartPosition;

    private bool isAttacking = false;


    private Renderer[] allRenderers;
    [AnimationBoolEvent("MonsterController_IsHitting")]
    public void OnHit()
    {
        Debug.Log("kkkkkkkkkkkkkkkkk");
        isHitting = false;
    }

    [AnimationBoolEvent("MonsterController_IsAttacking")]
    public void OnAttack()
    {
        Debug.Log("ggggggggggggggggggggggggggggggggggggggg");
    }

    public override async UniTask Init()
    {
        await base.Init();
        isAttacking = false;
        SetAnimEvents();
    }

    private void Awake()
    {
        allRenderers = GetComponentsInChildren<Renderer>();
    }

    private void SetAnimEvents()
    {
        // Die_L 애니메이션 이벤트 등록
        AnimationEventManager.Instance.RegisterEvent(animator, "Die_L", AniEventDieDissove, 1.067f);

        // Die_R 애니메이션 이벤트 등록
        AnimationEventManager.Instance.RegisterEvent(animator, "Die_R", AniEventDieDissove, 1.067f);
    }

    public void Update()
    {
        if (!IsInited)
            return;

        if (IsStun && !IsDieing && !isAttacking && !IsWaiting || IsChasing)
            GoToPlayerZ();

        //CheckCameraInclude();//누오보 따라가기

    }

    public override void CheckCameraInclude()
    {
        if (GetDistanceToPlayer(player.transform.position) <= cameraRange)
        {
            SetCameraMngAddTarget(true);
        }
        else
        {
            SetCameraMngAddTarget(false);
        }

    }

    private void GoToPlayerZ()
    {
        var zPos = player.transform.position.z;
        if (zPos - transform.position.z < 5)
            transform.position = new Vector3(transform.position.x, transform.position.y, Mathf.Lerp(transform.position.z, zPos, Time.deltaTime));
    }

    private void FixedUpdate()
    {
        if (!IsInited)
            return;

        Move();
        ReturnToOriginalPosition();
    }

    public static bool IsDirectionLeft(Vector3 dir)
    {
        // 방향 벡터를 정규화
        dir = dir.normalized;

        // X 성분이 음수면 왼쪽 (월드 기준)
        return dir.x < 0;
    }

    public override void Move()
    {
        if (!player || !CanMove || IsDieing)
            return;
        targetPosition = player.transform.position;
        // 추적 상태일 때만 이동 처리
        if (!IsCatching && !isAttacking && IsChasing && !isStunned && !isDieing && groundDetector.IsGrounded && !isHitting)
        {
            // 목표 방향 계산 (Y축은 유지)
            Vector3 direction = targetPosition - transform.position;
            direction.y = 0;

            if (direction.magnitude > 0.3f)
            {
                // 이동 애니메이션 재생
                AnimationUtil.SetBool(animator, ParamHash.BIsRun, true);

                // 타겟 방향으로 이동
                rb.linearVelocity = direction.magnitude > 0.5f ? direction.normalized * moveSpeed : Vector3.zero;
                LookSide(direction);
            }
            else
            {
                // 목표에 도달하면 이동 애니메이션 중지
                AnimationUtil.SetBool(animator, ParamHash.BIsRun, false);
            }
        }
        else
        {
            // 추적 중이 아니면 이동 애니메이션 중지
            AnimationUtil.SetBool(animator, ParamHash.BIsRun, false);
        }
    }

   
    // 피격 구현
    public override void Hit(int damage, int stunDamage, Vector3 attackFrom)
    {
        base.Hit(damage, stunDamage, attackFrom);   
    }

    protected override IEnumerator ResetHitEffect(float hitEffectDuration)
    {
        yield return base.ResetHitEffect(hitEffectDuration);
    }
    // 사망 구현
    public override void Die()
    {
        if (!IsInited)
            return;
        
        if (IsDieing)
            return;
        // 사망 이펙트 재생
        if (deathEffect != null)
            deathEffect.Play();
        DevLog.Log(LastAttackType);
        IsDieing = true;

        //캐취를 당하고 있을 경우 EndCatch호출 (메소드에서 매개변수를 사용을 안해 true을 일단 적음)
        if (isCatching)
            CatchManager.Instance.EndCatch(true);

        CanMove = false;

        AnimationUtil.SetTrigger(animator, ParamHash.TDie);
        AnimationUtil.SetBool(animator, ParamHash.BIsDie, true);
        AnimationUtil.ResetTrigger(animator, ParamHash.THit);
        AnimationUtil.ResetTrigger(animator, ParamHash.TGroggy);

        hpBar.gameObject.SetActive(false);
        stunBar.gameObject.SetActive(false);
        ParticleManager.Instance.StopParticle(StunEffect, true);
        
        if(LastAttackType != LastAttackType.PlayerNormalAttack)
            smash.KnockOut(player.transform.position);
       
        DelayUtils.DelaySeconds(2.0f,()=>
        {
            MonsterPoolManager.Instance.ReturnToPool(this.gameObject);
            if (TasteOfBloodDecoItem.IsTriggered)
            {
                var value = DecoManager.Instance.GetDeco(TasteOfBloodDecoItem.StaticItemId).Deco_BuffValue1;
                player.AddHP(value);
            }
            if(LastAttackType != LastAttackType.PlayerNormalAttack)
                smash.IsKnockedOut = false;
        });
        agent.enabled = false;
    }

    public override void StartCatch()
    {
        base.StartCatch();
        ResetStunDuration(CatchTime);
    }

    public override void AniEventDieDissove()
    {
        // 사망 애니메이션 재생
        foreach (var renderer in allRenderers) // 모든 렌더러에 디졸브 효과 적용
        {
            foreach (var material in renderer.materials)
            {
                material.DOFloat(1.0f, "_DissolveAlpha", 1.5f);
            }
        }
    }

    // 공격 패턴 구현
    public override void Attack(int attackType)
    {
         if (!IsInited)
            return;

        if (isStunned || isAttacking || !CanMove)
            return;


        isAttacking = true;
        AnimationUtil.SetBool(animator, ParamHash.BIsAttack, true);
        AnimationUtil.SetBool(animator, ParamHash.BIsRun, false);
        AnimationUtil.SetInt(animator, ParamHash.IAttackType, attackType);
        FMODManager.Instance.PlayOneShot("event:/Master/SFX/Sacco/SFX_SA_Attack/SFX_SA_Attack1_MagicCircle", FMODPlus.AudioType.SFX, transform.position);

        var eventFunc = animator.GetBehaviour<AnimationCallBack>();
        if (eventFunc != null) {
            eventFunc.SetEndEvent(AttackEnd);
        }

        var dir = player.transform.position - transform.position;
        LookSide(dir.normalized);;
        //Attacking();
        //AttackAsync(attackType).Forget();
    }

    public void Attacking() {
        var projectiveobj = Instantiate(projective).GetComponent<SaccoProjective>();
        Vector3 dir = player.transform.position - transform.position;
        //Vector3 dir = transform.forward;  
        dir.Normalize();
        if (projectiveStartPosition != null)
            projectiveobj.gameObject.transform.position = projectiveStartPosition.position;
        projectiveobj.init(damage, 15, ProjectiveBase.UnitNation.MONSTER, dir);
        
        FMODManager.Instance.PlayOneShot("event:/Master/SFX/Sacco/SFX_SA_Attack/SFX_SA_Attack1_Projectile", FMODPlus.AudioType.SFX, transform.position);

    }

    private void AttackEnd() {
        isAttacking = false;
        AnimationUtil.SetBool(animator, ParamHash.BIsAttack, false);
    }

    


    private async UniTaskVoid AttackAsync(int attackType)//Todo 방식 나중에 수정해야함
    {
        isAttacking = true;
        AnimationUtil.SetBool(animator, ParamHash.BIsAttack, true);
        AnimationUtil.SetBool(animator, ParamHash.BIsRun, false);
        AnimationUtil.SetInt(animator, ParamHash.IAttackType, attackType);

        var cancellationToken = this.GetCancellationTokenOnDestroy();

        try
        {
            await UniTask.Delay(TimeSpan.FromSeconds(AttackSpeed * 3f / 5f), cancellationToken: cancellationToken);
            var projectiveobj = Instantiate(projective).GetComponent<SaccoProjective>();
            Vector3 dir = player.transform.position - transform.position;  
            //Vector3 dir = transform.forward;  
            dir.Normalize();
            if(projectiveStartPosition != null)
            projectiveobj.gameObject.transform.position = projectiveStartPosition.position;
            projectiveobj.init(damage, 5, ProjectiveBase.UnitNation.MONSTER, dir);
            //ApplyDamageToPlayer(attackType);
            await UniTask.Delay(TimeSpan.FromSeconds(AttackSpeed * 2f / 5f), cancellationToken: cancellationToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        finally
        {
            if (this && gameObject)
            {
                isAttacking = false;
                AnimationUtil.SetBool(animator, ParamHash.BIsAttack, false);
            }
        }
    }
    public override void AniEventAttackAreaStart()
    {
        
        
    }
    
    public override void AniEventAttackAreaEnd()
    {
        
        
    }
    private void ApplyDamageToPlayer(int attacktype)
    {
        var hitColliders = Physics.OverlapSphere(transform.position, AttackRange);



        foreach (var hitCollider in hitColliders)
        {
            if (hitCollider.CompareTag("Player"))
            {
                var player = hitCollider.GetComponent<Player>();
                    

                player.TakeDamage(damage,transform.position);
                break;
            }
        }
    }

    private CancellationTokenSource stunCancellationTokenSource;

    public override void Stun(float duration)
    {
        if (!IsInited)
            return;
        if (!IsInited)
            return;
        isHitting = false;
        if (isStunned || currentStunPoint > 0)
            return;

        currentStunPoint = 0;
        AnimationUtil.SetBool(animator, ParamHash.BIsGroggy, true);
        AnimationUtil.SetTrigger(animator, ParamHash.TGroggy);
        SetMaterialPropertyForAll("_FresnelValue", 0f);
        Debug.Log("AADS");
        stunCancellationTokenSource = new CancellationTokenSource();
        StunAsync(duration, stunCancellationTokenSource.Token).Forget();
    }

    public override float GetDistanceToPlayer(Vector3 checkpos)
    {
        var monsterPos = transform.position;
        float distance = Vector3.Distance(checkpos, monsterPos);
        return distance;
    }

    public override bool CheckPlayerInDetectionRange()
    {
        return GetDistanceToPlayer(player.transform.position) <= detectionRange;
    }
    
    public override bool CheckPlayerInAttackRange()
    {
        return GetDistanceToPlayer(player.transform.position) <= attackRange;
    }

    public override bool CheckIsInSpawnPosition()
    {
        return GetDistanceToPlayer(OriginalPosition) <= 1;
    }

    public override void LookSide(Vector3 dir)
    {
        var isLeft = IsDirectionLeft(dir);
        float yRotation = isLeft ? -90f : 90f;
            
        // 오일러 각으로 회전 설정
        Vector3 newRotation = new Vector3(0f, yRotation, 0f);
        transform.eulerAngles = newRotation;
        isLookLeft = isLeft;
        AniLeftRightChange();
    }

    // 스턴 시간 초기화 메서드
    public void ResetStunDuration(float newDuration)
    {
        if (!isStunned) return;

        // 현재 진행 중인 스턴 취소
        stunCancellationTokenSource?.Cancel();

        // 파티클 효과는 유지 (이미 재생 중이므로)

        // 새로운 CancellationTokenSource 생성
        stunCancellationTokenSource = new CancellationTokenSource();

        // 새로운 스턴 타이머 시작
        StunTimerAsync(newDuration, stunCancellationTokenSource.Token).Forget();
    }

    private async UniTask StunAsync(float duration, CancellationToken cancellationToken)
    {
        isStunned = true;
        float height = 0f;
        if (collider is CapsuleCollider col)
            height = col.height;
        else
            height = transform.position.y + 0.3f;
        
        // 스턴 이펙트 재생
        StunEffect = await ParticleManager.Instance.PlayParticleAsync(
            "stun",
            new Vector3(0.0f, height, 0.0f),
            Quaternion.identity,
            transform
        );
        await StunTimerAsync(duration, cancellationToken);
    }

    private async UniTask StunTimerAsync(float duration, CancellationToken cancellationToken)
    {
        try
        {
            await UniTask.Delay((int)(duration * 1000), cancellationToken: cancellationToken);
        }
        catch (System.OperationCanceledException)
        {
            // 스턴이 취소됨 (새 스턴으로 대체)
            return;
        }

        // 스턴 종료 처리 (취소되지 않은 경우에만)
        if (!cancellationToken.IsCancellationRequested)
        {
            if(animator)
                AnimationUtil.SetBool(animator, ParamHash.BIsGroggy, false);
            isStunned = false;
            CurrentStunPoint = MaxStun;
            if(stunBar)
               stunBar.SetStunPoint(GetStunPointPercentage());
            ParticleManager.Instance.StopParticle(StunEffect);
        }
    }

    // 회전 구현
    public override void RotateTo(Vector3 targetDirection)
    {
        if (!IsInited)
            return;
        
        // 기절 상태면 회전하지 않음
        if (isStunned)
            return;

        if (targetDirection != Vector3.zero)
        {
            // 현재 방향 유지하되 x축 회전만 0으로 제한
            Vector3 currentForward = targetDirection; // 원래 목표 방향 유지

            // y축 회전만 적용하도록 forward 벡터 조정
            currentForward.y = 0; // x축 회전을 0으로 유지하기 위해 y값을 0으로 (수평면에 투영)

            // 방향이 0 벡터가 아닌지 확인
            if (currentForward.magnitude > 0.001f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(currentForward);
                rb.MoveRotation(Quaternion.Slerp(rb.rotation, targetRotation, rotationSpeed * Time.fixedDeltaTime));
            }
        }
    }

    // 원래 위치로 돌아가는 기능 구현
    public override bool ReturnToOriginalPosition()
    {
        if (isStunned || !groundDetector || !groundDetector.IsGrounded || isDieing || !IsReturning || isHitting)
        {
            // 이동 애니메이션 종료
            if(!isChasing)
                AnimationUtil.SetBool(animator, ParamHash.BIsRun, false);
            return false;
        }

        var res = ReturnRoutine();
        if (res)
            currentSurprisingState = SurprisingState.NonSurprised;

        return res;
    }

    public override void SetAniTrigger(string trigger)
    {
        
    }

    public override void SetStateIdle()
    {
        AnimationUtil.SetBool(animator, ParamHash.BIsRun, false);
        AnimationUtil.SetBool(animator, ParamHash.BIsAttack, false);
        AnimationUtil.SetInt(animator, ParamHash.BLeftTrue, 0);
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


    private bool ReturnRoutine()
    {
        // 이동 애니메이션 시작
        AnimationUtil.SetBool(animator, ParamHash.BIsRun, true);

        // 원래 위치까지의 방향 계산
        Vector3 dir = OriginalPosition - transform.position;


        var finalDir = new Vector3(dir.x, 0, dir.z);
        LookSide(finalDir);
        var result = finalDir.magnitude > 0.5;
        if (result)
        {
            // 원래 위치로 이동
            rb.linearVelocity = finalDir.normalized * moveSpeed;
            return true;
        }

        return false;
    }
}