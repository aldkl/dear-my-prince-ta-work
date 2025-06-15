using System;
using UnityEngine;
using System.Collections;
using System.Threading;
using AnimationEventSystem;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using FMOD.Studio;
using LogSystem;
using Unity.Behavior;
using UnityEngine.EventSystems;

// MonsterBase를 상속받은 Ira 클래스
public class SacoppiMonster : MonsterBase
{
    [SerializeField] private ParticleSystem hitEffect;
    [SerializeField] private ParticleSystem deathEffect;
    [SerializeField] private ParticleSystem StunEffect;
    [SerializeField] private ExplosionTrigger explosion;


    private bool isAttacking = false;
    private Player player;
    private EventInstance tickSoundInstance;
    
    [AnimationBoolEvent("MonsterController_IsHitting")]
    public void OnHit()
    {
        Debug.Log("SSSSSSSSSSSSSSSSSS");
        isHitting = false;
    }
    
    public override async UniTask Init()
    {
        await base.Init();
        SetAnimEvents();
        player = await BattleController.Instance.GetPlayer();
    }
    
    private void Awake()
    {
        attackArea = GetComponentInChildren<MonsterAttackArea>(true);


        if (attackArea)
        {
            attackArea.gameObject.SetActive(false);
            attackArea.PlayerHit += OnPlayerHit;
        }
    }
    private void OnDestroy()
    {
        // 이벤트 구독 해제 (메모리 누수 방지)
        if (attackArea)
        {
            attackArea.PlayerHit -= OnPlayerHit;
        }
    }
    private void OnPlayerHit(Collider obj)
    {
        var player = obj.GetComponent<Player>();
        if (player)
        {Debug.Log("Player Hit ++  " + damage);
            player.TakeDamage(damage, transform.position);
        }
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
        if(IsStun && !IsDieing && !isAttacking && !IsWaiting || IsChasing)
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
        var zPos= player.transform.position.z;
        transform.position = new Vector3(transform.position.x, transform.position.y, Mathf.Lerp(transform.position.z, zPos, Time.deltaTime * 10));
    }

    private void FixedUpdate()
    {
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
        if (!player)
            return;
        
        targetPosition = player.transform.position;
        // 추적 상태일 때만 이동 처리
        if (!IsCatching && !isAttacking && IsChasing && !isStunned && !isDieing && groundDetector.IsGrounded)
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
        if (Mathf.Approximately(attackFrom.magnitude, Vector3.negativeInfinity.magnitude))
            attackFrom = player.transform.position;
        AnimationUtil.SetTrigger(animator, ParamHash.THit);
		TakeDamage(damage, stunDamage);
        WidgetManager.Instance.TryGetWidget("BattleUI", out var battleUI);
        ((BattleUI)battleUI).AddMp(10);
        if(LastAttackType == LastAttackType.PlayerNormalAttack)
            catchableMonster.KnockBackHandler.ApplyKnockback(collider.bounds.center, transform.position - attackFrom, 1.3f);

		// 히트 이펙트 재생
		//if (hitEffect != null)
		//    hitEffect.Play();
        PlayMaterialTween("_FresnelValue",  0.0f, 1.0f, 0.2f);

        FMODManager.Instance.PlayOneShot("event:/Master/SFX/Monster/SFX_Mon_Hit", FMODPlus.AudioType.SFX, transform.position);
        
        StartCoroutine(ResetHitEffect(0.4f));
    }
    
    
    private IEnumerator ResetHitEffect(float hitEffectDuration)
    {
        yield return new WaitForSeconds(hitEffectDuration);

        PlayMaterialTween("_FresnelValue", 1.0f, 0.0f, 0.2f);
    }
    // 사망 구현
    public override void Die()
    {
        if (IsDieing)
            return;
        // 사망 이펙트 재생
        if (deathEffect != null)
            deathEffect.Play();
        DevLog.Log(LastAttackType);
        IsDieing = true;

        AnimationUtil.SetTrigger(animator, ParamHash.TDie);
        AnimationUtil.SetBool(animator, ParamHash.BIsDie, true);
        AnimationUtil.ResetTrigger(animator, ParamHash.THit);
        AnimationUtil.ResetTrigger(animator, ParamHash.TGroggy);

        
        tickSoundInstance = FMODManager.Instance.PlayOneShot("event:/Master/SFX/Scoppi/SFX_SC_Attack2", FMODPlus.AudioType.SFX,"ScoppiAttack2_Type", 0, transform.position);
        
        
        hpBar.gameObject.SetActive(false);
        stunBar.gameObject.SetActive(false);
        ParticleManager.Instance.StopParticle(StunEffect, true);
    }

    public override void StartCatch()
    {
        base.StartCatch();
        ResetStunDuration(CatchTime);
    }

