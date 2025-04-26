using UnityEngine;
using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using LogSystem;

public class MonsterKnockBackHandler : MonoBehaviour
{
    private CatchMonsterSO parameters;
    private CatchableMonster monster;
    private MovementTracker tracker;
    private MonsterCatchMovementHandler movementHandler;
    private Rigidbody rb;
    private Sequence knockbackSequence;
    private Dictionary<Collider, bool> ignoredColliders = new Dictionary<Collider, bool>();
    private Collider myCollider;
    
    private bool isKnockbackImmune = false;
    private float immunityEndTime = 0f;
    
    public Action<Vector3> OnKnockbackApplied;
    public Action OnImmunityStart;
    public Action OnImmunityEnd;

    public void Initialize(CatchableMonster monster, Rigidbody rb, MonsterCatchMovementHandler movementHandler, MovementTracker tracker)
    {
        this.monster = monster;
        this.rb = rb;
        this.movementHandler = movementHandler;
        this.tracker = tracker;
        myCollider = GetComponent<Collider>();
        OnKnockbackApplied = SpwanParticle;
    }

    private void SpwanParticle(Vector3 collidedTargetPos)
    {
        ParticleManager.Instance.ShakeWhenParticle(0.1f);
        // 충돌 지점에 파티클 생성
        ParticleManager.Instance.PlayParticleAsync("attack",
            Vector3.Lerp(collidedTargetPos, transform.position + Vector3.back * 2f, 0.3f)).Forget();
    }

    public void SetSO(CatchMonsterSO newParameters)
    {
        parameters = newParameters;
    }
    
    private void Update()
    {
        if (isKnockbackImmune && Time.time >= immunityEndTime)
        {
            SetKnockbackImmune(false);
        }
    }
    
    public void ApplyKnockback(Vector3 collidedPos, Vector3 direction, float force)
    {
        // 기존 시퀀스 중단
        if (knockbackSequence != null && knockbackSequence.IsActive())
        {
            knockbackSequence.Kill();
        }
        
        // Utils 클래스를 사용하여 넉백 효과 적용
        knockbackSequence = KnockBackEffectUtils.ApplyKnockbackEffect(
            transform,
            rb,
            direction,
            force,
            parameters.KnockBackType,
            parameters.KnockbackMultiplier,
            parameters.KnockBackDistance,
            parameters.KnockBackDuration,
            parameters.BounceHeight,
            parameters.KnockBackEase
        );
        
        OnKnockbackApplied?.Invoke(collidedPos);
        SetKnockbackImmune(true);
    }
    
    public void HandleCollision(Collider collision, CatchableMonster targetMonster, float impactVelocity,
        CollisionIntensity intensity)
    {
        if (isKnockbackImmune) return;
        
        if (targetMonster != null && !targetMonster.KnockBackHandler.IsImmune())
        {
            Vector3 direction = tracker.GetDirection().normalized;
        
            float force = parameters.GetKnockbackForceByIntensity(intensity);
            
            // 세기별 다른 넉백 효과 적용
            ApplyKnockbackByIntensity(targetMonster, direction, force, intensity);
        }
    }

    // 세기별 넉백 적용 메서드 추가
    private void ApplyKnockbackByIntensity(CatchableMonster target, Vector3 direction, float force, CollisionIntensity intensity)
    {
        if (target)
        {
            var shouldIgnore = target.GetCurrentState() == MonsterCatchState.None &&
                                  monster.GetCurrentState() == MonsterCatchState.None;
            if (shouldIgnore)
                return;
        }
        // 기본 넉백 적용
        if(monster.GetCurrentState() == MonsterCatchState.Throwing)
            monster.ThrowHandler.OnKnockbackTriggered(target, force);
        else
            target.KnockBackHandler.ApplyKnockback(target.transform.position ,direction, force);
            
        
        // 세기별 추가 효과
        switch (intensity)
        {
            case CollisionIntensity.Medium:
                // 중간 세기: 짧은 스턴 적용
                ApplyStunEffect(target, parameters.StunDuration * 0.5f);
                break;
                
            case CollisionIntensity.Heavy:
                // 강한 세기: 긴 스턴 적용 및 특수 효과
                ApplyStunEffect(target, parameters.StunDuration);
                ApplySpecialEffect(target);
                break;
        }
    }
    
    // 스턴 효과 적용 (필요시 구현)
    private void ApplyStunEffect(CatchableMonster target, float duration)
    {
        // 몬스터에 스턴 효과 적용
        // MonsterStunHandler stunHandler = target.GetComponent<MonsterStunHandler>();
        // if (stunHandler != null)
        // {
        //     stunHandler.ApplyStun(duration);
        // }
    }
    
    // 강한 충돌 시 특수 효과 적용 (필요시 구현)
    private void ApplySpecialEffect(CatchableMonster target)
    {
        // 특수 효과 적용 로직 (파티클, 사운드 등)
    }
    
    public void SetKnockbackImmune(bool immune)
    {
        isKnockbackImmune = immune;
        
        if (immune)
        {
            immunityEndTime = Time.time + parameters.KnockbackImmunityDuration;
            OnImmunityStart?.Invoke();
        }
        else
        {
            OnImmunityEnd?.Invoke();
        }
    }
    
    
    public bool IsImmune() => isKnockbackImmune;
    
    // 시퀀스 중지를 위한 메서드 (필요 시 외부에서 호출)
    public void StopKnockback()
    {
        if (knockbackSequence != null && knockbackSequence.IsActive())
        {
            knockbackSequence.Kill();
            rb.isKinematic = false;
        }
    }
    
    private void OnDestroy()
    {
        // 오브젝트 파괴 시 시퀀스 정리
        if (knockbackSequence != null && knockbackSequence.IsActive())
        {
            knockbackSequence.Kill();
        }
    }
}