using System;
using UnityEngine;
using System.Collections;
using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using LogSystem;
using Unity.Behavior;

// MonsterBase를 상속받은 Ira 클래스
public class IraMonster : MonsterBase
{
    [SerializeField] private ParticleSystem hitEffect;
    [SerializeField] private ParticleSystem deathEffect;
    [SerializeField] private ParticleSystem StunEffect;


    private bool isAttacking = false;
    private Renderer[] allRenderers;

    public override void Init()
    {
        base.Init();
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
        if(IsStun)
            GoToPlayerZ();
    }

    private void GoToPlayerZ()
    {
        var player = BattleController.Instance.Player.gameObject;
        var zPos= player.transform.position.z;
        transform.position = new Vector3(transform.position.x, transform.position.y, Mathf.Lerp(transform.position.z, zPos, Time.deltaTime * 10));
    }

    private void FixedUpdate()
    {
        Move();
    }


    public override void Move()
    {
        // 추적 상태일 때만 이동 처리
        if (!IsCatching && isChasing && !isAttacking && !isStunned && !isDieing &&
            currentSurprisingState == SurprisingState.SurprisedEnough && groundDetector.IsGrounded)
        {
            // 목표 방향 계산 (Y축은 유지)
            Vector3 direction = targetPosition - transform.position;
            direction.y = 0;

            if (direction.magnitude > 0.3f)
            {
                // 이동 애니메이션 재생
                AnimationUtil.SetBool(animator, ParamHash.BIsRun, true);

                var dir = targetPosition - transform.position;
                var finalDir = new Vector3(dir.x, 0, dir.z);
                // 타겟 방향으로 이동
                rb.linearVelocity = finalDir.magnitude > 0.5f ? finalDir.normalized * moveSpeed : Vector3.zero;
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
    public override void Hit(int damage, int stunDamage)
    {
        AnimationUtil.SetTrigger(animator, ParamHash.THit);
		TakeDamage(damage, stunDamage);
		// 히트 이펙트 재생
		//if (hitEffect != null)
		//    hitEffect.Play();
		SetMaterialPropertyForAll("_FresnalValue", 1f);

        StartCoroutine(ResetHitEffect(0.2f));
    }

    private IEnumerator ResetHitEffect(float hitEffectDuration)
    {
        yield return new WaitForSeconds(hitEffectDuration);

        SetMaterialPropertyForAll("_FresnalValue", 0);
    }
    // 사망 구현
    public override void Die()
    {
        // 사망 이펙트 재생
        if (deathEffect != null)
            deathEffect.Play();
        DevLog.Log(LastAttackType);
        isDieing = true;

        AnimationUtil.SetTrigger(animator, ParamHash.TDie);
        AnimationUtil.SetBool(animator, ParamHash.BIsDie, true);
        AnimationUtil.ResetTrigger(animator, ParamHash.THit);
        AnimationUtil.ResetTrigger(animator, ParamHash.TGroggy);

        hpBar.gameObject.SetActive(false);
        stunBar.gameObject.SetActive(false);
        ParticleManager.Instance.StopParticle(StunEffect, true);
        if (LastAttackType != LastAttackType.PlayerNormalAttack && LastAttackType != LastAttackType.None)
        {
            GetComponent<Smash>().KnockOut(BattleController.Instance.Player.transform.position);
            GetComponent<BehaviorGraphAgent>().enabled = false;
            return;
        }
    }

    public override void StartCatch()
    {
        base.StartCatch();
        ResetStunDuration(5f);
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

        // 일정 시간 후 오브젝트 파괴
        Destroy(gameObject, 2.0f);
    }

    // 공격 패턴 구현
    public override void Attack(int attackType)
    {
        if (isStunned || isAttacking)
            return;

        AttackAsync(attackType).Forget();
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
            await UniTask.Delay(TimeSpan.FromSeconds(AttackSpeed), cancellationToken: cancellationToken);
            ApplyDamageToPlayer();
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

    private void ApplyDamageToPlayer()
    {
        var hitColliders = Physics.OverlapSphere(transform.position, AttackRange);

        foreach (var hitCollider in hitColliders)
        {
            if (hitCollider.CompareTag("Player"))
            {
                hitCollider.GetComponent<Player>().TakeDamage(damage);
                break;
            }
        }
    }

    private CancellationTokenSource stunCancellationTokenSource;

    public override void Stun(float duration)
    {
        if (isStunned)
            return;
        AnimationUtil.SetBool(animator, ParamHash.BIsGroggy, true);
        AnimationUtil.SetTrigger(animator, ParamHash.TGroggy);
        Debug.Log("AADS");
        stunCancellationTokenSource = new CancellationTokenSource();
        StunAsync(duration, stunCancellationTokenSource.Token).Forget();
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
               stunBar.SetStunPoint(CurrentStunPoint);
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
        if (isStunned || !groundDetector.IsGrounded || isDieing)
            return false;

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
        Vector3 dir = originalPosition - transform.position;


        var finalDir = new Vector3(dir.x, 0, dir.z);
        var result = finalDir.magnitude > 0.5;
        if (result)
        {
            // 원래 위치로 이동
            rb.linearVelocity = finalDir.normalized * moveSpeed;
            return true;
        }

        // 이동 애니메이션 종료
        AnimationUtil.SetBool(animator, ParamHash.BIsRun, false);
        return false;
    }
}