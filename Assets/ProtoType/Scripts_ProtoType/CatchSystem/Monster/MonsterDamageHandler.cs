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
    
    public void HandleDragging(Vector3 mouseVelocity)
    {
        if (!monster.IsCaught()) return;
        
        if (Physics.Raycast(transform.position, Vector3.down, out RaycastHit _, 1f))
        {
            float damage = mouseVelocity.magnitude * param.DragDamageMultiplier * param.VelocityDamageMultiplier;
            ApplyDamage((int)damage);
        }
    }
    
    public void HandleShaking(Vector3 mouseVelocity)
    {
        if (!monster.IsCaught()) return;
        
        float damage = mouseVelocity.magnitude * param.ShakeDamageMultiplier * param.VelocityDamageMultiplier;
    }
    
    public void HandleThrow(Vector3 direction)
    {
        if (!monster.IsCaught()) return;

        direction /= param.ThrowDrag;
        ThrowingBase.Throw(direction.normalized, direction.magnitude);
    }
    

    // 충돌 핸들러 수정
    public void HandleCollision(Collider collider, CatchableMonster targetMonster, float calculatedSpeed)
    {
        // 계산된 중앙값 속도를 사용하여 충돌 강도 결정
        CollisionIntensity intensity = param.GetCollisionIntensity(calculatedSpeed);
    
        DevLog.LogError(intensity.ToString());
        // 무시 등급이면 처리하지 않음
        if (intensity == CollisionIntensity.None) return;
    
        // 충돌 세기에 따른 데미지 계산
        float damageMultiplier = param.GetDamageMultiplierByIntensity(intensity);
        float damage = calculatedSpeed * damageMultiplier;
    
        // 대상에게 데미지 적용
        MonsterBase targetBase = collider.gameObject.GetComponent<MonsterBase>();
        if (targetBase != null)
        {
            targetBase.TakeDamage((int)damage); // MonsterHealth 대신 MonsterBase의 메서드 호출
        }
    
        // 넉백 처리는 KnockBackHandler에 위임 (세기와 함께 전달)
        monster.KnockBackHandler.HandleCollision(collider, targetMonster, calculatedSpeed, intensity);
    }
    private void ApplyDamage(int damage)
    {
        if (monsterBase != null && damage > 0)
        {
            monsterBase.TakeDamage(damage); // MonsterHealth 대신 MonsterBase의 메서드 호출
        }
    }

    public float GetShakeThreshold()
    {
        return param.ShakeThreshold;
    }
}