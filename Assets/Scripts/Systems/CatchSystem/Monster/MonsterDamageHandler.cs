using LogSystem;
using UnityEngine;

public class MonsterDamageHandler : MonoBehaviour
{
    private CatchMonsterSO param;
    
    private CatchableMonster monster;
    private MonsterBase monsterBase; // MonsterHealth 대신 MonsterBase 참조
    public ThrowingBase ThrowingBase { get; private set; }

    public void Initialize(CatchableMonster monster, MonsterBase monsterBase, ThrowingBase thrower)
    {
        this.monster = monster;
        this.monsterBase = monsterBase; // MonsterHealth 대신 MonsterBase 저장
        ThrowingBase = thrower;
    }
    
    public void SetSO(CatchMonsterSO newParameters)
    {
        param = newParameters;
    }
    
    public void HandleDragging(Vector3 mouseVelocity, CollisionIntensity intensity)
    {
        if (!monster.IsCaught()) return;

        if (monster.GetCurrentState() != MonsterCatchState.Dragging)
            return;
        
        float damage = param.GetDamageMultiplierByIntensity(intensity) * param.DragDamageMultiplier;
        ApplyDamage((int)damage);
    }
    
    public void HandleShaking(Vector3 mouseVelocity, CollisionIntensity intensity)
    {
        if (!monster.IsCaught()) return;
        
        if (monster.GetCurrentState() != MonsterCatchState.Shaking)
            return;
        float damage = param.ShakeDamageMultiplier * param.GetDamageMultiplierByIntensity(intensity);
        ApplyDamage((int)damage);
    }
    
    public void HandleThrow(Vector3 direction)
    {
        if (!monster.IsCaught()) return;

        if (monster.GetCurrentState() != MonsterCatchState.Throwing)
            return;
        
        direction /= param.ThrowDrag;
        ThrowingBase.Throw(direction.normalized, direction.magnitude, ApplyDamage);
    }
    

    // 충돌 핸들러 수정
    public void HandleCollision(Collider collider, CatchableMonster targetMonster, float calculatedSpeed)
    {
        if(targetMonster.GetCurrentState() == MonsterCatchState.None && monster.GetCurrentState() == MonsterCatchState.None)
            return;

        // 계산된 중앙값 속도를 사용하여 충돌 강도 결정
        CollisionIntensity intensity = param.GetCollisionIntensity(calculatedSpeed);
    
        // 무시 등급이면 처리하지 않음
        if (intensity == CollisionIntensity.None) return;
    

        switch (monster.GetCurrentState())
        {
            case MonsterCatchState.Shaking:
                targetMonster.GetComponent<MonsterBase>().LastAttackType = LastAttackType.Shaking;
                monster.GetComponent<MonsterBase>().LastAttackType = LastAttackType.Shaking;
                break;
            case MonsterCatchState.Dragging:
                targetMonster.GetComponent<MonsterBase>().LastAttackType = LastAttackType.Dragging;
                monster.GetComponent<MonsterBase>().LastAttackType = LastAttackType.Dragging;
                break;
            case MonsterCatchState.Throwing:
                targetMonster.GetComponent<MonsterBase>().LastAttackType = LastAttackType.Throwing;
                monster.GetComponent<MonsterBase>().LastAttackType = LastAttackType.Throwing;
                break;
        }
        
        var damageMultiplierA = param.GetDamageMultiplierByState(monster.GetCurrentState());
        var damageMultiplierB = param.GetDamageMultiplierByState(targetMonster.GetCurrentState());
        var finalMultiplier = damageMultiplierA > damageMultiplierB ? damageMultiplierA : damageMultiplierB;
        // 충돌 세기에 따른 데미지 계산
        float myDamage = param.GetDamageMultiplierByIntensity(intensity) * finalMultiplier;
        var myMonster = monster.GetComponent<MonsterBase>();
        if (myMonster != null && monster.GetCurrentState() != MonsterCatchState.Dragging)
        {
            myMonster.TakeDamage((int)myDamage, 30); // MonsterHealth 대신 MonsterBase의 메서드 호출
        }
        
        // 충돌 세기에 따른 데미지 계산
        float damage = param.GetDamageMultiplierByIntensity(intensity) * finalMultiplier;

        // 대상에게 데미지 적용
        MonsterBase targetBase = collider.gameObject.GetComponent<MonsterBase>();
        if (targetBase != null)
        {
            targetBase.TakeDamage((int)damage, 30); // MonsterHealth 대신 MonsterBase의 메서드 호출
            if (!targetBase.IsAlive())
                return;
        }
    
        // 넉백 처리는 KnockBackHandler에 위임 (세기와 함께 전달)
        monster.KnockBackHandler.HandleCollision(collider, targetMonster, calculatedSpeed, intensity);
    }
    private void ApplyDamage(int damage)
    {
        if (monsterBase != null && damage > 0)
        {
            monsterBase.TakeDamage(damage, 30); // MonsterHealth 대신 MonsterBase의 메서드 호출
        }
    }

    public float GetShakeThreshold()
    {
        return param.ShakeThreshold;
    }
}