    // 일정 시간 후 오브젝트 파괴
    public override void AniEventDieDissove()
    {
        // 사망 애니메이션 재생
        /*
        foreach (var renderer in allRenderers) // 모든 렌더러에 디졸브 효과 적용
        {
            foreach (var material in renderer.materials)
            {
                material.DOFloat(1.0f, "_DissolveAlpha", 1.5f);
            }
        }*/
        
        //TODO: 여기서 하는거 별로 안좋다고 생각하는데 Dissolve 말고 다른 곳에서 호출하도록 이후에 수정

        DelayUtils.DelaySeconds(0.5f,()=>
        {
            explosion.gameObject.SetActive(true);
        });
        DelayUtils.DelaySeconds(0.6f,()=>
        {
            FMODManager.Instance.PlayOneShot("event:/Master/SFX/Scoppi/SFX_SC_Attack2", FMODPlus.AudioType.SFX,"ScoppiAttack2_Type", 1, transform.position);
            tickSoundInstance.stop(STOP_MODE.IMMEDIATE);
            explosion.gameObject.SetActive(false);
            MonsterPoolManager.Instance.ReturnToPool(gameObject);
        });
    }

    // 공격 패턴 구현
    public override void Attack(int attackType)
    {
        if (isStunned || isAttacking)
            return;
        
        var dir = player.transform.position - transform.position;
        LookSide(dir.normalized);
        
        AttackAsync(attackType).Forget();
    }
    
    
    /// <summary>
    /// 공격 시 플레이어 방향으로 X축으로만 포물선을 그리며 이동합니다.
    /// 거리에 관계없이 항상 같은 크기의 포물선을 그립니다.
    /// </summary>
    /// <param name="cancellationToken">작업 취소 토큰</param>
    /// <returns>이동 완료까지 기다리는 비동기 작업</returns>
    private async UniTask JumpAttack(CancellationToken cancellationToken, Vector3 asd)
    {
        // 플레이어와의 X축 차이만 계산
        float directionX = asd.x - transform.position.x;
        
        if (isStunned || isDieing)
        {
            return;
        }
        
        if (Mathf.Abs(directionX) < 0.1f) return; // 너무 가까우면 이동하지 않음
    
        // 방향 정규화 (부호만 유지)
        float directionSignX = Mathf.Sign(directionX);
        // 이동 설정값
        float dashDistance =  5.0f; // 최대 5미터까지 이동
        float jumpHeight = 0.4f;  // 항상 일정한 높이
        float jumpDuration = 0.9f;
    
        // 시작 위치 저장
        Vector3 startPosition = transform.position;
    
        // 목표 위치는 X축만 변경
        Vector3 targetPosition = new Vector3(
            startPosition.x + (directionSignX * dashDistance), 
            startPosition.y, 
            startPosition.z
        );
        FMODManager.Instance.PlayOneShot("event:/Master/SFX/Scoppi/SFX_SC_Attack1", FMODPlus.AudioType.SFX,"ScoppiAttack1_Type", 0, transform.position);
        
        // DOTween의 DOJump를 사용하여 포물선 이동 구현
        // numJumps 매개변수를 1로 설정하여 단일 포물선 형태로 이동
        transform.DOJump(targetPosition, jumpHeight, 1, jumpDuration)
            .SetEase(Ease.OutQuad);


        // 포물선 이동이 완료될 때까지 대기
        await UniTask.Delay(TimeSpan.FromSeconds(jumpDuration), cancellationToken: cancellationToken);
        
    }
    
    private async UniTaskVoid AttackAsync(int attackType)
    {
        isAttacking = true;
        AnimationUtil.SetBool(animator, ParamHash.BIsAttack, true);
        AnimationUtil.SetBool(animator, ParamHash.BIsRun, false);
        AnimationUtil.SetInt(animator, ParamHash.IAttackType, attackType);

        var cancellationToken = this.GetCancellationTokenOnDestroy();

        try
        {
            // 공격 시작 시 X축으로만 대시 공격 실행
            
            Vector3 startPosition = player.transform.position;
            
            await UniTask.Delay(TimeSpan.FromSeconds(AttackSpeed * 2f / 5f), cancellationToken: cancellationToken);
            await JumpAttack(cancellationToken, startPosition);
            await UniTask.Delay(TimeSpan.FromSeconds(AttackSpeed * 3f / 5f), cancellationToken: cancellationToken);
            if (isStunned || isDieing)
            {
                return;
            }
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
        
        if (attackArea)
        {
            attackArea.gameObject.SetActive(true);
        }
        
    }
    
    public override void AniEventAttackAreaEnd()
    {
        if (attackArea)
        {
            FMODManager.Instance.PlayOneShot("event:/Master/SFX/Scoppi/SFX_SC_Attack1", FMODPlus.AudioType.SFX,"ScoppiAttack1_Type", 1, transform.position);
            attackArea.gameObject.SetActive(false);
        }
    }

    private void ApplyDamageToPlayer()
    {
        var hitColliders = Physics.OverlapSphere(transform.position, AttackRange);

        foreach (var hitCollider in hitColliders)
        {
            if (hitCollider.CompareTag("Player"))
            {
                var player = hitCollider.GetComponent<Player>();
                player.TakeDamage(damage, transform.position);
                break;
            }
        }
    }

    private CancellationTokenSource stunCancellationTokenSource;

    public override void Stun(float duration)
    {
        isHitting = false;
        if (isStunned || currentStunPoint > 0)
            return;
        
        AnimationUtil.SetBool(animator, ParamHash.BIsGroggy, true);
        AnimationUtil.SetTrigger(animator, ParamHash.TGroggy);
        Debug.Log("AADS");
        
        //PlayMaterialTween("_FresnelValue", 1f, 0f, 0.3f);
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
        if (isStunned || !groundDetector.IsGrounded || isDieing || !IsReturning)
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