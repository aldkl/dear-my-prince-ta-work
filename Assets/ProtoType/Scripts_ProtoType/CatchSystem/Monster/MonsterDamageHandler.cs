using UnityEngine;

public class MonsterDamageHandler : MonoBehaviour
{
    private CatchMonsterSO param;
    
    private CatchableMonster monster;
    private MonsterHealth health;
    
    public void Initialize(CatchableMonster monster, MonsterHealth health)
    {
        this.monster = monster;
        this.health = health;
    }
    
    public void SetSO(CatchMonsterSO newParameters)
    {
        param = newParameters;
    }
    
    public void HandleDragging(Vector3 mouseVelocity)
    {
        if (!monster.IsCaught()) return;
        
        RaycastHit hit;
        if (Physics.Raycast(transform.position, Vector3.down, out hit, 1f))
        {
            float damage = mouseVelocity.magnitude * param.DragDamageMultiplier * param.VelocityDamageMultiplier;
            ApplyDamage(damage);
        }
    }
    
    public void HandleShaking(Vector3 mouseVelocity)
    {
        if (!monster.IsCaught()) return;
        
        float damage = mouseVelocity.magnitude * param.ShakeDamageMultiplier * param.VelocityDamageMultiplier;
        ApplyDamage(damage);
    }
    
    public void HandleThrow(Vector3 direction, float force)
    {
        if (!monster.IsCaught()) return;
        
        monster.GetRigidbody().useGravity = true;
        monster.GetRigidbody().AddForce(direction * force * param.ThrowDamageMultiplier, ForceMode.Impulse);
    }
    
    public void HandleCollision(Collision collision)
    {
        float impactVelocity = collision.relativeVelocity.magnitude;
        float damage = 0;
        
        if (monster.GetRigidbody().linearVelocity.magnitude > param.ShakeThreshold)
        {
            damage = impactVelocity * param.ShakeDamageMultiplier;
            
            Rigidbody targetRb = collision.gameObject.GetComponent<Rigidbody>();
            if (targetRb != null)
            {
                targetRb.AddForce(collision.contacts[0].normal * impactVelocity, ForceMode.Impulse);
            }
            
            MonsterHealth targetHealth = collision.gameObject.GetComponent<MonsterHealth>();
            if (targetHealth != null)
            {
                targetHealth.TakeDamage(damage);
            }
        }
        
        ApplyDamage(damage);
    }
    
    private void ApplyDamage(float damage)
    {
        if (health != null && damage > 0)
        {
            health.TakeDamage(damage);
        }
    }

    public float GetShakeThreshold()
    {
        return param.ShakeThreshold;
    }
}