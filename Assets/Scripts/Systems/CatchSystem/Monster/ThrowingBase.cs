using System;
using UnityEngine;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;

public abstract class ThrowingBase : MonoBehaviour
{
    protected Rigidbody _rb;
    protected Rigidbody rb => _rb ??= GetComponent<Rigidbody>();
    protected float throwTimer;
    protected CatchMonsterSO parameters;
    protected HashSet<int> knockedBackObjects = new HashSet<int>();
    protected bool isActive;
    protected MonsterWallDetector detector;
    protected CatchableMonster monster;
    protected Collider collider;
    public Action<int> applyThrowDamage;
    public bool IsActive => isActive;

    public virtual void Initialize(CatchableMonster catchableMonster, Collider collider, MonsterWallDetector detector)
    {
        this.monster = catchableMonster;
        this.collider = collider;
        this.detector = detector;
    }
    
    protected virtual void Reset()
    {
        isActive = false;
        throwTimer = 0f;
        knockedBackObjects.Clear();
        rb.collisionDetectionMode = CollisionDetectionMode.Discrete;
    }

    public void Throw(Vector3 direction, float power, Action<int> applyThrowDamage)
    {
        StartThrowing();
        rb.linearVelocity = direction.normalized * power;
        this.applyThrowDamage = applyThrowDamage;
    }

    internal void SetSO(CatchMonsterSO parameters)
    {
        this.parameters = parameters;
    }
    protected virtual void StartThrowing()
    {
        isActive = true;
        throwTimer = 0f;
        knockedBackObjects.Clear();
    }

    public virtual void EndThrowing()
    {
        Reset();
    }

    protected void FixedUpdate()
    {
        if(detector)
            detector.DetectWalls();
    }
    
    protected void Update()
    {
        if (isActive)
        {
            throwTimer += Time.deltaTime;

            if (throwTimer >= parameters.ThrowDuration)
            {
                EndThrowing();
            }
        }
    }

    protected virtual void ApplyKnockbackToTarget(CatchableMonster targetMonster, float force)
    {
        if (targetMonster != null && targetMonster.KnockBackHandler != null && !targetMonster.KnockBackHandler.IsImmune())
        {
            Vector3 knockbackDirection = (targetMonster.transform.position - transform.position).normalized;
            CollisionIntensity intensity = parameters.GetCollisionIntensity(force);
            targetMonster.KnockBackHandler.ApplyKnockback(targetMonster.transform.position, knockbackDirection, force);
            applyThrowDamage((int)(parameters.ThrowDamageMultiplier * parameters.GetDamageMultiplierByIntensity(intensity)));
        }
    }

    private async UniTaskVoid SetTimeScale()
    {
        // 히트 래그 활성화 가능 여부 확인
        if (!GameConfig.Inst.CanTriggerHitLag())
            return;
        
        // 히트 래그 실행
        await GameConfig.Inst.TriggerHitLag();
    }
    protected void OnDestroy()
    {
        // 필요한 정리 작업
    }

    public void OnKnockbackTriggered(CatchableMonster other, float force)
    {
        if (!isActive)
            return;
        
        int objectId = other.gameObject.GetInstanceID();
        if (!knockedBackObjects.Contains(objectId))
        {
            ApplyKnockbackToTarget(other, force);
            SetTimeScale().Forget();
            knockedBackObjects.Add(objectId);
        }
    }

}